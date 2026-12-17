using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;

namespace AiStatus
{
    public static class Palette
    {
        public static readonly Color Ok = Color.FromRgb(0x2E, 0xA0, 0x7A);
        public static readonly Color Warn = Color.FromRgb(0xE5, 0xA0, 0x1F);
        public static readonly Color Full = Color.FromRgb(0xDC, 0x3F, 0x45);
        public static readonly Color Stale = Color.FromRgb(0x80, 0x84, 0x8C);

        public static Color ForPercent(int percent)
        {
            return percent >= 90 ? Full : percent >= 70 ? Warn : Ok;
        }

        public static bool IsLightTheme()
        {
            object v = Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 0);
            return v is int && (int)v == 1;
        }
    }

    /// <summary>A ring that fills clockwise from the top, with the percentage in the middle.</summary>
    public class Donut : FrameworkElement
    {
        const double Thickness = 11;

        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(double), typeof(Donut),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public Color RingColor = Palette.Stale;
        public Brush TrackBrush = Brushes.Gray;
        public Brush TextBrush = Brushes.White;
        public string Text = "–";

        public void Set(int? percent, bool stale)
        {
            Text = percent == null ? "–" : percent.Value + "%";
            RingColor = percent == null || stale ? Palette.Stale : Palette.ForPercent(percent.Value);
            DoubleAnimation a = new DoubleAnimation(percent ?? 0, TimeSpan.FromMilliseconds(600));
            a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            BeginAnimation(ValueProperty, a);
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            double size = Math.Min(ActualWidth, ActualHeight);
            double r = (size - Thickness) / 2;
            if (r <= 0) return;
            Point c = new Point(ActualWidth / 2, ActualHeight / 2);
            dc.DrawEllipse(null, new Pen(TrackBrush, Thickness), c, r, r);

            double value = Math.Max(0, Math.Min(100, (double)GetValue(ValueProperty)));
            Pen pen = new Pen(new SolidColorBrush(RingColor), Thickness);
            if (value >= 99.95)
            {
                dc.DrawEllipse(null, pen, c, r, r);
            }
            else if (value > 0.05)
            {
                pen.StartLineCap = PenLineCap.Round;
                pen.EndLineCap = PenLineCap.Round;
                double angle = value / 100 * 2 * Math.PI;
                StreamGeometry g = new StreamGeometry();
                using (StreamGeometryContext ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(c.X, c.Y - r), false, false);
                    ctx.ArcTo(new Point(c.X + r * Math.Sin(angle), c.Y - r * Math.Cos(angle)),
                        new Size(r, r), 0, value > 50, SweepDirection.Clockwise, true, false);
                }
                dc.DrawGeometry(null, pen, g);
            }

            FormattedText t = new FormattedText(Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                22, TextBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(t, new Point(c.X - t.Width / 2, c.Y - t.Height / 2));
        }
    }

    public class WidgetWindow : Window
    {
        readonly Border card = new Border();
        readonly Donut session = new Donut();
        readonly Donut week = new Donut();
        readonly TextBlock sessionTitle = new TextBlock();
        readonly TextBlock weekTitle = new TextBlock();
        readonly TextBlock sessionReset = new TextBlock();
        readonly TextBlock weekReset = new TextBlock();
        readonly TextBlock status = new TextBlock();
        readonly Border account = new Border();
        readonly TextBlock emailLabel = new TextBlock();
        readonly TextBlock planLabel = new TextBlock();
        readonly TextBlock balanceLabel = new TextBlock();
        readonly TextBlock email = new TextBlock();
        readonly TextBlock plan = new TextBlock();
        readonly TextBlock balance = new TextBlock();
        bool detailed, hasAccount;

        bool alwaysOnTop;
        IntPtr handle;
        IntPtr hook;
        Native.WinEventProc hookProc;   // kept in a field so the GC does not collect it

        public event Action MenuRequested;
        public event Action Moved;

        public WidgetWindow()
        {
            Title = Product.Name;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.Manual;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;

            StackPanel rings = new StackPanel { Orientation = Orientation.Horizontal };
            rings.Children.Add(Column(session, sessionTitle, sessionReset));
            rings.Children.Add(Column(week, weekTitle, weekReset));

            status.FontSize = 11;
            status.TextAlignment = TextAlignment.Center;
            status.TextWrapping = TextWrapping.Wrap;
            status.MaxWidth = 260;
            status.Margin = new Thickness(0, 8, 0, 0);
            status.Visibility = Visibility.Collapsed;

            StackPanel root = new StackPanel();
            root.Children.Add(rings);
            root.Children.Add(BuildAccount());
            root.Children.Add(status);

            card.CornerRadius = new CornerRadius(14);
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(8, 14, 8, 12);
            card.Child = root;
            Content = card;

            MouseLeftButtonDown += delegate
            {
                DragMove();
                ApplyZOrder();
                if (Moved != null) Moved();
            };
            MouseRightButtonUp += delegate { if (MenuRequested != null) MenuRequested(); };
            ApplyTheme();
        }

        UIElement BuildAccount()
        {
            Grid grid = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            AddRow(grid, emailLabel, email);
            AddRow(grid, planLabel, plan);
            AddRow(grid, balanceLabel, balance);
            account.BorderThickness = new Thickness(0, 1, 0, 0);
            account.Margin = new Thickness(10, 10, 10, 0);
            account.Width = 248;
            account.Child = grid;
            account.Visibility = Visibility.Collapsed;
            return account;
        }

        static void AddRow(Grid grid, TextBlock label, TextBlock value)
        {
            int row = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new RowDefinition());
            label.FontSize = 12;
            label.Opacity = 0.7;
            label.Margin = new Thickness(0, 1, 12, 1);
            value.FontSize = 12;
            value.Margin = new Thickness(0, 1, 0, 1);
            value.TextAlignment = TextAlignment.Right;
            value.TextTrimming = TextTrimming.CharacterEllipsis;
            Grid.SetRow(label, row);
            Grid.SetRow(value, row);
            Grid.SetColumn(value, 1);
            grid.Children.Add(label);
            grid.Children.Add(value);
        }

        /// <summary>Detailed view adds the account block under the rings.</summary>
        public bool Detailed
        {
            set { detailed = value; ApplyAccountVisibility(); }
        }

        void ApplyAccountVisibility()
        {
            account.Visibility = detailed && hasAccount ? Visibility.Visible : Visibility.Collapsed;
        }

        static StackPanel Column(Donut ring, TextBlock title, TextBlock reset)
        {
            ring.Width = ring.Height = 92;
            title.FontSize = 13;
            title.FontWeight = FontWeights.SemiBold;
            title.TextAlignment = TextAlignment.Center;
            title.Margin = new Thickness(0, 8, 0, 0);
            reset.FontSize = 11;
            reset.TextAlignment = TextAlignment.Center;
            reset.Text = " ";
            StackPanel p = new StackPanel { Width = 134 };
            p.Children.Add(ring);
            p.Children.Add(title);
            p.Children.Add(reset);
            return p;
        }

        public void ApplyTheme()
        {
            bool light = Palette.IsLightTheme();
            Brush text = new SolidColorBrush(light ? Color.FromRgb(0x1C, 0x1E, 0x22) : Color.FromRgb(0xF3, 0xF4, 0xF6));
            Brush dim = new SolidColorBrush(light ? Color.FromRgb(0x5A, 0x5F, 0x69) : Color.FromRgb(0xA9, 0xAE, 0xB8));
            card.Background = new SolidColorBrush(light ? Color.FromArgb(0xF2, 0xFB, 0xFB, 0xFC) : Color.FromArgb(0xEB, 0x1E, 0x20, 0x25));
            card.BorderBrush = new SolidColorBrush(light ? Color.FromArgb(0x22, 0, 0, 0) : Color.FromArgb(0x22, 255, 255, 255));
            Brush track = new SolidColorBrush(light ? Color.FromArgb(0x1C, 0, 0, 0) : Color.FromArgb(0x22, 255, 255, 255));
            foreach (Donut d in new[] { session, week })
            {
                d.TrackBrush = track;
                d.TextBrush = text;
                d.InvalidateVisual();
            }
            account.BorderBrush = track;
            System.Windows.Documents.TextElement.SetForeground(account, text);
            sessionTitle.Foreground = weekTitle.Foreground = text;
            sessionReset.Foreground = weekReset.Foreground = status.Foreground = dim;
        }

        /// <summary>Shows the data in the current language; call it again after a change of either.</summary>
        public void Update(UsageData data, Phrase error)
        {
            sessionTitle.Text = Lang.T("5 hours", "5 часов");
            weekTitle.Text = Lang.T("Week", "Неделя");
            emailLabel.Text = Lang.T("Account", "Учётная запись");
            planLabel.Text = Lang.T("Plan", "Подписка");
            balanceLabel.Text = Lang.T("Balance", "Баланс");
            bool stale = error != null;
            DateTime now = DateTime.Now;
            session.Set(data == null ? (int?)null : data.Session.Percent, stale);
            week.Set(data == null ? (int?)null : data.Week.Percent, stale);
            sessionReset.Text = data == null ? " " : data.Session.ResetText(now);
            weekReset.Text = data == null ? " " : data.Week.ResetText(now);
            hasAccount = data != null;
            if (data != null)
            {
                email.Text = data.Email ?? "–";
                email.ToolTip = data.Email;
                plan.Text = data.Plan == null ? "–" : "Claude " + data.Plan;
                balance.Text = data.Extra == null ? Lang.T("no data", "нет данных") : data.Extra.BalanceText();
                balance.ToolTip = Lang.T("Extra usage beyond the plan: what is left of the monthly limit",
                    "Дополнительная оплата сверх подписки: остаток из месячного лимита");
            }
            ApplyAccountVisibility();
            string line = error == null ? null : error.ToString();
            if (error != null && data != null) line += Lang.T(" · data from ", " · данные от ") + data.FetchedAt.ToString("HH:mm");
            if (error == null && data == null) line = Lang.T("Loading…", "Загрузка…");
            status.Text = line ?? "";
            status.Visibility = line == null ? Visibility.Collapsed : Visibility.Visible;
        }

        public bool AlwaysOnTop
        {
            get { return alwaysOnTop; }
            set { alwaysOnTop = value; ApplyZOrder(); }
        }

        /// <summary>Puts the window at the saved place, or top right; never outside the screens.</summary>
        public void Place(double? left, double? top)
        {
            UpdateLayout();
            Rect work = SystemParameters.WorkArea;
            double x = left ?? work.Right - ActualWidth - 24;
            double y = top ?? work.Top + 24;
            double minX = SystemParameters.VirtualScreenLeft, minY = SystemParameters.VirtualScreenTop;
            Left = Math.Max(minX, Math.Min(x, minX + SystemParameters.VirtualScreenWidth - ActualWidth));
            Top = Math.Max(minY, Math.Min(y, minY + SystemParameters.VirtualScreenHeight - ActualHeight));
        }

        // --- Desktop level -------------------------------------------------------------------------
        // Normally the widget lies under all windows. When the desktop itself comes to the front
        // (Win+D, a click on the wallpaper) it would be covered, so it is raised for that time.

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            handle = new WindowInteropHelper(this).Handle;
            int ex = Native.GetWindowLong(handle, Native.GWL_EXSTYLE);
            Native.SetWindowLong(handle, Native.GWL_EXSTYLE, ex | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);
            hookProc = delegate { ApplyZOrder(); };
            hook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero, hookProc, 0, 0, Native.WINEVENT_OUTOFCONTEXT);
            ApplyZOrder();
        }

        protected override void OnClosed(EventArgs e)
        {
            if (hook != IntPtr.Zero) Native.UnhookWinEvent(hook);
            base.OnClosed(e);
        }

        public void ApplyZOrder()
        {
            if (handle == IntPtr.Zero) return;
            IntPtr front = Native.GetForegroundWindow();
            if (front == handle) return;
            StringBuilder cls = new StringBuilder(64);
            Native.GetClassName(front, cls, cls.Capacity);
            string name = cls.ToString();
            bool raise = alwaysOnTop || name == "WorkerW" || name == "Progman";
            const uint flags = Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE;
            if (raise)
            {
                Native.SetWindowPos(handle, Native.HWND_TOPMOST, 0, 0, 0, 0, flags);
            }
            else
            {
                Native.SetWindowPos(handle, Native.HWND_NOTOPMOST, 0, 0, 0, 0, flags);
                Native.SetWindowPos(handle, Native.HWND_BOTTOM, 0, 0, 0, 0, flags);
            }
        }

        /// <summary>Takes the foreground so that the context menu closes on a click outside it.</summary>
        public void TakeForeground()
        {
            Native.SetForegroundWindow(handle);
        }
    }

    static class Native
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x80;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const uint EVENT_SYSTEM_FOREGROUND = 3;
        public const uint WINEVENT_OUTOFCONTEXT = 0;
        public const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOACTIVATE = 0x10;
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int obj, int child, uint thread, uint time);

        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int index, int value);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int max);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc proc, uint pid, uint tid, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icon);
    }
}
