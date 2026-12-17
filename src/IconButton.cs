using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FastExplorer
{
    /// <summary>
    /// Flat vector-icon button used across the custom chrome (command bar,
    /// dialog close buttons). Hover and pressed states are painted by hand.
    /// </summary>
    internal sealed class IconButton : Control
    {
        public IconKind Kind = IconKind.None;

        private bool _hover, _pressed;

        public IconButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_hover || _pressed)
                Theme.FillRounded(g, new RectangleF(0, 0, Width, Height), Theme.Sf(4),
                    _pressed ? Theme.Pressed : Theme.Hover);

            Color color = Enabled ? Theme.IconColor : Theme.TextMuted;
            float size = Math.Min(Width, Height) * 0.56f;
            Theme.DrawIcon(g, Kind,
                new RectangleF((Width - size) / 2f, (Height - size) / 2f, size, size),
                color, 1.5f);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }
    }
}
