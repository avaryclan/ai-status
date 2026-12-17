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
        readonly Action apply, applyLanguage, applyTheme;
        RadioButton brief, full;

        public SettingsWindow(Settings settings, Action apply, Action applyLanguage, Action applyTheme)
        {
            this.settings = settings;
            this.apply = apply;
            this.applyLanguage = applyLanguage;
            this.applyTheme = applyTheme;
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 14;
            Theme.Apply(this);
            UseLayoutRounding = true;
            Build();
        }

        /// <summary>Fills the window in the current language.</summary>
        void Build()
        {
            Title = Lang.T("Settings", "Настройки") + " — " + Product.Name;
            string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
            StackPanel root = new StackPanel { Margin = new Thickness(24, 20, 24, 20), MinWidth = 320 };

            root.Children.Add(new TextBlock { Text = "Language / Язык", FontWeight = FontWeights.SemiBold });
            StackPanel languages = new StackPanel { Orientation = Orientation.Horizontal };
            languages.Children.Add(LanguageOption("English", false));
            languages.Children.Add(LanguageOption("Русский", true));
            root.Children.Add(languages);

            root.Children.Add(Heading(Lang.T("Theme", "Тема")));
            StackPanel themes = Theme.Picker(delegate
            {
                settings.Save();
                Theme.Apply(this);
                applyTheme();
            });
            themes.Margin = new Thickness(0, 8, 0, 20);
            root.Children.Add(themes);

            CheckBox autostart = new CheckBox
            {
                Content = Lang.T("Start with Windows", "Запускать вместе с Windows"),
                IsChecked = Autostart.IsOn(exe),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            autostart.Click += delegate
            {
                try { Autostart.Set(exe, autostart.IsChecked == true); }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Lang.T("Could not change autostart: ", "Не удалось изменить автозагрузку: ") + ex.Message, Title);
                }
                autostart.IsChecked = Autostart.IsOn(exe);
            };
            root.Children.Add(autostart);

            root.Children.Add(Heading(Lang.T("At startup open", "При запуске открывать")));
            root.Children.Add(StartOption(Lang.T("The widget and the tray icon", "Виджет и значок в трее"), settings, false));
            root.Children.Add(StartOption(Lang.T("Only the tray icon (widget hidden)", "Только значок в трее (виджет свёрнут)"), settings, true));

            CheckBox onTop = new CheckBox
            {
                Content = Lang.T("Keep the widget on top of all windows", "Держать виджет поверх всех окон"),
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

            root.Children.Add(Heading(Lang.T("Widget view", "Вид виджета")));
            brief = ViewOption(Lang.T("Brief: only the rings", "Кратко: только бублики"), false);
            full = ViewOption(Lang.T("Detailed: account, plan and balance", "Подробно: учётная запись, подписка и баланс"), true);
            root.Children.Add(brief);
            root.Children.Add(full);
            SyncView();

            Button close = new Button
            {
                Content = Lang.T("Close", "Закрыть"),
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

        RadioButton LanguageOption(string text, bool russian)
        {
            RadioButton b = new RadioButton
            {
                Content = text,
                GroupName = "language",
                IsChecked = Lang.Russian == russian,
                Margin = new Thickness(0, 8, 24, 0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            b.Click += delegate
            {
                if (Lang.Russian == russian) return;
                Lang.Russian = russian;
                settings.Save();
                applyLanguage();
                Build();
            };
            return b;
        }

        RadioButton ViewOption(string text, bool detailed)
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
