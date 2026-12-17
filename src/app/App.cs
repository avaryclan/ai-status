using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace AiStatus
{
    /// <summary>settings.ini next to the program: window position and switches.</summary>
    public class Settings
    {
        static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Product.SettingsName);

        public double? Left, Top;
        public bool OnTop;
        public bool Detailed;      // rings and account data; off by default: the rings only
        public bool StartHidden;   // start with the tray icon only

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i < 0) continue;
                    string key = line.Substring(0, i), value = line.Substring(i + 1);
                    double d;
                    bool number = double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out d)
                        && !double.IsNaN(d) && !double.IsInfinity(d);
                    if (key == "left" && number) s.Left = d;
                    if (key == "top" && number) s.Top = d;
                    if (key == "ontop") s.OnTop = value == "1";
                    if (key == "detailed") s.Detailed = value == "1";
                    if (key == "starthidden") s.StartHidden = value == "1";
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return s;
        }

        public void Save()
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            try
            {
                File.WriteAllLines(FilePath, new[]
                {
                    "left=" + (Left == null ? "" : Left.Value.ToString(inv)),
                    "top=" + (Top == null ? "" : Top.Value.ToString(inv)),
                    "ontop=" + (OnTop ? "1" : "0"),
                    "detailed=" + (Detailed ? "1" : "0"),
                    "starthidden=" + (StartHidden ? "1" : "0")
                });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    public class App : Application
    {
        static readonly TimeSpan Interval = TimeSpan.FromMinutes(3);

        readonly Settings settings = Settings.Load();
        readonly DispatcherTimer timer = new DispatcherTimer();
        readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
        readonly Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
        WidgetWindow widget;
        SettingsWindow settingsWindow;
        AboutWindow aboutWindow;
        UsageData data;
        string error;
        bool loading;
        bool exiting;
        IntPtr iconHandle;

        [STAThread]
        public static void Main()
        {
            bool first;
            using (Mutex mutex = new Mutex(true, Product.MutexName, out first))
            {
                if (!first) return;
                Forms.Application.EnableVisualStyles();
                using (EventWaitHandle exit = new EventWaitHandle(false, EventResetMode.AutoReset, Product.ExitEventName))
                {
                    App app = new App();
                    ThreadPool.RegisterWaitForSingleObject(exit, delegate
                    {
                        app.Dispatcher.BeginInvoke(new Action(app.Quit));
                    }, null, Timeout.Infinite, true);
                    app.Run();
                }
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            widget = new WidgetWindow();
            widget.MenuRequested += delegate
            {
                widget.TakeForeground();
                menu.Show(Forms.Cursor.Position);
            };
            widget.Moved += delegate
            {
                settings.Left = widget.Left;
                settings.Top = widget.Top;
                settings.Save();
            };
            // Alt+F4 only hides the widget; the program is closed from the menu.
            widget.Closing += delegate(object s, System.ComponentModel.CancelEventArgs a)
            {
                if (exiting) return;
                a.Cancel = true;
                widget.Dispatcher.BeginInvoke(new Action(widget.Hide));
            };
            SessionEnding += delegate { exiting = true; };
            widget.Update(null, null);
            widget.Detailed = settings.Detailed;
            widget.AlwaysOnTop = settings.OnTop;
            if (!settings.StartHidden) ShowWidget();

            BuildMenu();
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, Forms.MouseEventArgs a)
            {
                if (a.Button == Forms.MouseButtons.Left) ToggleWidget();
            };
            UpdateTray();
            tray.Visible = true;

            SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            timer.Tick += delegate { Refresh(); };
            Refresh();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            tray.Visible = false;
            tray.Dispose();
            base.OnExit(e);
        }

        void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(widget.ApplyTheme));
        }

        void OnDisplayChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (widget.IsVisible) widget.Place(settings.Left, settings.Top);
                UpdateTray();
            }));
        }

        void BuildMenu()
        {
            Forms.ToolStripMenuItem refresh = new Forms.ToolStripMenuItem("Обновить сейчас");
            refresh.Click += delegate { Refresh(); };
            Forms.ToolStripMenuItem show = new Forms.ToolStripMenuItem("Показывать виджет");
            show.Click += delegate { ToggleWidget(); };
            Forms.ToolStripMenuItem view = new Forms.ToolStripMenuItem("Вид");
            Forms.ToolStripMenuItem brief = new Forms.ToolStripMenuItem("Кратко");
            brief.Click += delegate { SetDetailed(false); };
            Forms.ToolStripMenuItem full = new Forms.ToolStripMenuItem("Подробно");
            full.Click += delegate { SetDetailed(true); };
            view.DropDownItems.AddRange(new Forms.ToolStripItem[] { brief, full });
            Forms.ToolStripMenuItem options = new Forms.ToolStripMenuItem("Настройки…");
            options.Click += delegate { ShowSettings(); };
            Forms.ToolStripMenuItem about = new Forms.ToolStripMenuItem("О программе");
            about.Click += delegate { ShowAbout(); };
            Forms.ToolStripMenuItem exit = new Forms.ToolStripMenuItem("Выход");
            exit.Click += delegate { Quit(); };

            menu.Items.AddRange(new Forms.ToolStripItem[]
            {
                refresh, show, view, options, about, new Forms.ToolStripSeparator(), exit
            });
            menu.Opening += delegate
            {
                show.Checked = widget.IsVisible;
                brief.Checked = !settings.Detailed;
                full.Checked = settings.Detailed;
                refresh.Enabled = !loading;
            };
        }

        void Quit()
        {
            exiting = true;
            Shutdown();
        }

        void ShowWidget()
        {
            widget.Show();
            widget.Place(settings.Left, settings.Top);
            widget.ApplyZOrder();
        }

        void ToggleWidget()
        {
            if (widget.IsVisible) widget.Hide(); else ShowWidget();
        }

        void SetDetailed(bool detailed)
        {
            settings.Detailed = detailed;
            settings.Save();
            widget.Detailed = detailed;
            if (settingsWindow != null) settingsWindow.SyncView();
        }

        void ShowSettings()
        {
            if (settingsWindow == null)
            {
                settingsWindow = new SettingsWindow(settings, delegate
                {
                    widget.AlwaysOnTop = settings.OnTop;
                    widget.Detailed = settings.Detailed;
                });
                settingsWindow.Closed += delegate { settingsWindow = null; };
                settingsWindow.Show();
            }
            settingsWindow.Activate();
        }

        void ShowAbout()
        {
            if (aboutWindow == null)
            {
                aboutWindow = new AboutWindow();
                aboutWindow.Closed += delegate { aboutWindow = null; };
                aboutWindow.Show();
            }
            aboutWindow.Activate();
        }

        void Refresh()
        {
            if (loading) return;
            loading = true;
            timer.Stop();
            ThreadPool.QueueUserWorkItem(delegate
            {
                UsageData fresh = null;
                string failure = null;
                try { fresh = UsageReader.Read(); }
                catch (UsageException ex) { failure = ex.Message; }
                catch (Exception) { failure = "Не удалось запустить Claude Code"; }
                Dispatcher.BeginInvoke(new Action(delegate { OnLoaded(fresh, failure); }));
            });
        }

        void OnLoaded(UsageData fresh, string failure)
        {
            loading = false;
            if (fresh != null) data = fresh;
            error = failure;
            widget.Update(data, error);
            UpdateTray();
            timer.Interval = NextDelay();
            timer.Start();
        }

        /// <summary>Every 3 minutes, or sooner when the 5-hour window is about to reset.</summary>
        TimeSpan NextDelay()
        {
            if (error == null && data.Session.ResetsAt != null)
            {
                TimeSpan left = data.Session.ResetsAt.Value - DateTime.Now;
                if (left > TimeSpan.Zero && left < Interval) return left + TimeSpan.FromSeconds(15);
            }
            return Interval;
        }

        void UpdateTray()
        {
            int? percent = data == null ? (int?)null : data.Session.Percent;
            IntPtr oldHandle = iconHandle;
            using (Drawing.Bitmap bmp = TrayIcon.Draw(percent, error != null, Forms.SystemInformation.SmallIconSize.Width))
                iconHandle = bmp.GetHicon();
            tray.Icon = Drawing.Icon.FromHandle(iconHandle);   // does not own the handle
            if (oldHandle != IntPtr.Zero) Native.DestroyIcon(oldHandle);

            string text;
            DateTime now = DateTime.Now;
            if (data == null) text = error ?? Product.Name + ": загрузка…";
            else text = "Claude: 5 часов " + data.Session.Percent + "%, неделя " + data.Week.Percent + "%\n"
                + data.Session.ResetText(now);
            tray.Text = text.Length > 63 ? text.Substring(0, 63) : text;   // NotifyIcon limit
        }
    }
}
