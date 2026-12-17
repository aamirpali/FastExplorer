using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FastExplorer
{
    /// <summary>
    /// Input handling (keyboard, mouse, type-ahead) and the file operations
    /// exposed through the context menu and shortcuts.
    /// </summary>
    public partial class MainForm
    {
        private const int TypeAheadResetMs = 1200;

        // ---- Activation -------------------------------------------------------------

        private void OnItemActivate(object sender, EventArgs e)
        {
            ActivateSelected();
        }

        private void ActivateSelected()
        {
            if (_currentDir == null || _list.SelectedIndices.Count == 0) return;

            int i = _list.SelectedIndices[0];
            if (i < 0 || i >= _entries.Count) return;

            FileEntry f = _entries[i];
            string full = Path.Combine(_currentDir, f.Name);

            if (f.IsDirectory)
            {
                _selectAfterLoad = null;
                Navigate(full, true);
            }
            else
            {
                ShellOps.Open(full, false);
            }
        }

        // ---- Keyboard ---------------------------------------------------------------

        private void OnListKeyDown(object sender, KeyEventArgs e)
        {
            if (_currentDir == null) return;

            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ActivateSelected();
                return;
            }
            if (e.KeyCode == Keys.Back)
            {
                e.SuppressKeyPress = true;
                GoUp();
                return;
            }
            if (e.KeyCode == Keys.F5)
            {
                e.SuppressKeyPress = true;
                RefreshCurrent();
                return;
            }
            if (e.KeyCode == Keys.F2)
            {
                e.SuppressKeyPress = true;
                RenameSelection();
                return;
            }
            if (e.KeyCode == Keys.Delete)
            {
                e.SuppressKeyPress = true;
                DeleteSelection();
                return;
            }

            if (e.Alt && e.KeyCode == Keys.Left) { e.SuppressKeyPress = true; GoBack(); return; }
            if (e.Alt && e.KeyCode == Keys.Right) { e.SuppressKeyPress = true; GoForward(); return; }

            if (e.Control && !e.Alt)
            {
                if (e.Shift && e.KeyCode == Keys.N)
                {
                    e.SuppressKeyPress = true;
                    CreateNewFolder();
                    return;
                }

                switch (e.KeyCode)
                {
                    case Keys.A:
                        e.SuppressKeyPress = true;
                        SelectAllItems();
                        break;
                    case Keys.C:
                        e.SuppressKeyPress = true;
                        CopySelection(false);
                        break;
                    case Keys.X:
                        e.SuppressKeyPress = true;
                        CopySelection(true);
                        break;
                    case Keys.V:
                        e.SuppressKeyPress = true;
                        PasteIntoCurrent();
                        break;
                    case Keys.H:
                        e.SuppressKeyPress = true;
                        _showHidden = !_showHidden;
                        _selectAfterLoad = null;
                        RefreshCurrent();
                        break;
                }
            }
        }

        private void SelectAllItems()
        {
            if (_entries.Count == 0) return;
            _list.BeginUpdate();
            try
            {
                _list.SelectedIndices.Clear();
                for (int i = 0; i < _entries.Count; i++)
                    _list.SelectedIndices.Add(i);
            }
            finally { _list.EndUpdate(); }
            UpdateSelectionStatus();
        }

        // Type-ahead: cumulative prefix search with a short idle reset.
        private void OnListKeyPress(object sender, KeyPressEventArgs e)
        {
            if (_currentDir == null || _entries.Count == 0) return;

            char ch = e.KeyChar;
            if (char.IsControl(ch)) return;
            if (e.KeyChar == ' ' && _typeAhead.Length == 0) return;   // don't swallow Space as a prefix
            if ((Control.ModifierKeys & (Keys.Control | Keys.Alt)) != 0) return;

            DateTime now = DateTime.UtcNow;
            if (_typeAhead.Length > 0 && (now - _typeAheadAt).TotalMilliseconds > TypeAheadResetMs)
                _typeAhead = "";
            _typeAhead += ch;
            _typeAheadAt = now;
            e.Handled = true;

            int count = _entries.Count;
            int start = 0;
            if (_list.SelectedIndices.Count > 0)
                start = (_list.SelectedIndices[0] + 1) % count;

            for (int n = 0; n < count; n++)
            {
                int i = (start + n) % count;
                string name = _entries[i].Name;
                if (name.Length >= _typeAhead.Length &&
                    string.Compare(name, 0, _typeAhead, 0, _typeAhead.Length, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    _list.SelectedIndices.Clear();
                    _list.SelectedIndices.Add(i);
                    _list.EnsureVisible(i);
                    return;
                }
            }
        }

        // Right-clicking an item that is not part of the current selection makes it
        // the selection first, so the context menu actions target what was clicked.
        private void OnListMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right) return;
            if (Control.ModifierKeys != Keys.None) return;

            try
            {
                ListViewHitTestInfo hit = _list.HitTest(e.X, e.Y);
                if (hit.Item == null) return;

                int idx = hit.Item.Index;
                if (idx < 0 || idx >= _entries.Count) return;

                bool alreadySelected = false;
                foreach (int s in _list.SelectedIndices)
                    if (s == idx) { alreadySelected = true; break; }

                if (!alreadySelected)
                {
                    _list.SelectedIndices.Clear();
                    _list.SelectedIndices.Add(idx);
                }
            }
            catch { }
        }

        // ---- Selection helpers ------------------------------------------------------

        private List<int> SelectedEntryIndices()
        {
            List<int> result = new List<int>();
            foreach (int i in _list.SelectedIndices)
                if (i >= 0 && i < _entries.Count) result.Add(i);
            result.Sort();
            return result;
        }

        private string[] SelectedFullPaths(out List<int> indices)
        {
            indices = SelectedEntryIndices();
            if (indices.Count == 0 || _currentDir == null) return new string[0];

            string[] paths = new string[indices.Count];
            for (int k = 0; k < indices.Count; k++)
                paths[k] = Path.Combine(_currentDir, _entries[indices[k]].Name);
            return paths;
        }

        // ---- Copy / cut / paste -----------------------------------------------------

        private void CopySelection(bool cut)
        {
            if (_currentDir == null) return;

            List<int> indices;
            string[] paths = SelectedFullPaths(out indices);
            if (paths.Length == 0) return;

            _clipboard.Clear();
            _clipboard.AddRange(paths);
            _clipboardCut = cut;

            try
            {
                StringCollection sc = new StringCollection();
                sc.AddRange(paths);
                Clipboard.SetFileDropList(sc);
            }
            catch { /* clipboard busy - internal list still works */ }

            SetStatusMessage(string.Format("{0} {1} item{2}",
                cut ? "Cut" : "Copied", paths.Length, paths.Length == 1 ? "" : "s"));
        }

        private void PasteIntoCurrent()
        {
            if (_currentDir == null || _clipboard.Count == 0) return;

            bool cut = _clipboardCut;
            List<string> sources = new List<string>(_clipboard.Count);
            foreach (string p in _clipboard)
            {
                if (cut && string.Equals(Path.GetDirectoryName(p.TrimEnd('\\')), _currentDir.TrimEnd('\\'),
                        StringComparison.OrdinalIgnoreCase))
                    continue;   // moving an item onto the folder it already lives in is a no-op
                if (cut && IsSameOrUnder(_currentDir, p))
                    continue;   // never move a folder into itself or a descendant
                sources.Add(p);
            }

            if (sources.Count == 0)
            {
                SetStatusMessage("Nothing to paste here.");
                return;
            }

            Cursor prev = Cursor;
            Cursor = Cursors.WaitCursor;
            bool ok;
            try
            {
                string[] arr = sources.ToArray();
                ok = cut ? ShellOps.Move(Handle, arr, _currentDir)
                         : ShellOps.Copy(Handle, arr, _currentDir);
            }
            finally
            {
                Cursor = prev;
            }

            if (cut && ok)
            {
                _clipboard.Clear();
                _clipboardCut = false;
                try { Clipboard.Clear(); } catch { }
            }

            _selectAfterLoad = null;
            RefreshCurrent();
            if (ok) SetStatusMessage(cut ? "Moved." : "Pasted.");
        }

        private static bool IsSameOrUnder(string candidate, string ancestor)
        {
            string c = candidate.TrimEnd('\\');
            string a = ancestor.TrimEnd('\\');
            if (a.Length == 0) return false;
            if (string.Equals(c, a, StringComparison.OrdinalIgnoreCase)) return true;
            return c.Length > a.Length
                && c.StartsWith(a, StringComparison.OrdinalIgnoreCase)
                && c[a.Length] == '\\';
        }

        // ---- Delete -----------------------------------------------------------------

        private void DeleteSelection()
        {
            if (_currentDir == null) return;

            List<int> indices;
            string[] paths = SelectedFullPaths(out indices);
            if (paths.Length == 0) return;

            // Work out which row should be selected after the delete so keyboard users
            // keep their place in the list.
            string neighbour = null;
            int last = indices[indices.Count - 1];
            for (int i = last + 1; i < _entries.Count; i++)
            {
                if (!indices.Contains(i)) { neighbour = _entries[i].Name; break; }
            }
            if (neighbour == null)
            {
                int first = indices[0];
                for (int i = first - 1; i >= 0; i--)
                {
                    if (!indices.Contains(i)) { neighbour = _entries[i].Name; break; }
                }
            }

            string question;
            if (indices.Count == 1)
                question = "Move '" + _entries[indices[0]].Name + "' to the Recycle Bin?";
            else
                question = string.Format("Move the {0} selected items to the Recycle Bin?", indices.Count);

            DialogResult r = MessageBox.Show(this, question, "Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.Yes) return;

            Cursor prev = Cursor;
            Cursor = Cursors.WaitCursor;
            bool ok;
            try
            {
                ok = ShellOps.Delete(Handle, paths);
            }
            finally
            {
                Cursor = prev;
            }

            _selectAfterLoad = ok ? neighbour : null;
            RefreshCurrent();
        }

        // ---- Rename -----------------------------------------------------------------

        private void RenameSelection()
        {
            if (_currentDir == null) return;

            List<int> indices = SelectedEntryIndices();
            if (indices.Count != 1) return;

            FileEntry entry = _entries[indices[0]];
            string oldName = entry.Name;
            string initial = entry.IsDirectory ? oldName : Path.GetFileNameWithoutExtension(oldName);
            if (string.IsNullOrEmpty(initial)) initial = oldName;

            string newName = PromptDialog.Show(this, "Rename",
                "New name for '" + oldName + "':", initial);
            if (newName == null) return;
            newName = newName.Trim();
            if (string.Equals(newName, oldName, StringComparison.Ordinal)) return;

            string error;
            if (!ShellOps.IsValidFileName(newName, out error))
            {
                MessageBox.Show(this, error, "Rename", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string oldFull = Path.Combine(_currentDir, oldName);
            string newFull = Path.Combine(_currentDir, newName);

            if (!string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase) &&
                (File.Exists(newFull) || Directory.Exists(newFull)))
            {
                MessageBox.Show(this, "An item named '" + newName + "' already exists in this folder.",
                    "Rename", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (entry.IsDirectory)
                    Directory.Move(oldFull, newFull);
                else
                    File.Move(oldFull, newFull);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not rename the item.\n\n" + ex.Message,
                    "Rename", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _selectAfterLoad = newName;
            RefreshCurrent();
        }

        // ---- New folder -------------------------------------------------------------

        private void CreateNewFolder()
        {
            if (_currentDir == null) return;

            string name = "New folder";
            int n = 2;
            while (Directory.Exists(Path.Combine(_currentDir, name)) ||
                   File.Exists(Path.Combine(_currentDir, name)))
            {
                name = "New folder (" + n + ")";
                n++;
            }

            try
            {
                Directory.CreateDirectory(Path.Combine(_currentDir, name));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not create the folder.\n\n" + ex.Message,
                    "New folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _selectAfterLoad = name;
            RefreshCurrent();
        }
    }
}
