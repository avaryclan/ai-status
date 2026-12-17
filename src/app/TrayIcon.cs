using System;
using System.Globalization;
using Drawing = System.Drawing;


namespace AiStatus
{
    /// <summary>Draws the tray icon: the 5-hour percentage on a coloured square.</summary>
    public static class TrayIcon
    {
        public static Drawing.Bitmap Draw(int? percent, bool stale, int size)
        {
            System.Windows.Media.Color c = percent == null || stale ? Palette.Stale : Palette.ForPercent(percent.Value);
            bool darkText = c == Palette.Warn;
            string text = percent == null ? "–" : percent.Value.ToString(CultureInfo.InvariantCulture);

            Drawing.Bitmap bmp = new Drawing.Bitmap(size, size);
            using (Drawing.Graphics g = Drawing.Graphics.FromImage(bmp))
            using (Drawing.Drawing2D.GraphicsPath back = new Drawing.Drawing2D.GraphicsPath())
            using (Drawing.Drawing2D.GraphicsPath digits = new Drawing.Drawing2D.GraphicsPath())
            using (Drawing.FontFamily family = new Drawing.FontFamily("Segoe UI"))
            {
                g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.PixelOffsetMode = Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                float d = size * 0.4f;
                back.AddArc(0, 0, d, d, 180, 90);
                back.AddArc(size - d, 0, d, d, 270, 90);
                back.AddArc(size - d, size - d, d, d, 0, 90);
                back.AddArc(0, size - d, d, d, 90, 90);
                back.CloseFigure();
                using (Drawing.Brush b = new Drawing.SolidBrush(Drawing.Color.FromArgb(c.R, c.G, c.B)))
                    g.FillPath(b, back);

                // Scale the outline to the square, so that "100" fits as well as "9".
                digits.AddString(text, family, (int)Drawing.FontStyle.Bold, 100, Drawing.PointF.Empty,
                    Drawing.StringFormat.GenericTypographic);
                Drawing.RectangleF box = digits.GetBounds();
                float sy = size * 0.64f / 72f;                         // 72 = digit height at size 100
                float sx = Math.Min(sy, size * 0.88f / box.Width);
                using (Drawing.Drawing2D.Matrix m = new Drawing.Drawing2D.Matrix())
                {
                    m.Translate(size / 2f, size / 2f);
                    m.Scale(sx, sy);
                    m.Translate(-(box.X + box.Width / 2), -(box.Y + box.Height / 2));
                    digits.Transform(m);
                }
                g.FillPath(darkText ? Drawing.Brushes.Black : Drawing.Brushes.White, digits);
            }
            return bmp;
        }
    }
}
