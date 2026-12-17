using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm
    {
        // ---- Scanning ---------------------------------------------------------------

        private void StartScan()
        {
            string dir = _currentDir;
            if (dir == null) return;

            if (_cts != null)
            {
                try { _cts.Cancel(); _cts.Dispose(); } catch { }
            }
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            _allEntries = new List<FileEntry>();
            _entries = new List<FileEntry>();
            _itemCache = new ListViewItem[0];
            _hoverIndex = -1;
            _selectedDirty = true;
            _list.VirtualListSize = 0;
            _list.Invalidate();
            _loading = true;
            UpdateStatus();
            UpdateEmptyState();
            UpdateCommandStates();

            Task.Factory.StartNew(delegate
            {
                try
                {
                    DirectoryScanner.Scan(dir, _showHidden, token,
                        delegate(List<FileEntry> batch)
                        {
                            Post(delegate
                            {
                                if (token.IsCancellationRequested) return;
                                AppendBatch(batch);
                            });
                        },
                        delegate(string err)
                        {
                            Post(delegate { if (!token.IsCancellationRequested) SetStatusMessage("Error: " + err); });
                        });
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex)
                {
                    Post(delegate { if (!token.IsCancellationRequested) SetStatusMessage("Error: " + ex.Message); });
                    return;
                }

                Post(delegate
                {
                    if (token.IsCancellationRequested) return;
                    _loading = false;
                    SortAndRefresh();
                    UpdateStatus();
                    UpdateSpaceStatus();
                    UpdateCommandStates();
                    if (_selectAfterLoad != null)
                    {
                        SelectByName(_selectAfterLoad);
                        _selectAfterLoad = null;
                    }
                });
            }, token);
        }

        private void Post(Action a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); } catch { }
        }

        private void AppendBatch(List<FileEntry> batch)
        {
            _allEntries.AddRange(batch);

            int oldLen = _entries.Count;
            string q = _searchBox == null ? "" : _searchBox.Text.Trim();
            if (q.Length == 0)
            {
                _entries.AddRange(batch);
            }
            else
            {
                foreach (FileEntry f in batch)
                    if (MatchesFilter(f.Name, q)) _entries.Add(f);
            }

            if (_entries.Count != oldLen)
            {
                // Grow the row cache geometrically instead of copying on every batch.
                if (_itemCache.Length < _entries.Count)
                {
                    int cap = Math.Max(_entries.Count, Math.Max(64, _itemCache.Length * 2));
                    ListViewItem[] nc = new ListViewItem[cap];
                    Array.Copy(_itemCache, nc, oldLen);
                    _itemCache = nc;
                }
                _list.VirtualListSize = _entries.Count;
                _list.Invalidate();
            }

            // Count-only status: no disk queries per batch.
            UpdateCountStatus();
            UpdateEmptyState();
        }

        private void SortAndRefresh()
        {
            _entries.Sort(CompareEntries);
            _itemCache = new ListViewItem[_entries.Count];
            _list.VirtualListSize = _entries.Count;
            _list.Invalidate();
            UpdateColumnHeaders();
            UpdateEmptyState();
            LayoutColumns();
        }

        private void UpdateColumnHeaders()
        {
            for (int i = 0; i < ColumnNames.Length && i < _list.Columns.Count; i++)
            {
                string arrow = "";
                if (i == _sortColumn) arrow = _sortAsc ? " \u25B2" : " \u25BC";
                _list.Columns[i].Text = ColumnNames[i] + arrow;
            }
        }

        private int CompareEntries(FileEntry a, FileEntry b)
        {
            // Folders always sort above files, regardless of direction.
            int byKind = b.IsDirectory.CompareTo(a.IsDirectory);
            if (byKind != 0) return byKind;

            int c;
            switch (_sortColumn)
            {
                case 1: c = a.Size.CompareTo(b.Size); break;
                case 2: c = string.Compare(a.TypeLabel, b.TypeLabel, StringComparison.OrdinalIgnoreCase); break;
                case 3: c = a.Modified.CompareTo(b.Modified); break;
                default: c = Native.StrCmpLogicalW(a.Name, b.Name); break;
            }
            if (!_sortAsc) c = -c;
            if (c == 0) c = Native.StrCmpLogicalW(a.Name, b.Name);
            return c;
        }

        /// <summary>Re-sorts the visible view; cheap enough to run while streaming.</summary>
        private void SortNow()
        {
            _list.BeginUpdate();
            try
            {
                _entries.Sort(CompareEntries);
                _itemCache = new ListViewItem[_entries.Count];
                _list.VirtualListSize = _entries.Count;
                _list.SelectedIndices.Clear();
            }
            finally { _list.EndUpdate(); }

            _selectedDirty = true;
            _list.Invalidate();
            UpdateColumnHeaders();
            UpdateStatus();
        }

        private void OnColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (e.Column == _sortColumn) _sortAsc = !_sortAsc;
            else { _sortColumn = e.Column; _sortAsc = true; }

            SortNow();
            _list.Focus();
        }

        // ---- Virtual list -----------------------------------------------------------

        private void OnRetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs e)
        {
            int i = e.ItemIndex;
            if (i < 0 || i >= _entries.Count) { e.Item = new ListViewItem(""); return; }

            ListViewItem item = _itemCache[i];
            if (item == null)
            {
                FileEntry f = _entries[i];
                item = new ListViewItem(f.Name);
                item.SubItems.Add(f.SizeLabel);
                item.SubItems.Add(f.TypeLabel);
                item.SubItems.Add(f.Modified.ToString("yyyy-MM-dd HH:mm"));
                _itemCache[i] = item;
            }
            e.Item = item;
        }

        private void SelectByName(string name)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (string.Equals(_entries[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    _list.SelectedIndices.Clear();
                    _list.SelectedIndices.Add(i);
                    _list.EnsureVisible(i);
                    return;
                }
            }
        }
    }
}
