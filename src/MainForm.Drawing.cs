using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm
    {
        // ---- Selection snapshot (fast lookup for owner-draw) --------------------------

        private void MarkSelectionDirty() { _selectedDirty = true; }

        private HashSet<int> SelectedSet()
        {
            if (_selectedDirty)
            {
                _selectedSet.Clear();
                foreach (int i in _list.SelectedIndices) _selectedSet.Add(i);
                _selectedDirty = false;
            }
            return _selectedSet;
        }

        // ---- Hover -------------------------------------------------------------------

        private void OnListMouseMove(object sender, MouseEventArgs e)
        {
            ListViewHitTestInfo hit = _list.HitTest(e.X, e.Y);
            SetHoverRow(hit.Item == null ? -1 : hit.Item.Index);
        }

        private void SetHoverRow(int index)
        {
            if (index == _hoverIndex) return;
            int old = _hoverIndex;
            _hoverIndex = index;
            InvalidateRow(old);
            InvalidateRow(index);
        }

        private void InvalidateRow(int index)
        {
            if (index < 0 || index >= _entries.Count) return;
            Rectangle r = _list.GetItemRect(index, ItemBoundsPortion.Entire);
            if (r.Height > 0) _list.Invalidate(r);
        }

        // ---- Owner draw --------------------------------------------------------------

        private void OnDrawItem(object sender, DrawListViewItemEventArgs e)
        {
            int i = e.ItemIndex;
            if (i < 0 || i >= _entries.Count) return;

            bool selected = SelectedSet().Contains(i);
            Color bg = selected
                ? (_list.Focused ? Theme.RowSelected : Theme.RowSelectedInactive)
                : (i == _hoverIndex ? Theme.RowHover : Theme.Surface);

            using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);
        }

        private void OnDrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            int i = e.ItemIndex;
            if (i < 0 || i >= _entries.Count) return;

            FileEntry f = _entries[i];
            Rectangle b = e.Bounds;
            Color textColor = f.IsHidden ? Theme.TextMuted : Theme.TextPrimary;
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

            if (e.ColumnIndex == 0)
            {
                int iconW = 0;
                if (_icons != null)
                {
                    int iconIndex = _icons.GetIconIndex(f, _currentDir);
                    iconW = _icons.Images.ImageSize.Width;
                    int iy = b.Y + (b.Height - iconW) / 2;
                    _icons.Images.Draw(e.Graphics, b.X + Theme.S(10), iy, iconIndex);
                }

                int tx = b.X + Theme.S(10) + iconW + Theme.S(8);
                Rectangle tb = new Rectangle(tx, b.Y, Math.Max(0, b.Right - tx - Theme.S(4)), b.Height);
                Theme.DrawText(e.Graphics, f.Name, Theme.Ui, textColor, tb,
                    flags | TextFormatFlags.Left);
            }
            else
            {
                Color c = e.ColumnIndex == 3 ? Theme.TextSecondary : textColor;
                Rectangle tb = new Rectangle(b.X + Theme.S(6), b.Y,
                    Math.Max(0, b.Width - Theme.S(12)), b.Height);
                if (e.ColumnIndex == 1) flags |= TextFormatFlags.Right;
                Theme.DrawText(e.Graphics, e.SubItem.Text, Theme.Ui, c, tb, flags);
            }
        }

        private void OnDrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle b = e.Bounds;

            using (SolidBrush bg = new SolidBrush(Theme.SurfaceAlt)) g.FillRectangle(bg, b);
            using (Pen p = new Pen(Theme.Border))
                g.DrawLine(p, b.Left, b.Bottom - 1, b.Right, b.Bottom - 1);

            Rectangle tb = new Rectangle(b.X + Theme.S(8), b.Y,
                Math.Max(0, b.Width - Theme.S(16)), b.Height - Theme.S(2));

            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (e.Header.TextAlign == HorizontalAlignment.Right) flags |= TextFormatFlags.Right;

            Theme.DrawText(g, e.Header.Text, Theme.SmallBold, Theme.TextSecondary, tb, flags);
        }

        // ---- Column sizing -----------------------------------------------------------

        private bool _adjustingColumns;
        private static readonly int[] BaseColumnWidths = { 380, 100, 130, 170 };

        /// <summary>
        /// Fits the four columns to the list width: proportional shrink on narrow
        /// windows (preview pane open), leftover space goes to the last column.
        /// </summary>
        private void LayoutColumns()
        {
            if (_adjustingColumns || _list == null || _list.Columns.Count != BaseColumnWidths.Length) return;

            _adjustingColumns = true;
            try
            {
                int client = _list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - Theme.S(10);
                if (client < Theme.S(80)) client = _list.ClientSize.Width;

                int[] widths = new int[BaseColumnWidths.Length];
                int total = 0;
                for (int i = 0; i < widths.Length; i++)
                {
                    widths[i] = (int)Math.Round(BaseColumnWidths[i] * Theme.Scale);
                    total += widths[i];
                }

                if (client < total)
                {
                    double factor = client / (double)total;
                    total = 0;
                    for (int i = 0; i < widths.Length; i++)
                    {
                        widths[i] = Math.Max(Theme.S(34), (int)(widths[i] * factor));
                        total += widths[i];
                    }
                }

                if (client > total)
                    widths[widths.Length - 1] += client - total;

                for (int i = 0; i < widths.Length; i++)
                    _list.Columns[i].Width = widths[i];
            }
            finally { _adjustingColumns = false; }
        }
    }
}
