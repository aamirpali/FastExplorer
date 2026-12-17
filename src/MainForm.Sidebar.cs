using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm
    {
        // ---- Sidebar -----------------------------------------------------------------

        private void BuildSidebar()
        {
            _sidebar = new ListBox();
            _sidebar.Dock = DockStyle.Left;
            _sidebar.Width = Theme.S(210);
            _sidebar.BorderStyle = BorderStyle.None;
            _sidebar.BackColor = Theme.SidebarBg;
            _sidebar.ForeColor = Theme.TextPrimary;
            _sidebar.Font = Theme.Ui;
            _sidebar.DrawMode = DrawMode.OwnerDrawVariable;
            _sidebar.ItemHeight = Theme.S(32);
            _sidebar.IntegralHeight = false;
            _sidebar.DrawItem += OnDrawNavItem;
            _sidebar.MeasureItem += OnMeasureNavItem;
            _sidebar.SelectedIndexChanged += OnNavSelected;
        }

        private void PopulateSidebar()
        {
            _updatingUi = true;
            try
            {
                _sidebar.Items.Clear();

                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                AddNav("Home", profile, IconKind.Home);
                AddNav("Desktop", Folder(Environment.SpecialFolder.Desktop), IconKind.Desktop);

                string downloads = string.IsNullOrEmpty(profile) ? null : Path.Combine(profile, "Downloads");
                AddNav("Downloads", downloads, IconKind.Download);

                AddNav("Documents", Folder(Environment.SpecialFolder.MyDocuments), IconKind.Document);
                AddNav("Pictures", Folder(Environment.SpecialFolder.MyPictures), IconKind.Picture);
                AddNav("Music", Folder(Environment.SpecialFolder.MyMusic), IconKind.Music);
                AddNav("Videos", Folder(Environment.SpecialFolder.MyVideos), IconKind.Video);

                _sidebar.Items.Add(NavItem.Separator());
                _sidebar.Items.Add(NavItem.Header("This PC"));

                foreach (DriveInfo d in GetDrives())
                {
                    try
                    {
                        string text;
                        string label = "";
                        if (d.IsReady) label = d.VolumeLabel;
                        if (!string.IsNullOrEmpty(label))
                            text = label + " (" + d.Name.TrimEnd('\\') + ")";
                        else
                            text = d.DriveType + " (" + d.Name.TrimEnd('\\') + ")";
                        _sidebar.Items.Add(NavItem.Link(text, d.Name, IconKind.Drive));
                    }
                    catch { }
                }
            }
            finally { _updatingUi = false; }
        }

        private static string Folder(Environment.SpecialFolder special)
        {
            string p = Environment.GetFolderPath(special);
            return string.IsNullOrEmpty(p) ? null : p;
        }

        private void AddNav(string text, string path, IconKind icon)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;
            _sidebar.Items.Add(NavItem.Link(text, path, icon));
        }

        private void OnMeasureNavItem(object sender, MeasureItemEventArgs e)
        {
            NavItem ni = null;
            if (e.Index >= 0 && e.Index < _sidebar.Items.Count)
                ni = _sidebar.Items[e.Index] as NavItem;

            if (ni == null) { e.ItemHeight = Theme.S(30); return; }

            switch (ni.Kind)
            {
                case NavItem.NavKind.Header: e.ItemHeight = Theme.S(26); break;
                case NavItem.NavKind.Separator: e.ItemHeight = Theme.S(12); break;
                default: e.ItemHeight = Theme.S(32); break;
            }
        }

        private void OnDrawNavItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _sidebar.Items.Count) return;

            Graphics g = e.Graphics;
            Rectangle b = e.Bounds;
            using (SolidBrush bg = new SolidBrush(Theme.SidebarBg)) g.FillRectangle(bg, b);

            NavItem ni = _sidebar.Items[e.Index] as NavItem;
            if (ni == null) return;

            if (ni.Kind == NavItem.NavKind.Separator)
            {
                using (Pen p = new Pen(Theme.Border))
                    g.DrawLine(p, b.X + Theme.S(14), b.Y + b.Height / 2, b.Right - Theme.S(14), b.Y + b.Height / 2);
                return;
            }

            if (ni.Kind == NavItem.NavKind.Header)
            {
                Theme.DrawText(g, ni.Text, Theme.Section, Theme.TextSecondary,
                    new Rectangle(b.X + Theme.S(14), b.Y, b.Width - Theme.S(20), b.Height),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Rectangle r = new Rectangle(b.X + Theme.S(6), b.Y + Theme.S(2),
                b.Width - Theme.S(12), b.Height - Theme.S(4));

            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (selected) Theme.FillRounded(g, r, Theme.Sf(4), Theme.NavSelected);

            Color c = selected ? Theme.TextPrimary : Theme.IconColor;
            int iconSz = Theme.S(16);
            RectangleF ir = new RectangleF(r.X + Theme.S(10), r.Y + (r.Height - iconSz) / 2f, iconSz, iconSz);
            Theme.DrawIcon(g, ni.Icon, ir, c, 1.3f);

            int tx = (int)ir.Right + Theme.S(10);
            int tw = Math.Max(0, r.Right - tx - Theme.S(6));
            Theme.DrawText(g, ni.Text, Theme.Ui, c, new Rectangle(tx, r.Y, tw, r.Height),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void OnNavSelected(object sender, EventArgs e)
        {
            if (_updatingUi) return;
            NavItem ni = _sidebar.SelectedItem as NavItem;
            if (ni == null || ni.Path == null) return;
            if (!Directory.Exists(ni.Path))
            {
                SetStatusMessage("Folder not found: " + ni.Path);
                return;
            }
            Navigate(ni.Path, true);
        }

        private void SyncSidebarSelection()
        {
            if (_sidebar == null || _currentDir == null) return;
            string cur = _currentDir.TrimEnd('\\');
            for (int i = 0; i < _sidebar.Items.Count; i++)
            {
                NavItem ni = _sidebar.Items[i] as NavItem;
                if (ni == null || ni.Path == null) continue;
                if (string.Equals(ni.Path.TrimEnd('\\'), cur, StringComparison.OrdinalIgnoreCase))
                {
                    if (_sidebar.SelectedIndex != i) _sidebar.SelectedIndex = i;
                    return;
                }
            }
            if (_sidebar.SelectedIndex != -1) _sidebar.ClearSelected();
        }

        private sealed class NavItem
        {
            public enum NavKind { Link, Header, Separator }

            public readonly NavKind Kind;
            public readonly string Text;
            public readonly string Path;
            public readonly IconKind Icon;

            private NavItem(NavKind kind, string text, string path, IconKind icon)
            {
                Kind = kind;
                Text = text;
                Path = path;
                Icon = icon;
            }

            public static NavItem Link(string text, string path, IconKind icon)
            {
                return new NavItem(NavKind.Link, text, path, icon);
            }

            public static NavItem Header(string text)
            {
                return new NavItem(NavKind.Header, text, null, IconKind.None);
            }

            public static NavItem Separator()
            {
                return new NavItem(NavKind.Separator, "", null, IconKind.None);
            }

            public override string ToString() { return Text; }
        }
    }
}
