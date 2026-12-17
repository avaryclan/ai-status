// Draws the Windows pictures for docs\images\en and docs\images\ru with made-up account data. Run tools\screenshots.cmd.
using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace AiStatus
{
    static class Screenshots
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static string folder;

        [STAThread]
        static void Main(string[] args)
        {
            Forms.Application.EnableVisualStyles();
            App app = new App();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            foreach (bool russian in new[] { false, true })
            {
                Lang.Russian = russian;
                folder = Path.Combine(args[0], Lang.T("en", "ru"));
                Directory.CreateDirectory(folder);
                SaveAll(app);
            }
            ((Forms.NotifyIcon)typeof(App).GetField("tray", Private).GetValue(app)).Dispose();
            folder = args[0];
            SaveTrayIcons();
        }

        static void SaveAll(App app)
        {
            Theme.Choice = ThemeChoice.Dark;
            WidgetWindow widget = new WidgetWindow();
            widget.Show();
            widget.Update(Data(42, 73), null);
            Wait(900);
            Save(widget, "windows-widget-brief");
            widget.Detailed = true;
            Wait(200);
            Save(widget, "windows-widget-detailed");
            widget.Update(Data(42, 73), new Phrase("Claude Code does not respond", "Claude Code не отвечает"));
            Wait(900);
            Save(widget, "windows-widget-stale");

            widget.Close();

            Theme.Choice = ThemeChoice.Light;
            SaveMenu(app);
            SaveDialog(new SettingsWindow(new Settings(), delegate { }, delegate { }, delegate { }), "windows-settings");
            SaveDialog(new AboutWindow(), "windows-about");
            SaveDialog(FirstSetup(), "windows-setup");
        }

        /// <summary>The installer as a new user sees it, without this computer's user name.</summary>
        static Window FirstSetup()
        {
            SetupWindow window = new SetupWindow();
            foreach (object o in ((Panel)window.Content).Children)
            {
                TextBlock text = o as TextBlock;
                if (text != null && text.Text.Contains(Setup.TargetDir))
                    text.Text = text.Text.Replace(Setup.TargetDir, @"C:\Users\…\AppData\Local\Programs\AIStatus");
                StackPanel buttons = o as StackPanel;
                Button install = buttons == null ? null : buttons.Children[0] as Button;
                if (install != null) install.Content = Lang.T("Install", "Установить");
            }
            return window;
        }

        static UsageData Data(int session, int week)
        {
            return new UsageData
            {
                Session = new Limit { Percent = session, ResetsAt = DateTime.Today.AddHours(18) },
                Week = new Limit { Percent = week, ResetsAt = DateTime.Today.AddDays(3).AddHours(19) },
                Extra = new ExtraUsage { Enabled = true, Used = 1250, Limit = 5000 },
                FetchedAt = DateTime.Today.AddHours(15),
                Email = "someone@example.com",
                Plan = "Max"
            };
        }

        static void SaveDialog(Window window, string name)
        {
            window.Show();
            Wait(400);
            Save(window, name);
            window.Close();
        }

        static void Save(Window window, string name)
        {
            FrameworkElement view = (FrameworkElement)window.Content;
            double w = view.ActualWidth + view.Margin.Left + view.Margin.Right;
            double h = view.ActualHeight + view.Margin.Top + view.Margin.Bottom;
            RenderTargetBitmap target = new RenderTargetBitmap((int)(w * 2), (int)(h * 2), 192, 192, PixelFormats.Pbgra32);
            if (window.Background != Brushes.Transparent)
            {
                DrawingVisual back = new DrawingVisual();
                using (DrawingContext dc = back.RenderOpen()) dc.DrawRectangle(window.Background, null, new Rect(0, 0, w, h));
                target.Render(back);
            }
            target.Render(view);
            PngBitmapEncoder png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(target));
            using (FileStream s = File.Create(Path.Combine(folder, name + ".png"))) png.Save(s);
        }

        static void SaveMenu(App app)
        {
            // WPF starts the application object by itself; "Refresh" is greyed until the first load ends.
            FieldInfo loading = typeof(App).GetField("loading", Private);
            for (int i = 0; i < 40 && (bool)loading.GetValue(app); i++) Wait(500);
            typeof(App).GetMethod("ApplyLanguage", Private).Invoke(app, null);
            typeof(App).GetMethod("ApplyTheme", Private).Invoke(app, null);
            Forms.ContextMenuStrip menu = (Forms.ContextMenuStrip)typeof(App).GetField("menu", Private).GetValue(app);
            menu.Show(new Drawing.Point(40, 40));
            Wait(400);
            using (Drawing.Bitmap b = new Drawing.Bitmap(menu.Width, menu.Height))
            {
                menu.DrawToBitmap(b, new Drawing.Rectangle(Drawing.Point.Empty, b.Size));
                b.Save(Path.Combine(folder, "windows-menu.png"));
            }
            menu.Close();
        }

        static void SaveTrayIcons()
        {
            int?[] values = { 9, 42, 78, 95, 100, null };
            const int size = 32, gap = 12;
            using (Drawing.Bitmap b = new Drawing.Bitmap(values.Length * (size + gap) + gap, size + 2 * gap))
            using (Drawing.Graphics g = Drawing.Graphics.FromImage(b))
            {
                g.Clear(Drawing.Color.FromArgb(32, 32, 32));
                for (int i = 0; i < values.Length; i++)
                    using (Drawing.Bitmap icon = TrayIcon.Draw(values[i], false, size))
                        g.DrawImage(icon, gap + i * (size + gap), gap, size, size);
                b.Save(Path.Combine(folder, "windows-tray.png"));
            }
        }

        static void Wait(int ms)
        {
            DispatcherFrame frame = new DispatcherFrame();
            DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            timer.Tick += delegate { timer.Stop(); frame.Continue = false; };
            timer.Start();
            Dispatcher.PushFrame(frame);
        }
    }
}
