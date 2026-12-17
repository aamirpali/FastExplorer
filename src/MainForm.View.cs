using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm
    {
        // ---- View state ---------------------------------------------------------------

        private IconButton _btnView;
        private ContextMenuStrip _viewMenu;
        private ToolStripMenuItem _miPreview, _miCompact, _miViewHidden;
        private Panel _listRow, _previewPanel;
        private Splitter _previewSplitter;
        private bool _previewVisible = true;
        private bool _compactRows = false;
        private Image _previewImage;
        private string _previewPath;

        private static readonly string[] ImageExtensions =
        {
            ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".webp", ".tif", ".tiff"
        };

        private static ImageList MakeRowSpacer(int height)
        {
            ImageList list = new ImageList();
            list.ColorDepth = ColorDepth.Depth32Bit;
            list.ImageSize = new Size(1, height);
            list.Images.Add(new Bitmap(1, height));
            return list;
        }

        // ---- Layout -------------------------------------------------------------------

        private void BuildPreview()
        {
            _previewPanel = new Panel();
            _previewPanel.Dock = DockStyle.Right;
            _previewPanel.Width = Theme.S(260);
            _previewPanel.BackColor = Theme.Surface;
            _previewPanel.Paint += OnPreviewPaint;
            _previewPanel.Visible = _previewVisible;

            // Drag the splitter to resize the preview pane.
            _previewSplitter = new Splitter();
            _previewSplitter.Dock = DockStyle.Right;
            _previewSplitter.Width = Theme.S(5);
            _previewSplitter.MinSize = Theme.S(180);
            _previewSplitter.MinExtra = Theme.S(280);
            _previewSplitter.BackColor = Theme.Surface;
            _previewSplitter.Cursor = Cursors.VSplit;
            _previewSplitter.Visible = _previewVisible;
            _previewPanel.VisibleChanged += delegate { _previewSplitter.Visible = _previewPanel.Visible; };

            _listRow = new Panel();
            _listRow.Dock = DockStyle.Fill;
            _listRow.BackColor = Theme.Surface;
            _listRow.Controls.Add(_list);
            _listRow.Controls.Add(_previewSplitter);
            _listRow.Controls.Add(_previewPanel);
        }

        // ---- View menu ----------------------------------------------------------------

        private void BuildViewMenu()
        {
            _viewMenu = new ContextMenuStrip();
            _viewMenu.Font = Theme.Ui;
            _viewMenu.Renderer = new MenuRenderer();

            _miPreview = new ToolStripMenuItem("Preview pane", null, delegate { TogglePreview(); });
            _miCompact = new ToolStripMenuItem("Compact rows", null, delegate { ToggleCompactRows(); });
            _miViewHidden = new ToolStripMenuItem("Show hidden items", null, delegate { ToggleHidden(); });

            _viewMenu.Items.Add(_miPreview);
            _viewMenu.Items.Add(_miCompact);
            _viewMenu.Items.Add(new ToolStripSeparator());
            _viewMenu.Items.Add(_miViewHidden);

            _viewMenu.Opening += delegate
            {
                _miPreview.Checked = _previewVisible;
                _miCompact.Checked = _compactRows;
                _miViewHidden.Checked = _showHidden;
            };
        }

        private void ShowViewMenu()
        {
            if (_viewMenu == null) BuildViewMenu();
            _viewMenu.Show(_btnView, new Point(0, _btnView.Height + Theme.S(2)));
        }

        private void TogglePreview()
        {
            _previewVisible = !_previewVisible;
            _previewPanel.Visible = _previewVisible;
            if (!_previewVisible && _previewImage != null)
            {
                _previewImage.Dispose();
                _previewImage = null;
                _previewPath = null;
            }
            UpdatePreview();
        }

        private void ToggleCompactRows()
        {
            _compactRows = !_compactRows;
            _list.SmallImageList = _compactRows ? _rowSpacerCompact : _rowSpacer;
            _list.Invalidate();
        }

        // ---- Preview pane -------------------------------------------------------------

        private void UpdatePreview()
        {
            if (_previewPanel == null) return;
            if (!_previewVisible)
            {
                if (_previewImage != null) { _previewImage.Dispose(); _previewImage = null; _previewPath = null; }
                return;
            }

            int sel = _list.SelectedIndices.Count > 0 ? _list.SelectedIndices[0] : -1;
            string path = null;
            FileEntry entry = null;
            if (sel >= 0 && sel < _entries.Count && _currentDir != null)
            {
                entry = _entries[sel];
                path = Path.Combine(_currentDir, entry.Name);
            }

            if (path != _previewPath)
            {
                if (_previewImage != null) { _previewImage.Dispose(); _previewImage = null; }
                _previewPath = path;
                if (path != null && entry != null) _previewImage = LoadPreviewImage(path, entry);
            }
            _previewPanel.Invalidate();
        }

        private Image LoadPreviewImage(string fullPath, FileEntry entry)
        {
            string ext = Path.GetExtension(entry.Name).ToLowerInvariant();
            if (Array.IndexOf(ImageExtensions, ext) < 0) return null;
            if (entry.Size > 30L * 1024 * 1024) return null;   // don't decode giant files

            try
            {
                using (FileStream fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image img = Image.FromStream(fs))
                    return new Bitmap(img);
            }
            catch { return null; }
        }

        private void OnPreviewPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen edge = new Pen(Theme.Border))
                g.DrawLine(edge, 0, 0, 0, _previewPanel.Height);

            int pad = Theme.S(14);
            int w = _previewPanel.Width - pad * 2;
            int y = Theme.S(12);

            Theme.DrawText(g, "Preview", Theme.Section, Theme.TextSecondary,
                new Rectangle(pad, y, w, Theme.S(20)),
                TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            y += Theme.S(28);

            using (Pen p = new Pen(Theme.Border))
                g.DrawLine(p, pad, y, _previewPanel.Width - pad, y);
            y += Theme.S(12);

            int sel = _list.SelectedIndices.Count > 0 ? _list.SelectedIndices[0] : -1;
            if (sel < 0 || sel >= _entries.Count)
            {
                Theme.DrawText(g, "Select a file to preview.", Theme.Small, Theme.TextMuted,
                    new Rectangle(pad, y, w, Theme.S(40)),
                    TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                return;
            }

            FileEntry f = _entries[sel];

            // Thumbnail / large glyph
            Rectangle thumb = new Rectangle(pad, y, w, Theme.S(130));
            Theme.FillRounded(g, thumb, Theme.Sf(6), Theme.SurfaceAlt);
            if (_previewImage != null)
            {
                DrawImageFit(g, _previewImage,
                    Rectangle.Inflate(thumb, -Theme.S(8), -Theme.S(8)));
            }
            else
            {
                IconKind big = f.IsDirectory ? IconKind.Folder : KindForExtension(Path.GetExtension(f.Name));
                float sz = Theme.Sf(44);
                Theme.DrawIcon(g, big,
                    new RectangleF(thumb.X + (thumb.Width - sz) / 2f, thumb.Y + (thumb.Height - sz) / 2f, sz, sz),
                    Theme.TextMuted, 1.2f);
            }
            y = thumb.Bottom + Theme.S(12);

            Size nameSize = TextRenderer.MeasureText(g, f.Name, Theme.UiBold,
                new Size(w, int.MaxValue), TextFormatFlags.WordBreak);
            TextRenderer.DrawText(g, f.Name, Theme.UiBold,
                new Rectangle(pad, y, w, nameSize.Height), Theme.TextPrimary,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            y += nameSize.Height + Theme.S(10);

            y = DrawMeta(g, pad, y, w, "Type", f.TypeLabel);
            y = DrawMeta(g, pad, y, w, "Size", f.IsDirectory ? "-" : f.SizeLabel);
            y = DrawMeta(g, pad, y, w, "Modified", f.Modified.ToString("yyyy-MM-dd HH:mm"));
            DrawMeta(g, pad, y, w, "Location", _currentDir ?? "");
        }

        private static int DrawMeta(Graphics g, int x, int y, int w, string label, string value)
        {
            TextRenderer.DrawText(g, label, Theme.Caption,
                new Rectangle(x, y, w, Theme.S(16)), Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            y += Theme.S(15);
            TextRenderer.DrawText(g, value, Theme.Small,
                new Rectangle(x, y, w, Theme.S(18)), Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            return y + Theme.S(22);
        }

        private static void DrawImageFit(Graphics g, Image img, Rectangle bounds)
        {
            if (img == null || bounds.Width <= 0 || bounds.Height <= 0) return;
            float sx = bounds.Width / (float)img.Width;
            float sy = bounds.Height / (float)img.Height;
            float s = Math.Min(sx, sy);
            int w = Math.Max(1, (int)(img.Width * s));
            int h = Math.Max(1, (int)(img.Height * s));
            Rectangle r = new Rectangle(bounds.X + (bounds.Width - w) / 2,
                bounds.Y + (bounds.Height - h) / 2, w, h);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(img, r);
        }

        private static IconKind KindForExtension(string ext)
        {
            ext = ext.ToLowerInvariant();
            switch (ext)
            {
                case ".mp3": case ".wav": case ".flac": case ".aac": case ".ogg": case ".wma":
                    return IconKind.Music;
                case ".mp4": case ".mkv": case ".avi": case ".mov": case ".wmv": case ".webm":
                    return IconKind.Video;
                case ".png": case ".jpg": case ".jpeg": case ".gif": case ".bmp": case ".ico": case ".webp":
                    return IconKind.Picture;
                default:
                    return IconKind.Document;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_previewImage != null) { _previewImage.Dispose(); _previewImage = null; }
                if (_rowSpacerCompact != null) { _rowSpacerCompact.Dispose(); _rowSpacerCompact = null; }
            }
            base.Dispose(disposing);
        }
    }
}
