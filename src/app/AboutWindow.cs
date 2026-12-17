using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AiStatus
{
    public class AboutWindow : Window
    {
        public AboutWindow()
        {
            Title = "О программе";
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 14;
            Background = SystemColors.WindowBrush;
            Foreground = SystemColors.WindowTextBrush;
            UseLayoutRounding = true;

            Image logo = new Image
            {
                Source = LoadLogo(),
                Width = 72,
                Height = 72,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 4, 20, 0)
            };
            RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);

            StackPanel text = new StackPanel { Width = 320 };
            text.Children.Add(new TextBlock { Text = Product.Name, FontSize = 22, FontWeight = FontWeights.SemiBold });
            text.Children.Add(new TextBlock { Text = "Версия " + Product.Version, Margin = new Thickness(0, 2, 0, 12) });
            text.Children.Add(Paragraph("Показывает, сколько израсходовано из лимитов Claude: за текущее 5-часовое окно и за неделю."));
            text.Children.Add(Paragraph("Данные даёт консольная версия Claude Code (CLI, команда claude), она должна быть установлена. Токены на это не тратятся, пароли и ключи программа не читает."));
            text.Children.Add(WithLink("Разработчик: " + Product.Author + ", ", Product.AuthorEmail, "mailto:" + Product.AuthorEmail));
            text.Children.Add(WithLink("Бесплатна для некоммерческого использования. Лицензия: ", Product.LicenseName, Product.LicenseUrl));
            text.Children.Add(Paragraph("Неофициальная программа, не связана с компанией Anthropic."));

            Button close = new Button
            {
                Content = "Закрыть",
                Padding = new Thickness(18, 5, 18, 5),
                Margin = new Thickness(0, 12, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                IsCancel = true,
                IsDefault = true
            };
            close.Click += delegate { Close(); };
            text.Children.Add(close);

            StackPanel root = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(24, 20, 24, 20) };
            root.Children.Add(logo);
            root.Children.Add(text);
            Content = root;
        }

        /// <summary>The largest picture of the program's own icon.</summary>
        static ImageSource LoadLogo()
        {
            using (Stream s = typeof(AboutWindow).Assembly.GetManifestResourceStream("icon"))
                return BitmapDecoder.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)
                    .Frames.OrderByDescending(f => f.PixelWidth).First();
        }

        static TextBlock WithLink(string before, string label, string url)
        {
            TextBlock p = Paragraph(before);
            Hyperlink link = new Hyperlink(new Run(label));
            link.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
                catch (System.ComponentModel.Win32Exception) { }   // no mail program or browser set up
            };
            p.Inlines.Add(link);
            return p;
        }

        static TextBlock Paragraph(string s)
        {
            return new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        }
    }
}
