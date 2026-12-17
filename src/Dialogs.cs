using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FastExplorer
{
    /// <summary>
    /// Borderless, theme-painted dialog base: rounded region, hairline border,
    /// drag-anywhere header, Esc to close and a vector close button.
    /// </summary>
    internal class ThemedDialog : Form
    {
        protected readonly IconButton CloseButton;

        private Point _dragStart;
        private bool _dragging;

        public ThemedDialog()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ShowIcon = false;
            MaximizeBox = false;
            MinimizeBox = false;
            KeyPreview = true;
            BackColor = Theme.Surface;
            ForeColor = Theme.TextPrimary;
            Font = Theme.Ui;
            DoubleBuffered = true;
            Padding = new Padding(1);

            CloseButton = new IconButton();
            CloseButton.Kind = IconKind.Close;
            CloseButton.Size = new Size(Theme.S(26), Theme.S(26));
            CloseButton.Click += delegate { Close(); };
            Controls.Add(CloseButton);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            CloseButton.Location = new Point(
                ClientSize.Width - CloseButton.Width - Theme.S(10), Theme.S(10));
        }

        protected void ApplyRoundedRegion()
        {
            Region old = Region;
            Region = Theme.RoundedRegion(new Rectangle(0, 0, Width, Height), Theme.Sf(8));
            if (old != null) old.Dispose();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.DrawRounded(e.Graphics, r, Theme.Sf(8), Color.Transparent, Theme.BorderStrong, 1f);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                Close();
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _dragStart = e.Location;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging)
            {
                Point p = PointToScreen(e.Location);
                Location = new Point(p.X - _dragStart.X, p.Y - _dragStart.Y);
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            base.OnMouseUp(e);
        }
    }

    /// <summary>Shortcut and feature reference.</summary>
    internal sealed class HelpDialog : ThemedDialog
    {
        public HelpDialog()
        {
            Text = "Help";
            ClientSize = new Size(Theme.S(560), Theme.S(440));
            ApplyRoundedRegion();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            int x = Theme.S(24);
            int w = ClientSize.Width - Theme.S(48);
            int y = Theme.S(20);

            TextRenderer.DrawText(g, "Help", Theme.Title,
                new Rectangle(x, y, w, Theme.S(34)), Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            y += Theme.S(46);

            y = DrawEntry(g, x, y, w, "Navigating",
                "Alt+Left / Alt+Right (or the toolbar arrows) go back and forward. Backspace goes up one folder. Click a folder in the sidebar, or type a path in the address bar and press Enter \u2014 Esc restores it.");
            y = DrawEntry(g, x, y, w, "Working with files",
                "Enter opens the selected item, F2 renames, Delete sends to the Recycle Bin, Ctrl+C / Ctrl+X / Ctrl+V copy, cut and paste, Ctrl+Shift+N makes a new folder and F5 refreshes the view.");
            y = DrawEntry(g, x, y, w, "Finding things",
                "Type a few letters in the list to jump to a matching file. The search box filters the current folder as you type; clear it to show everything again. Ctrl+H toggles hidden files.");
            DrawEntry(g, x, y, w, "Why it stays fast",
                "Folders stream in the background with FindFirstFileExW, icons are cached per file type, and sorting uses the same natural order as Windows Explorer, so huge folders stay responsive.");
        }

        private static int DrawEntry(Graphics g, int x, int y, int w, string title, string body)
        {
            TextRenderer.DrawText(g, title, Theme.UiBold, new Rectangle(x, y, w, Theme.S(18)),
                Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            y += Theme.S(21);

            Size size = TextRenderer.MeasureText(g, body, Theme.Small,
                new Size(w, int.MaxValue), TextFormatFlags.WordBreak);
            TextRenderer.DrawText(g, body, Theme.Small, new Rectangle(x, y, w, size.Height),
                Theme.TextSecondary, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            return y + size.Height + Theme.S(14);
        }
    }

    /// <summary>Version and credits, with clickable author links.</summary>
    internal sealed class AboutDialog : ThemedDialog
    {
        private readonly LinkLabel _github, _instagram;

        public AboutDialog()
        {
            Text = "About FastExplorer";
            ClientSize = new Size(Theme.S(480), Theme.S(320));

            _github = MakeLink("https://github.com/aamirpali");
            _instagram = MakeLink("https://instagram.com/ameer.baksh5");
            Controls.Add(_github);
            Controls.Add(_instagram);

            ApplyRoundedRegion();
        }

        private LinkLabel MakeLink(string url)
        {
            LinkLabel link = new LinkLabel();
            link.Text = url;
            link.AutoSize = true;
            link.Font = Theme.Ui;
            link.LinkColor = Theme.Accent;
            link.ActiveLinkColor = Theme.AccentDark;
            link.VisitedLinkColor = Theme.Accent;
            link.BackColor = Theme.Surface;
            link.LinkClicked += delegate { OpenUrl(url); };
            return link;
        }

        private void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open the link.\n\n" + ex.Message,
                    "FastExplorer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            int x = Theme.S(30) + Theme.S(76);
            _github.Location = new Point(x, Theme.S(190));
            _instagram.Location = new Point(x, Theme.S(228));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int x = Theme.S(30);
            int w = ClientSize.Width - Theme.S(60);

            Rectangle mark = new Rectangle(x, Theme.S(28), Theme.S(56), Theme.S(56));
            Theme.FillRounded(g, mark, Theme.Sf(10), Theme.Accent);
            Theme.DrawIcon(g, IconKind.Folder,
                new RectangleF(mark.X + Theme.S(14), mark.Y + Theme.S(14), Theme.S(28), Theme.S(28)),
                Color.White, 1.4f);

            TextRenderer.DrawText(g, "FastExplorer", Theme.Title,
                new Rectangle(x + Theme.S(72), Theme.S(30), w - Theme.S(72), Theme.S(30)),
                Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "Fast, native file browsing for Windows", Theme.Small,
                new Rectangle(x + Theme.S(72), Theme.S(58), w - Theme.S(72), Theme.S(20)),
                Theme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            using (Pen p = new Pen(Theme.Border)) g.DrawLine(p, x, Theme.S(108), x + w, Theme.S(108));

            TextRenderer.DrawText(g, "Version 2.0  \u00B7  x64  \u00B7  Windows 7 SP1 and later",
                Theme.Small, new Rectangle(x, Theme.S(124), w, Theme.S(20)), Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "Credits", Theme.Section,
                new Rectangle(x, Theme.S(160), w, Theme.S(20)), Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "GitHub", Theme.Ui,
                new Rectangle(x, Theme.S(190), Theme.S(76), Theme.S(20)), Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "Instagram", Theme.Ui,
                new Rectangle(x, Theme.S(228), Theme.S(76), Theme.S(20)), Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "Built for Windows 7 SP1 through Windows 11.",
                Theme.Small, new Rectangle(x, Theme.S(274), w, Theme.S(20)), Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
    }
}
