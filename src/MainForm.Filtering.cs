using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm
    {
        // ---- Live filter / empty state -----------------------------------------------

        private void OnSearchChanged()
        {
            if (_suppressFilter) return;
            if (_searchHint != null) _searchHint.Visible = _searchBox.Text.Length == 0 && !_searchBox.Focused;
            RebuildView();
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                ClearSearch();
                RebuildView();
                _list.Focus();
            }
            else if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                if (_entries.Count > 0)
                {
                    _list.SelectedIndices.Clear();
                    _list.SelectedIndices.Add(0);
                    _list.EnsureVisible(0);
                }
                _list.Focus();
            }
        }

        private void ClearSearch()
        {
            if (_searchBox == null) return;
            _suppressFilter = true;
            try
            {
                _searchBox.Text = "";
                if (_searchHint != null) _searchHint.Visible = true;
            }
            finally { _suppressFilter = false; }
        }

        /// <summary>
        /// Plain text is a substring match; text containing * or ? is treated as a
        /// wildcard pattern against the whole file name (e.g. *.mp4, report?.txt).
        /// </summary>
        private static bool MatchesFilter(string name, string pattern)
        {
            if (pattern.Length == 0) return true;
            if (pattern.IndexOf('*') < 0 && pattern.IndexOf('?') < 0)
                return name.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0;
            return WildcardMatch(name, pattern);
        }

        private static bool WildcardMatch(string text, string pattern)
        {
            int t = 0, p = 0, starP = -1, starT = 0;
            while (t < text.Length)
            {
                if (p < pattern.Length &&
                    (pattern[p] == '?' || CharEquals(pattern[p], text[t])))
                {
                    t++;
                    p++;
                }
                else if (p < pattern.Length && pattern[p] == '*')
                {
                    starP = p;
                    starT = t;
                    p++;
                }
                else if (starP >= 0)
                {
                    p = starP + 1;
                    starT++;
                    t = starT;
                }
                else return false;
            }
            while (p < pattern.Length && pattern[p] == '*') p++;
            return p == pattern.Length;
        }

        private static bool CharEquals(char a, char b)
        {
            return char.ToUpperInvariant(a) == char.ToUpperInvariant(b);
        }

        private void RebuildView()
        {
            string q = _searchBox == null ? "" : _searchBox.Text.Trim();
            List<FileEntry> view = new List<FileEntry>(_allEntries.Count);
            for (int i = 0; i < _allEntries.Count; i++)
            {
                FileEntry f = _allEntries[i];
                if (MatchesFilter(f.Name, q)) view.Add(f);
            }
            view.Sort(CompareEntries);

            _entries = view;
            _itemCache = new ListViewItem[_entries.Count];
            _list.SelectedIndices.Clear();
            _list.VirtualListSize = _entries.Count;
            _selectedDirty = true;
            _list.Invalidate();
            UpdateStatus();
            UpdateEmptyState();
            LayoutColumns();
        }

        private void UpdateEmptyState()
        {
            if (_emptyLabel == null) return;

            string msg = null;
            if (_entries.Count == 0 && !_loading)
            {
                if (_searchBox != null && _searchBox.Text.Trim().Length > 0)
                    msg = "No items match your search.";
                else
                    msg = "This folder is empty.";
            }

            _emptyLabel.Text = msg ?? "";
            _emptyLabel.Visible = msg != null;
            if (_emptyLabel.Visible) _emptyLabel.BringToFront();
        }

        private void LayoutEmptyLabel()
        {
            if (_emptyLabel == null || _list == null || _content == null) return;

            int w = Math.Min(Theme.S(420), Math.Max(Theme.S(160), _list.Width - Theme.S(40)));
            int h = Theme.S(60);

            Rectangle onScreen = _list.RectangleToScreen(_list.ClientRectangle);
            Rectangle inContent = _content.RectangleToClient(onScreen);

            _emptyLabel.Bounds = new Rectangle(
                inContent.Left + (inContent.Width - w) / 2,
                inContent.Top + (inContent.Height - h) / 2,
                w, h);
        }
    }
}
