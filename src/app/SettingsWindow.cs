using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AiStatus
{
    /// <summary>Settings dialog. Every switch takes effect and is saved at once.</summary>
    public class SettingsWindow : Window
    {
        readonly Settings settings;
        readonly RadioButton brief, full;

        public SettingsWindow(Settings settings, Action apply)
        {
            this.settings = settings;
            Title = "Настройки — " + Product.Name;
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 14;
            Background = SystemColors.WindowBrush;
            Foreground = SystemColors.WindowTextBrush;
            UseLayoutRounding = true;

            string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
            StackPanel root = new StackPanel { Margin = new Thickness(24, 20, 24, 20), MinWidth = 320 };

            CheckBox autostart = new CheckBox
            {
                Content = "Запускать вместе с Windows",
                IsChecked = Autostart.IsOn(exe),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            autostart.Click += delegate
            {
                try { Autostart.Set(exe, autostart.IsChecked == true); }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Не удалось изменить автозагрузку: " + ex.Message, Title);
                }
                autostart.IsChecked = Autostart.IsOn(exe);
            };
            root.Children.Add(autostart);

            root.Children.Add(Heading("При запуске открывать"));
            root.Children.Add(StartOption("Виджет и значок в трее", settings, false));
            root.Children.Add(StartOption("Только значок в трее (виджет свёрнут)", settings, true));

            CheckBox onTop = new CheckBox
            {
                Content = "Держать виджет поверх всех окон",
                IsChecked = settings.OnTop,
                Margin = new Thickness(0, 20, 0, 0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            onTop.Click += delegate
            {
                settings.OnTop = onTop.IsChecked == true;
                settings.Save();
                apply();
            };
            root.Children.Add(onTop);

            root.Children.Add(Heading("Вид виджета"));
            brief = ViewOption("Кратко: только бублики", false, apply);
            full = ViewOption("Подробно: учётная запись, подписка и баланс", true, apply);
            root.Children.Add(brief);
            root.Children.Add(full);
            SyncView();

            Button close = new Button
            {
                Content = "Закрыть",
                Padding = new Thickness(18, 5, 18, 5),
                Margin = new Thickness(0, 24, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                IsCancel = true,
                IsDefault = true
            };
            close.Click += delegate { Close(); };
            root.Children.Add(close);
            Content = root;
        }

        /// <summary>The view can also be changed from the tray menu while this window is open.</summary>
        public void SyncView()
        {
            brief.IsChecked = !settings.Detailed;
            full.IsChecked = settings.Detailed;
        }

        RadioButton ViewOption(string text, bool detailed, Action apply)
        {
            RadioButton b = new RadioButton
            {
                Content = text,
                GroupName = "view",
                Margin = new Thickness(0, 8, 0, 0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            b.Click += delegate
            {
                settings.Detailed = detailed;
                settings.Save();
                apply();
            };
            return b;
        }

        static TextBlock Heading(string text)
        {
            return new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 20, 0, 0) };
        }

        static RadioButton StartOption(string text, Settings settings, bool hidden)
        {
            RadioButton b = new RadioButton
            {
                Content = text,
                GroupName = "start",
                IsChecked = settings.StartHidden == hidden,
                Margin = new Thickness(0, 8, 0, 0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            b.Click += delegate
            {
                settings.StartHidden = hidden;
                settings.Save();
            };
            return b;
        }
    }
}
