using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FastExplorer
{
    internal enum IconKind
    {
        None, Back, Forward, Up, Refresh, Folder, FolderPlus, ChevronDown, Cut, Copy, Paste,
        Rename, Delete, Sort, View, Eye, Panel, Help, Info, Search, Close, Home, Desktop,
        Download, Document, Picture, Music, Video, Drive, Properties, OpenWith, NewText,
        Terminal, Pin, Link, ArrowRight, More
    }

    /// <summary>
    /// Central palette, fonts and vector icon drawing. Everything here is plain GDI+
    /// so it renders identically on Windows 7 through Windows 11.
    /// </summary>
    internal static class Theme
    {
        public static float Scale = 1f;

        public static int S(float px) { return (int)Math.Round(px * Scale); }
        public static float Sf(float px) { return px * Scale; }

        // Windows 11 light palette
        public static readonly Color WindowBg = Color.FromArgb(243, 243, 243);
        public static readonly Color ChromeBg = Color.FromArgb(249, 249, 249);
        public static readonly Color SidebarBg = Color.FromArgb(243, 243, 243);
        public static readonly Color Surface = Color.FromArgb(255, 255, 255);
        public static readonly Color SurfaceAlt = Color.FromArgb(251, 251, 251);
        public static readonly Color TextPrimary = Color.FromArgb(26, 26, 26);
        public static readonly Color TextSecondary = Color.FromArgb(88, 88, 88);
        public static readonly Color TextMuted = Color.FromArgb(134, 134, 134);
        public static readonly Color Border = Color.FromArgb(229, 229, 229);
        public static readonly Color BorderStrong = Color.FromArgb(209, 209, 209);
        public static readonly Color InputBorder = Color.FromArgb(219, 219, 219);
        public static readonly Color Hover = Color.FromArgb(234, 234, 234);
        public static readonly Color Pressed = Color.FromArgb(222, 222, 222);
        public static readonly Color RowHover = Color.FromArgb(245, 245, 245);
        public static readonly Color RowSelected = Color.FromArgb(229, 241, 251);
        public static readonly Color RowSelectedInactive = Color.FromArgb(237, 237, 237);
        public static readonly Color NavSelected = Color.FromArgb(232, 232, 232);
        public static readonly Color Accent = Color.FromArgb(0, 103, 192);
        public static readonly Color AccentDark = Color.FromArgb(0, 86, 163);
        public static readonly Color AccentSoft = Color.FromArgb(232, 242, 252);
        public static readonly Color AccentSoftBorder = Color.FromArgb(190, 219, 245);
        public static readonly Color Danger = Color.FromArgb(196, 43, 28);
        public static readonly Color IconColor = Color.FromArgb(45, 45, 45);

        private static Font _ui, _uiBold, _small, _smallBold, _caption, _section, _title, _subtitle, _hero, _mono;

        public static Font Ui { get { if (_ui == null) _ui = new Font("Segoe UI", 9.5f); return _ui; } }
        public static Font UiBold { get { if (_uiBold == null) _uiBold = new Font("Segoe UI", 9.5f, FontStyle.Bold); return _uiBold; } }
        public static Font Small { get { if (_small == null) _small = new Font("Segoe UI", 8.5f); return _small; } }
        public static Font SmallBold { get { if (_smallBold == null) _smallBold = new Font("Segoe UI", 8.5f, FontStyle.Bold); return _smallBold; } }
        public static Font Caption { get { if (_caption == null) _caption = new Font("Segoe UI", 8f); return _caption; } }
        public static Font Section { get { if (_section == null) _section = new Font("Segoe UI", 8.75f, FontStyle.Bold); return _section; } }
        public static Font Title { get { if (_title == null) _title = new Font("Segoe UI", 15f, FontStyle.Bold); return _title; } }
        public static Font Subtitle { get { if (_subtitle == null) _subtitle = new Font("Segoe UI", 10.5f); return _subtitle; } }
        public static Font Hero { get { if (_hero == null) _hero = new Font("Segoe UI", 21f, FontStyle.Bold); return _hero; } }
        public static Font Mono { get { if (_mono == null) _mono = new Font("Consolas", 8.5f); return _mono; } }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRounded(Graphics g, RectangleF r, float radius, Color fill)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (SolidBrush b = new SolidBrush(fill))
                g.FillPath(b, p);
        }

        public static void DrawRounded(Graphics g, RectangleF r, float radius, Color fill, Color border, float borderWidth)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            {
                if (fill.A > 0)
                    using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                if (border.A > 0 && borderWidth > 0)
                    using (Pen pen = new Pen(border, borderWidth)) { pen.Alignment = PenAlignment.Center; g.DrawPath(pen, p); }
            }
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, Rectangle bounds, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text, font, bounds, color, flags);
        }

        public static Color Blend(Color a, Color b, float amount)
        {
            amount = Math.Max(0f, Math.Min(1f, amount));
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * amount),
                (int)Math.Round(a.R + (b.R - a.R) * amount),
                (int)Math.Round(a.G + (b.G - a.G) * amount),
                (int)Math.Round(a.B + (b.B - a.B) * amount));
        }

        // ---- Vector icons ------------------------------------------------------------

        public static void DrawIcon(Graphics g, IconKind kind, RectangleF rect, Color color, float thickness)
        {
            if (kind == IconKind.None || rect.Width <= 0) return;
            GraphicsState state = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TranslateTransform(rect.X, rect.Y);
                g.ScaleTransform(rect.Width / 16f, rect.Height / 16f);

                using (Pen pen = new Pen(color, thickness))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    using (SolidBrush brush = new SolidBrush(color))
                    {
                        DrawIconCore(g, kind, pen, brush, color);
                    }
                }
            }
            finally { g.Restore(state); }
        }

        private static void DrawIconCore(Graphics g, IconKind k, Pen pen, SolidBrush brush, Color color)
        {
            switch (k)
            {
                case IconKind.Back:
                    g.DrawLines(pen, new PointF[] { new PointF(10f, 3f), new PointF(5f, 8f), new PointF(10f, 13f) });
                    break;
                case IconKind.Forward:
                    g.DrawLines(pen, new PointF[] { new PointF(6f, 3f), new PointF(11f, 8f), new PointF(6f, 13f) });
                    break;
                case IconKind.Up:
                    g.DrawLines(pen, new PointF[] { new PointF(3.2f, 10f), new PointF(8f, 5.2f), new PointF(12.8f, 10f) });
                    break;
                case IconKind.Refresh:
                    g.DrawArc(pen, 2.8f, 2.8f, 10.4f, 10.4f, -55f, 285f);
                    ArrowHead(g, pen, 12.05f, 5.95f, -55f + 285f + 90f, 3.1f);
                    break;
                case IconKind.Folder:
                    g.DrawLines(pen, new PointF[] { new PointF(1.8f, 12.6f), new PointF(1.8f, 4.2f), new PointF(5.8f, 4.2f), new PointF(7.2f, 5.8f), new PointF(14.2f, 5.8f), new PointF(14.2f, 12.6f), new PointF(1.8f, 12.6f) });
                    break;
                case IconKind.FolderPlus:
                    g.DrawLines(pen, new PointF[] { new PointF(1.8f, 12.8f), new PointF(1.8f, 4.2f), new PointF(5.8f, 4.2f), new PointF(7.2f, 5.8f), new PointF(14.2f, 5.8f), new PointF(14.2f, 12.8f), new PointF(1.8f, 12.8f) });
                    g.DrawLine(pen, 8f, 8.2f, 8f, 11.6f);
                    g.DrawLine(pen, 6.3f, 9.9f, 9.7f, 9.9f);
                    break;
                case IconKind.ChevronDown:
                    g.DrawLines(pen, new PointF[] { new PointF(3.8f, 6f), new PointF(8f, 10.2f), new PointF(12.2f, 6f) });
                    break;
                case IconKind.Cut:
                    g.DrawEllipse(pen, 1.8f, 2.4f, 4.3f, 4.3f);
                    g.DrawEllipse(pen, 1.8f, 9.3f, 4.3f, 4.3f);
                    g.DrawLine(pen, 5.6f, 5.6f, 13.8f, 12.6f);
                    g.DrawLine(pen, 5.6f, 10.4f, 13.8f, 3.4f);
                    break;
                case IconKind.Copy:
                    g.DrawRoundedRectangle(pen, 5.4f, 2.4f, 8.2f, 9.2f, 1.2f);
                    g.DrawRoundedRectangle(pen, 2.4f, 5.4f, 8.2f, 8.2f, 1.2f);
                    break;
                case IconKind.Paste:
                    g.DrawRoundedRectangle(pen, 3.1f, 3.2f, 9.8f, 11f, 1.4f);
                    g.DrawRoundedRectangle(pen, 5.6f, 1.8f, 4.8f, 2.8f, 0.8f);
                    g.DrawLine(pen, 5.7f, 8.2f, 10.3f, 8.2f);
                    g.DrawLine(pen, 5.7f, 10.6f, 9.2f, 10.6f);
                    break;
                case IconKind.Rename:
                    g.DrawRoundedRectangle(pen, 1.8f, 4.4f, 12.4f, 8.4f, 1.2f);
                    g.DrawLine(pen, 5f, 6.8f, 8.2f, 6.8f);
                    g.DrawLine(pen, 5f, 9.6f, 7f, 9.6f);
                    g.DrawLine(pen, 11f, 6f, 11f, 11.2f);
                    g.DrawLine(pen, 9.9f, 6f, 12.1f, 6f);
                    g.DrawLine(pen, 9.9f, 11.2f, 12.1f, 11.2f);
                    break;
                case IconKind.Delete:
                    g.DrawLine(pen, 2.4f, 4.4f, 13.6f, 4.4f);
                    g.DrawLines(pen, new PointF[] { new PointF(6f, 4.4f), new PointF(6.2f, 2.8f), new PointF(9.8f, 2.8f), new PointF(10f, 4.4f) });
                    g.DrawLines(pen, new PointF[] { new PointF(3.8f, 4.7f), new PointF(4.7f, 13.3f), new PointF(11.3f, 13.3f), new PointF(12.2f, 4.7f) });
                    g.DrawLine(pen, 6.6f, 7.2f, 6.9f, 11f);
                    g.DrawLine(pen, 9.4f, 7.2f, 9.1f, 11f);
                    break;
                case IconKind.Sort:
                    g.DrawLine(pen, 5f, 12.6f, 5f, 3.4f);
                    g.DrawLines(pen, new PointF[] { new PointF(2.5f, 6f), new PointF(5f, 3.4f), new PointF(7.5f, 6f) });
                    g.DrawLine(pen, 11f, 3.4f, 11f, 12.6f);
                    g.DrawLines(pen, new PointF[] { new PointF(8.5f, 10f), new PointF(11f, 12.6f), new PointF(13.5f, 10f) });
                    break;
                case IconKind.View:
                    g.DrawLine(pen, 6.2f, 4.2f, 13.6f, 4.2f);
                    g.DrawLine(pen, 6.2f, 8f, 13.6f, 8f);
                    g.DrawLine(pen, 6.2f, 11.8f, 13.6f, 11.8f);
                    g.FillEllipse(brush, 2.2f, 3.4f, 1.7f, 1.7f);
                    g.FillEllipse(brush, 2.2f, 7.2f, 1.7f, 1.7f);
                    g.FillEllipse(brush, 2.2f, 11f, 1.7f, 1.7f);
                    break;
                case IconKind.Eye:
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddBezier(1.4f, 8f, 4.2f, 3.4f, 11.8f, 3.4f, 14.6f, 8f);
                        p.AddBezier(14.6f, 8f, 11.8f, 12.6f, 4.2f, 12.6f, 1.4f, 8f);
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawEllipse(pen, 5.8f, 5.8f, 4.4f, 4.4f);
                    break;
                case IconKind.Panel:
                    g.DrawRoundedRectangle(pen, 1.8f, 2.6f, 12.4f, 10.8f, 1.4f);
                    g.DrawLine(pen, 9.6f, 3f, 9.6f, 13f);
                    g.DrawLine(pen, 3.9f, 6f, 7.5f, 6f);
                    g.DrawLine(pen, 3.9f, 8.6f, 7f, 8.6f);
                    break;
                case IconKind.Help:
                    g.DrawEllipse(pen, 1.9f, 1.9f, 12.2f, 12.2f);
                    g.DrawArc(pen, 5.5f, 4.2f, 5.1f, 4.8f, 190f, 210f);
                    g.DrawLine(pen, 8.05f, 9.1f, 8.05f, 10.2f);
                    g.FillEllipse(brush, 7.25f, 11.7f, 1.6f, 1.6f);
                    break;
                case IconKind.Info:
                    g.DrawEllipse(pen, 1.9f, 1.9f, 12.2f, 12.2f);
                    g.DrawLine(pen, 8f, 7.2f, 8f, 11.5f);
                    g.FillEllipse(brush, 7.2f, 4.2f, 1.6f, 1.6f);
                    break;
                case IconKind.Search:
                    g.DrawEllipse(pen, 2.2f, 2.2f, 8.6f, 8.6f);
                    g.DrawLine(pen, 9.8f, 9.8f, 13.8f, 13.8f);
                    break;
                case IconKind.Close:
                    g.DrawLine(pen, 4.2f, 4.2f, 11.8f, 11.8f);
                    g.DrawLine(pen, 11.8f, 4.2f, 4.2f, 11.8f);
                    break;
                case IconKind.Home:
                    g.DrawLines(pen, new PointF[] { new PointF(1.8f, 8f), new PointF(8f, 2.3f), new PointF(14.2f, 8f) });
                    g.DrawLines(pen, new PointF[] { new PointF(3.5f, 6.9f), new PointF(3.5f, 13.4f), new PointF(12.5f, 13.4f), new PointF(12.5f, 6.9f) });
                    g.DrawLines(pen, new PointF[] { new PointF(6.4f, 13.4f), new PointF(6.4f, 9.5f), new PointF(9.6f, 9.5f), new PointF(9.6f, 13.4f) });
                    break;
                case IconKind.Desktop:
                    g.DrawRoundedRectangle(pen, 1.5f, 2.3f, 13f, 9f, 1.3f);
                    g.DrawLine(pen, 8f, 11.4f, 8f, 13.5f);
                    g.DrawLine(pen, 5.4f, 13.5f, 10.6f, 13.5f);
                    break;
                case IconKind.Download:
                    g.DrawLine(pen, 8f, 2.2f, 8f, 10.4f);
                    g.DrawLines(pen, new PointF[] { new PointF(4.4f, 7.1f), new PointF(8f, 10.7f), new PointF(11.6f, 7.1f) });
                    g.DrawLine(pen, 2.6f, 13.4f, 13.4f, 13.4f);
                    break;
                case IconKind.Document:
                case IconKind.NewText:
                    g.DrawLines(pen, new PointF[] { new PointF(3.6f, 1.8f), new PointF(9.3f, 1.8f), new PointF(12.4f, 4.9f), new PointF(12.4f, 14.2f), new PointF(3.6f, 14.2f), new PointF(3.6f, 1.8f) });
                    g.DrawLines(pen, new PointF[] { new PointF(9.3f, 1.8f), new PointF(9.3f, 4.9f), new PointF(12.4f, 4.9f) });
                    if (k == IconKind.NewText)
                    {
                        g.DrawLine(pen, 8f, 8f, 8f, 12f);
                        g.DrawLine(pen, 6f, 10f, 10f, 10f);
                    }
                    else
                    {
                        g.DrawLine(pen, 5.8f, 8.2f, 10.2f, 8.2f);
                        g.DrawLine(pen, 5.8f, 10.8f, 10.2f, 10.8f);
                    }
                    break;
                case IconKind.Picture:
                    g.DrawRoundedRectangle(pen, 1.8f, 2.8f, 12.4f, 10.4f, 1.4f);
                    g.DrawEllipse(pen, 4.2f, 5f, 2.2f, 2.2f);
                    g.DrawLines(pen, new PointF[] { new PointF(2.6f, 12.2f), new PointF(6.4f, 8.4f), new PointF(8.8f, 10.6f), new PointF(10.7f, 8.2f), new PointF(13.2f, 11.2f) });
                    break;
                case IconKind.Music:
                    g.DrawLine(pen, 6f, 11.6f, 6f, 3.4f);
                    g.DrawLine(pen, 12f, 9.8f, 12f, 2.2f);
                    g.DrawLine(pen, 6f, 3.6f, 12f, 2.4f);
                    g.DrawLine(pen, 6f, 5.8f, 12f, 4.6f);
                    g.DrawEllipse(pen, 2.4f, 10.6f, 4f, 3.1f);
                    g.DrawEllipse(pen, 8.4f, 8.8f, 4f, 3.1f);
                    break;
                case IconKind.Video:
                    g.DrawRoundedRectangle(pen, 1.6f, 3.4f, 12.8f, 9.2f, 1.5f);
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddPolygon(new PointF[] { new PointF(6.6f, 5.7f), new PointF(6.6f, 10.3f), new PointF(10.5f, 8f) });
                        g.DrawPath(pen, p);
                    }
                    break;
                case IconKind.Drive:
                    g.DrawRoundedRectangle(pen, 1.4f, 4.4f, 13.2f, 7.2f, 1.6f);
                    g.DrawLine(pen, 3.6f, 8.2f, 6.8f, 8.2f);
                    g.FillEllipse(brush, 10.4f, 7.5f, 1.5f, 1.5f);
                    break;
                case IconKind.Properties:
                    g.DrawLine(pen, 2.2f, 4.2f, 13.8f, 4.2f);
                    g.DrawLine(pen, 2.2f, 8f, 13.8f, 8f);
                    g.DrawLine(pen, 2.2f, 11.8f, 13.8f, 11.8f);
                    using (SolidBrush bg = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(bg, 4.8f, 2.6f, 3.2f, 3.2f);
                        g.FillEllipse(bg, 8.8f, 6.4f, 3.2f, 3.2f);
                        g.FillEllipse(bg, 4.2f, 10.2f, 3.2f, 3.2f);
                    }
                    g.DrawEllipse(pen, 5f, 2.8f, 2.8f, 2.8f);
                    g.DrawEllipse(pen, 9f, 6.6f, 2.8f, 2.8f);
                    g.DrawEllipse(pen, 4.4f, 10.4f, 2.8f, 2.8f);
                    break;
                case IconKind.OpenWith:
                    g.DrawLines(pen, new PointF[] { new PointF(8.2f, 2.3f), new PointF(2.6f, 2.3f), new PointF(2.6f, 13.4f), new PointF(13.6f, 13.4f), new PointF(13.6f, 8f) });
                    g.DrawLine(pen, 7.4f, 8.6f, 13.8f, 2.2f);
                    g.DrawLines(pen, new PointF[] { new PointF(9.6f, 2.2f), new PointF(13.8f, 2.2f), new PointF(13.8f, 6.4f) });
                    break;
                case IconKind.Terminal:
                    g.DrawRoundedRectangle(pen, 1.6f, 2.6f, 12.8f, 10.8f, 1.4f);
                    g.DrawLines(pen, new PointF[] { new PointF(4.3f, 5.8f), new PointF(6.7f, 8f), new PointF(4.3f, 10.2f) });
                    g.DrawLine(pen, 8.2f, 10.4f, 11.4f, 10.4f);
                    break;
                case IconKind.Pin:
                    g.DrawLines(pen, new PointF[] { new PointF(5.2f, 2.6f), new PointF(10.8f, 2.6f), new PointF(10.1f, 6f), new PointF(12.2f, 8.4f), new PointF(3.8f, 8.4f), new PointF(5.9f, 6f), new PointF(5.2f, 2.6f) });
                    g.DrawLine(pen, 8f, 8.4f, 8f, 13.8f);
                    break;
                case IconKind.Link:
                    g.DrawArc(pen, 1.5f, 5.2f, 7f, 5.6f, 90f, 180f);
                    g.DrawArc(pen, 7.5f, 5.2f, 7f, 5.6f, -90f, 180f);
                    g.DrawLine(pen, 5.2f, 8f, 10.8f, 8f);
                    break;
                case IconKind.ArrowRight:
                    g.DrawLine(pen, 2.6f, 8f, 13.2f, 8f);
                    g.DrawLines(pen, new PointF[] { new PointF(9.4f, 4.2f), new PointF(13.4f, 8f), new PointF(9.4f, 11.8f) });
                    break;
                case IconKind.More:
                    g.FillEllipse(brush, 2.2f, 7.1f, 1.8f, 1.8f);
                    g.FillEllipse(brush, 7.1f, 7.1f, 1.8f, 1.8f);
                    g.FillEllipse(brush, 12f, 7.1f, 1.8f, 1.8f);
                    break;
            }
        }

        private static void ArrowHead(Graphics g, Pen pen, float x, float y, float directionDeg, float size)
        {
            double baseRad = directionDeg * Math.PI / 180.0;
            for (int i = -1; i <= 1; i += 2)
            {
                double a = baseRad + Math.PI + i * 0.72;
                g.DrawLine(pen, x, y, x + (float)(Math.Cos(a) * size), y + (float)(Math.Sin(a) * size));
            }
        }

        private static void DrawRoundedRectangle(this Graphics g, Pen pen, float x, float y, float w, float h, float r)
        {
            using (GraphicsPath p = RoundRect(new RectangleF(x, y, w, h), r))
                g.DrawPath(pen, p);
        }

        /// <summary>Builds a rounded Region for native controls so their corners match the theme.</summary>
        public static Region RoundedRegion(Rectangle bounds, float radius)
        {
            using (GraphicsPath p = RoundRect(new RectangleF(0, 0, bounds.Width, bounds.Height), radius))
                return new Region(p);
        }
    }
}
