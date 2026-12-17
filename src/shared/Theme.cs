using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace AiStatus
{
    public enum ThemeChoice { System, Light, Dark }

    /// <summary>Light and dark looks of the widget, the menu and the windows.</summary>
    public static class Theme
    {
        public const string Key = "theme";

        public static ThemeChoice Choice = ThemeChoice.System;

        /// <summary>How the choice is written in the settings file.</summary>
        public static string Code
        {
            get { return Choice.ToString().ToLowerInvariant(); }
            set { Choice = value == "light" ? ThemeChoice.Light : value == "dark" ? ThemeChoice.Dark : ThemeChoice.System; }
        }

        public static bool IsLight
        {
            get { return Choice == ThemeChoice.System ? IsSystemLight() : Choice == ThemeChoice.Light; }
        }

        public static Color Back { get { return Pick(0xFFFFFF, 0x202227); } }
        public static Color Text { get { return Pick(0x1C1E22, 0xF3F4F6); } }
        public static Color Border { get { return Pick(0xC4C8D0, 0x555A64); } }
        public static Color Hover { get { return Pick(0xE2E5EA, 0x41454E); } }
        static Color ButtonBack { get { return Pick(0xF1F2F5, 0x33363E); } }
        static Color Link { get { return Pick(0x0B62C4, 0x79B8FF); } }
        static Color Focus { get { return Pick(0x2EA07A, 0x38C996); } }

        static bool IsSystemLight()
        {
            object v = Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 0);
            return v is int && (int)v == 1;
        }

        static Color Pick(int light, int dark)
        {
            int c = IsLight ? light : dark;
            return Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c);
        }

        /// <summary>Colours an ordinary window; call it again when the theme changes.</summary>
        public static void Apply(Window window)
        {
            SolidColorBrush text = new SolidColorBrush(Text);
            window.Background = new SolidColorBrush(Back);
            window.Foreground = text;
            // The default styles of these controls do not take the colour of the window.
            window.Resources[typeof(CheckBox)] = TextStyle(typeof(CheckBox), Control.ForegroundProperty, text);
            window.Resources[typeof(RadioButton)] = TextStyle(typeof(RadioButton), Control.ForegroundProperty, text);
            window.Resources[typeof(Hyperlink)] = TextStyle(typeof(Hyperlink), TextElement.ForegroundProperty, new SolidColorBrush(Link));
            window.Resources[typeof(Button)] = ButtonStyle(text);

            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle != IntPtr.Zero) ColourTitleBar(handle);
            else window.SourceInitialized += delegate { ColourTitleBar(new WindowInteropHelper(window).Handle); };
        }

        static Style TextStyle(Type type, DependencyProperty property, Brush brush)
        {
            Style style = new Style(type);
            style.Setters.Add(new Setter(property, brush));
            return style;
        }

        static Style ButtonStyle(Brush text)
        {
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "border");
            border.SetValue(System.Windows.Controls.Border.CornerRadiusProperty, new CornerRadius(4));
            border.SetValue(System.Windows.Controls.Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(System.Windows.Controls.Border.BackgroundProperty, new SolidColorBrush(ButtonBack));
            border.SetValue(System.Windows.Controls.Border.BorderBrushProperty, new SolidColorBrush(Border));
            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
            content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            border.AppendChild(content);

            ControlTemplate template = new ControlTemplate(typeof(Button)) { VisualTree = border };
            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(System.Windows.Controls.Border.BackgroundProperty, new SolidColorBrush(Hover), "border"));
            Trigger main = new Trigger { Property = Button.IsDefaultProperty, Value = true };
            main.Setters.Add(new Setter(System.Windows.Controls.Border.BorderBrushProperty, new SolidColorBrush(Focus), "border"));
            template.Triggers.Add(hover);
            template.Triggers.Add(main);

            Style style = TextStyle(typeof(Button), Control.ForegroundProperty, text);
            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            return style;
        }

        /// <summary>Radio buttons for the settings window and the installer.</summary>
        public static StackPanel Picker(Action changed)
        {
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (ThemeChoice c in new[] { ThemeChoice.System, ThemeChoice.Light, ThemeChoice.Dark })
            {
                ThemeChoice choice = c;
                RadioButton b = new RadioButton
                {
                    Content = choice == ThemeChoice.Light ? Lang.T("Light", "Светлая")
                        : choice == ThemeChoice.Dark ? Lang.T("Dark", "Тёмная")
                        : Lang.T("As in Windows", "Как в Windows"),
                    IsChecked = Choice == choice,
                    Margin = new Thickness(0, 0, 24, 0),
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                b.Click += delegate
                {
                    Choice = choice;
                    changed();
                };
                row.Children.Add(b);
            }
            return row;
        }

        static void ColourTitleBar(IntPtr handle)
        {
            int dark = IsLight ? 0 : 1;
            const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;   // older Windows 10 ignores it
            DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
    }
}
