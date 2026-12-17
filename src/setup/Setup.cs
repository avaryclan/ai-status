using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace AiStatus
{
    /// <summary>
    /// Per-user installer, no administrator rights. The same file, copied as uninstall.exe, removes the
    /// program. Switches: /uninstall, /silent.
    /// </summary>
    public static class Setup
    {
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AIStatus";
        const string UninstallerName = "uninstall.exe";

        static readonly string InstallDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\AIStatus");
        static readonly string ExePath = Path.Combine(InstallDir, Product.ExeName);
        static readonly string SettingsPath = Path.Combine(InstallDir, Product.SettingsName);
        static readonly string StartMenuLink = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Programs), Product.Name + ".lnk");
        static readonly string DesktopLink = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Product.Name + ".lnk");

        [STAThread]
        public static int Main(string[] args)
        {
            bool uninstall = Has(args, "/uninstall"), silent = Has(args, "/silent");
            if (silent)
            {
                try
                {
                    if (uninstall) Uninstall(); else Install(false, false);
                    return 0;
                }
                catch (Exception) { return 1; }
            }
            SettingsFile.LoadLook(SettingsPath);
            Application app = new Application();
            if (uninstall) RunUninstallDialog();
            else app.Run(new SetupWindow());
            return 0;
        }

        static bool Has(string[] args, string name)
        {
            return Array.Exists(args, delegate(string a) { return string.Equals(a, name, StringComparison.OrdinalIgnoreCase); });
        }

        static void RunUninstallDialog()
        {
            if (MessageBox.Show(Lang.T("Remove " + Product.Name + " from this computer?", "Удалить " + Product.Name + " с этого компьютера?"), Product.Name,
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                Uninstall();
                MessageBox.Show(Product.Name + Lang.T(" has been removed.", " удалён."), Product.Name, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.T("Could not remove the program: ", "Не удалось удалить программу: ") + ex.Message, Product.Name, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public static bool IsInstalled { get { return File.Exists(ExePath); } }
        public static bool AutostartOn { get { return Autostart.IsOn(ExePath); } }
        public static bool HasDesktopLink { get { return File.Exists(DesktopLink); } }
        public static string TargetDir { get { return InstallDir; } }

        /// <summary>Silent mode passes false for both switches and then leaves existing choices alone.</summary>
        public static void Install(bool autostart, bool desktopLink)
        {
            CloseRunning();
            Directory.CreateDirectory(InstallDir);
            Unpack("app", ExePath);
            Unpack("license", Path.Combine(InstallDir, Product.LicenseFile));

            string self = Assembly.GetExecutingAssembly().Location;
            string uninstaller = Path.Combine(InstallDir, UninstallerName);
            if (!string.Equals(self, uninstaller, StringComparison.OrdinalIgnoreCase)) File.Copy(self, uninstaller, true);

            CreateLink(StartMenuLink);
            if (desktopLink) CreateLink(DesktopLink);
            if (autostart) Autostart.Set(ExePath, true);

            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", Product.Name);
                k.SetValue("DisplayVersion", Product.Version);
                k.SetValue("DisplayIcon", ExePath);
                k.SetValue("InstallLocation", InstallDir);
                k.SetValue("UninstallString", "\"" + uninstaller + "\" /uninstall");
                k.SetValue("QuietUninstallString", "\"" + uninstaller + "\" /uninstall /silent");
                k.SetValue("EstimatedSize", (int)((new FileInfo(ExePath).Length + new FileInfo(uninstaller).Length) / 1024),
                    RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        static void Unpack(string resource, string path)
        {
            using (Stream src = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
            using (FileStream dst = File.Create(path))
                src.CopyTo(dst);
        }

        /// <summary>Saves the language and the theme and applies switches turned off when installing over an existing copy.</summary>
        public static void ApplyChoices(bool autostart, bool desktopLink)
        {
            SettingsFile.SaveLook(SettingsPath);
            if (!autostart) Autostart.Set(ExePath, false);
            if (!desktopLink) File.Delete(DesktopLink);
        }

        static void Uninstall()
        {
            CloseRunning();
            // Only the files the program owns; the folder goes only if nothing else is in it.
            File.Delete(ExePath);
            File.Delete(SettingsPath);
            File.Delete(Path.Combine(InstallDir, Product.LicenseFile));
            File.Delete(StartMenuLink);
            File.Delete(DesktopLink);
            Autostart.Set(ExePath, false);
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);

            // This file is still running, so cmd removes it a moment later.
            string uninstaller = Path.Combine(InstallDir, UninstallerName);
            Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                Arguments = "/d /s /c \"for /l %i in (1,1,60) do if exist \"" + uninstaller + "\" (del /q \"" + uninstaller
                    + "\" 2>nul & ping -n 2 127.0.0.1 >nul) & rmdir \"" + InstallDir + "\"\"",
                WorkingDirectory = Path.GetTempPath(),
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }

        static void CloseRunning()
        {
            EventWaitHandle exit;
            if (!EventWaitHandle.TryOpenExisting(Product.ExitEventName, out exit)) return;
            using (exit) exit.Set();
            for (int i = 0; i < 100; i++)
            {
                Mutex m;
                if (!Mutex.TryOpenExisting(Product.MutexName, out m))
                {
                    Thread.Sleep(300);   // let the process release its file
                    return;
                }
                m.Dispose();
                Thread.Sleep(100);
            }
            throw new IOException(Lang.T(
                "the program is running and does not close. Quit it from the tray icon menu.",
                "программа запущена и не закрывается. Закройте её через меню значка в трее."));
        }

        static void CreateLink(string path)
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic link = shell.CreateShortcut(path);
            link.TargetPath = ExePath;
            link.WorkingDirectory = InstallDir;
            link.Description = Lang.T("Claude limits on the desktop", "Лимиты Claude на рабочем столе");
            link.Save();
        }

        public static void Launch()
        {
            Process.Start(new ProcessStartInfo { FileName = ExePath, WorkingDirectory = InstallDir, UseShellExecute = true });
        }
    }

    public class SetupWindow : Window
    {
        readonly bool update = Setup.IsInstalled;

        public SetupWindow()
        {
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 14;
            Theme.Apply(this);
            UseLayoutRounding = true;

            Build(!update || Setup.AutostartOn, update && Setup.HasDesktopLink, true);
        }

        /// <summary>Fills the window in the current language.</summary>
        void Build(bool autostartOn, bool desktopOn, bool launchOn)
        {
            Title = Lang.T("Install ", "Установка ") + Product.Name;
            StackPanel root = new StackPanel { Margin = new Thickness(24, 20, 24, 20), Width = 400 };

            CheckBox autostart = Option(Lang.T("Start with Windows", "Запускать вместе с Windows"), autostartOn);
            CheckBox desktop = Option(Lang.T("Create a desktop shortcut", "Создать ярлык на рабочем столе"), desktopOn);
            CheckBox launch = Option(Lang.T("Run after installation", "Запустить после установки"), launchOn);

            StackPanel languages = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            foreach (bool russian in new[] { false, true })
            {
                bool choice = russian;
                RadioButton b = new RadioButton
                {
                    Content = choice ? "Русский" : "English",
                    IsChecked = Lang.Russian == choice,
                    Margin = new Thickness(0, 0, 24, 0),
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                b.Click += delegate
                {
                    Lang.Russian = choice;
                    Build(autostart.IsChecked == true, desktop.IsChecked == true, launch.IsChecked == true);
                };
                languages.Children.Add(b);
            }
            root.Children.Add(languages);

            root.Children.Add(new TextBlock { Text = Product.Name + " " + Product.Version, FontSize = 22, FontWeight = FontWeights.SemiBold });
            root.Children.Add(new TextBlock
            {
                Text = Lang.T(
                    "A widget with your Claude limits. It needs the Claude Code CLI (the claude command), signed in to your account. The Claude app for Windows alone is not enough.",
                    "Виджет с лимитами Claude. Для работы нужна консольная версия Claude Code (команда claude) с выполненным входом. Одного приложения Claude для Windows недостаточно."),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 14)
            });
            root.Children.Add(new TextBlock { Text = Lang.T("Folder: ", "Папка: ") + Setup.TargetDir, FontSize = 12, TextWrapping = TextWrapping.Wrap });

            StackPanel themes = Theme.Picker(delegate { Theme.Apply(this); });
            themes.Children.Insert(0, new TextBlock { Text = Lang.T("Theme:", "Тема:"), Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center });
            themes.Margin = new Thickness(0, 18, 0, 0);
            root.Children.Add(themes);

            autostart.Margin = new Thickness(0, 14, 0, 0);
            root.Children.Add(autostart);
            root.Children.Add(desktop);
            root.Children.Add(launch);

            root.Children.Add(new TextBlock
            {
                Text = Lang.T("Free for noncommercial use. By installing the program you accept the terms of the ",
                        "Бесплатно для некоммерческого использования. Устанавливая программу, вы принимаете условия ")
                    + Product.LicenseName + " (" + Product.LicenseUrl + ").",
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 18, 0, 0)
            });

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 24, 0, 0)
            };
            Button install = new Button
            {
                Content = update ? Lang.T("Update", "Обновить") : Lang.T("Install", "Установить"),
                Padding = new Thickness(18, 5, 18, 5),
                IsDefault = true
            };
            Button cancel = new Button
            {
                Content = Lang.T("Cancel", "Отмена"),
                Padding = new Thickness(18, 5, 18, 5),
                Margin = new Thickness(8, 0, 0, 0),
                IsCancel = true
            };
            cancel.Click += delegate { Close(); };
            install.Click += delegate
            {
                try
                {
                    Setup.Install(autostart.IsChecked == true, desktop.IsChecked == true);
                    Setup.ApplyChoices(autostart.IsChecked == true, desktop.IsChecked == true);
                    if (launch.IsChecked == true) Setup.Launch();
                    else MessageBox.Show(this, Lang.T("Done. The program is in the Start menu.", "Готово. Программа есть в меню «Пуск»."),
                        Title, MessageBoxButton.OK, MessageBoxImage.Information);
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Lang.T("Installation failed: ", "Установка не удалась: ") + ex.Message,
                        Title, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
            buttons.Children.Add(install);
            buttons.Children.Add(cancel);
            root.Children.Add(buttons);
            Content = root;
        }

        static CheckBox Option(string text, bool on)
        {
            return new CheckBox
            {
                Content = text,
                IsChecked = on,
                Margin = new Thickness(0, 8, 0, 0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
        }
    }
}
