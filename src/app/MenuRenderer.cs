using System.Drawing;
using System.Windows.Forms;

namespace AiStatus
{
    /// <summary>Draws the tray menu in the colours of the current theme.</summary>
    class MenuRenderer : ToolStripProfessionalRenderer
    {
        public MenuRenderer() : base(new Colours()) { RoundedEdges = false; }

        static Color Convert(System.Windows.Media.Color c)
        {
            return Color.FromArgb(c.R, c.G, c.B);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Convert(Theme.Text) : Color.Gray;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Convert(Theme.Text);
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            // The stock tick is a black picture, invisible on a dark menu.
            Rectangle r = e.ImageRectangle;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(Convert(Theme.Text), r.Width / 9f))
                e.Graphics.DrawLines(pen, new[]
                {
                    new PointF(r.Left + r.Width * 0.22f, r.Top + r.Height * 0.52f),
                    new PointF(r.Left + r.Width * 0.42f, r.Top + r.Height * 0.72f),
                    new PointF(r.Left + r.Width * 0.80f, r.Top + r.Height * 0.30f)
                });
        }

        class Colours : ProfessionalColorTable
        {
            public Colours() { UseSystemColors = false; }

            public override Color ToolStripDropDownBackground { get { return Convert(Theme.Back); } }
            public override Color ImageMarginGradientBegin { get { return Convert(Theme.Back); } }
            public override Color ImageMarginGradientMiddle { get { return Convert(Theme.Back); } }
            public override Color ImageMarginGradientEnd { get { return Convert(Theme.Back); } }
            public override Color MenuBorder { get { return Convert(Theme.Border); } }
            public override Color MenuItemBorder { get { return Convert(Theme.Hover); } }
            public override Color MenuItemSelected { get { return Convert(Theme.Hover); } }
            public override Color SeparatorDark { get { return Convert(Theme.Border); } }
            public override Color SeparatorLight { get { return Convert(Theme.Back); } }
        }
    }
}
