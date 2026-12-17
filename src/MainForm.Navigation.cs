using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm
    {
        // ---- Navigation -------------------------------------------------------------

        private void Navigate(string path, bool recordHistory)
        {
            if (string.IsNullOrWhiteSpace(path)) return;

            string full;
            try
            {
                path = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
                full = Path.GetFullPath(path);
            }
            catch { SetStatusMessage("Not a valid path: " + path); return; }

            if (!Directory.Exists(full))
            {
                SetStatusMessage("Folder not found: " + full);
                return;
            }

            if (recordHistory && _currentDir != null &&
                !string.Equals(_currentDir, full, StringComparison.OrdinalIgnoreCase))
            {
                _back.Push(_currentDir);
                _forward.Clear();
            }

            _currentDir = full;
            ClearSearch();
            SyncLocationUi();
            StartScan();
            _list.Focus();
        }

        private void RefreshCurrent()
        {
            if (_currentDir == null) return;
            SyncLocationUi();
            StartScan();
        }

        private void GoUp()
        {
            if (_currentDir == null) return;
            string parent = Path.GetDirectoryName(_currentDir.TrimEnd('\\'));
            if (string.IsNullOrEmpty(parent)) return;

            _selectAfterLoad = Path.GetFileName(_currentDir.TrimEnd('\\'));
            Navigate(parent, true);
        }

        private void GoBack()
        {
            if (_back.Count == 0) return;
            string target = _back.Pop();
            _forward.Push(_currentDir);
            _currentDir = target;
            ClearSearch();
            SyncLocationUi();
            StartScan();
        }

        private void GoForward()
        {
            if (_forward.Count == 0) return;
            string target = _forward.Pop();
            _back.Push(_currentDir);
            _currentDir = target;
            ClearSearch();
            SyncLocationUi();
            StartScan();
        }

        private void SyncLocationUi()
        {
            _updatingUi = true;
            try
            {
                if (_pathBox != null) _pathBox.Text = _currentDir ?? "";
                if (_driveBox != null && _currentDir != null)
                {
                    string root = Path.GetPathRoot(_currentDir);
                    if (!string.IsNullOrEmpty(root))
                    {
                        for (int i = 0; i < _driveBox.Items.Count; i++)
                        {
                            DriveItem di = _driveBox.Items[i] as DriveItem;
                            if (di != null && string.Equals(di.Root, root, StringComparison.OrdinalIgnoreCase))
                            {
                                _driveBox.SelectedIndex = i;
                                break;
                            }
                        }
                    }
                }
                SyncSidebarSelection();
            }
            finally { _updatingUi = false; }

            Text = "FastExplorer - " + (_currentDir ?? "");
            UpdateCommandStates();
            UpdateSpaceStatus();
        }

        // ---- Drives ------------------------------------------------------------------

        private List<DriveInfo> _driveCache;

        /// <summary>
        /// Probes every drive on a worker thread: IsReady can block for seconds on
        /// disconnected network drives or empty card readers, and that must never
        /// delay the first folder from showing.
        /// </summary>
        private void LoadDrivesAsync()
        {
            System.Threading.Tasks.Task.Factory.StartNew(delegate
            {
                _driveCache = ReadyDrives();
                Post(delegate
                {
                    PopulateDrives();
                    PopulateSidebar();
                    SyncLocationUi();
                });
            });
        }

        /// <summary>
        /// Enumerating drives probes every device (IsReady can block on
        /// disconnected network drives), so the result is cached for the session
        /// and shared by the drive selector and the sidebar.
        /// </summary>
        private List<DriveInfo> GetDrives()
        {
            if (_driveCache == null) _driveCache = ReadyDrives();
            return _driveCache;
        }

        private static List<DriveInfo> ReadyDrives()
        {
            List<DriveInfo> result = new List<DriveInfo>();
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try
                {
                    if (!d.IsReady && d.DriveType != DriveType.Removable && d.DriveType != DriveType.CDRom)
                        continue;
                    result.Add(d);
                }
                catch { }
            }
            return result;
        }

        private void PopulateDrives()
        {
            _updatingUi = true;
            try
            {
                _driveBox.Items.Clear();
                foreach (DriveInfo d in GetDrives())
                {
                    try
                    {
                        string label = "";
                        try { if (d.IsReady) label = d.VolumeLabel; } catch { }
                        string text = d.Name + (string.IsNullOrEmpty(label) ? "" : "  " + label)
                            + "  (" + d.DriveType + ")";
                        _driveBox.Items.Add(new DriveItem(d.Name, text));
                    }
                    catch { }
                }
            }
            finally { _updatingUi = false; }
        }

        private sealed class DriveItem
        {
            public readonly string Root;
            public readonly string Text;

            public DriveItem(string root, string text) { Root = root; Text = text; }
            public override string ToString() { return Text; }
        }

        private void OnDriveChanged(object sender, EventArgs e)
        {
            if (_updatingUi) return;
            DriveItem di = _driveBox.SelectedItem as DriveItem;
            if (di != null && Directory.Exists(di.Root)) Navigate(di.Root, true);
        }

        private void OnPathKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Navigate(_pathBox.Text, true);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                _pathBox.Text = _currentDir ?? "";
                _list.Focus();
            }
        }
    }
}
