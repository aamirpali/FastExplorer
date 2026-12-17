using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm
    {
        // ---- Status bar --------------------------------------------------------------

        private void BuildStatus()
        {
            _status = new StatusStrip();
            _status.Dock = DockStyle.Bottom;
            _status.SizingGrip = false;
            _status.BackColor = Theme.ChromeBg;
            _status.ForeColor = Theme.TextSecondary;
            _status.Renderer = new StatusRenderer();
            _status.Font = Theme.Small;
            _status.Padding = new Padding(Theme.S(8), 0, Theme.S(8), Theme.S(2));

            _statusCount = new ToolStripStatusLabel("");
            _statusCount.Spring = true;
            _statusCount.TextAlign = ContentAlignment.MiddleLeft;
            _statusCount.ForeColor = Theme.TextSecondary;

            _statusSpace = new ToolStripStatusLabel("");
            _statusSpace.ForeColor = Theme.TextSecondary;

            _status.Items.Add(_statusCount);
            _status.Items.Add(_statusSpace);
        }

        /// <summary>
        /// Cheap count-only status used while batches stream in. Avoids touching the
        /// disk (free-space query) on every one of the hundreds of batches a big
        /// folder produces.
        /// </summary>
        private void UpdateCountStatus()
        {
            string text;
            if (_searchBox != null && _searchBox.Text.Trim().Length > 0)
                text = string.Format("{0:N0} of {1:N0} items", _entries.Count, _allEntries.Count);
            else
                text = string.Format("{0:N0} items", _entries.Count);

            if (_showHidden) text += "   (hidden shown)";
            _statusCount.Text = _loading ? text + "  -  scanning..." : text;
        }

        private void UpdateStatus()
        {
            UpdateCountStatus();

            if (_list.SelectedIndices.Count > 0)
            {
                long bytes = 0;
                int files = 0;
                foreach (int i in _list.SelectedIndices)
                {
                    if (i < 0 || i >= _entries.Count) continue;
                    FileEntry f = _entries[i];
                    if (!f.IsDirectory) { bytes += f.Size; files++; }
                }
                _statusCount.Text += string.Format("   |   {0} selected ({1:N0} files, {2})",
                    _list.SelectedIndices.Count, files, FileEntry.FormatSize(bytes));
            }
        }

        private void UpdateSelectionStatus()
        {
            if (_loading) return;
            UpdateStatus();
        }

        private int _spaceGeneration;

        /// <summary>
        /// Free-space text computed off the UI thread: probing a network or
        /// removable root can block for seconds and must not freeze navigation.
        /// </summary>
        private void UpdateSpaceStatus()
        {
            int generation = ++_spaceGeneration;
            string dir = _currentDir;
            if (dir == null) { _statusSpace.Text = ""; return; }

            System.Threading.Tasks.Task.Factory.StartNew(delegate
            {
                string text = "";
                try
                {
                    string root = Path.GetPathRoot(dir);
                    if (!string.IsNullOrEmpty(root))
                    {
                        DriveInfo d = new DriveInfo(root);
                        if (d.IsReady)
                            text = string.Format("{0} free of {1}",
                                FileEntry.FormatSize(d.AvailableFreeSpace),
                                FileEntry.FormatSize(d.TotalSize));
                    }
                }
                catch { }

                Post(delegate
                {
                    if (generation == _spaceGeneration) _statusSpace.Text = text;
                });
            });
        }

        private void SetStatusMessage(string msg)
        {
            _statusCount.Text = msg;
        }

        private void UpdateCommandStates()
        {
            if (_btnBack == null) return;

            bool hasSelection = _list.SelectedIndices.Count > 0;
            _btnBack.Enabled = _back.Count > 0;
            _btnForward.Enabled = _forward.Count > 0;
            _btnUp.Enabled = _currentDir != null &&
                !string.IsNullOrEmpty(Path.GetDirectoryName(_currentDir.TrimEnd('\\')));
            _btnRefresh.Enabled = _currentDir != null;
            _btnNew.Enabled = _currentDir != null;
            _btnCut.Enabled = hasSelection;
            _btnCopy.Enabled = hasSelection;
            _btnDelete.Enabled = hasSelection;
            _btnRename.Enabled = _list.SelectedIndices.Count == 1;
            _btnPaste.Enabled = _clipboard.Count > 0 && _currentDir != null;
        }

        // ---- Chrome renderers --------------------------------------------------------

        private sealed class StatusColorTable : ProfessionalColorTable
        {
            public override Color StatusStripGradientBegin { get { return Theme.ChromeBg; } }
            public override Color StatusStripGradientEnd { get { return Theme.ChromeBg; } }
        }

        private sealed class StatusRenderer : ToolStripProfessionalRenderer
        {
            public StatusRenderer() : base(new StatusColorTable()) { RoundedEdges = false; }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(Theme.ChromeBg))
                    e.Graphics.FillRectangle(b, e.AffectedBounds);
                using (Pen p = new Pen(Theme.Border))
                    e.Graphics.DrawLine(p, 0, 0, e.ToolStrip.Width, 0);
            }
        }

        private sealed class MenuColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Theme.Surface; } }
            public override Color ImageMarginGradientBegin { get { return Theme.Surface; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.Surface; } }
            public override Color ImageMarginGradientEnd { get { return Theme.Surface; } }
            public override Color MenuBorder { get { return Theme.Border; } }
            public override Color MenuItemBorder { get { return Color.Transparent; } }
            public override Color MenuItemSelected { get { return Theme.Hover; } }
            public override Color MenuItemSelectedGradientBegin { get { return Theme.Hover; } }
            public override Color MenuItemSelectedGradientEnd { get { return Theme.Hover; } }
            public override Color SeparatorDark { get { return Theme.Border; } }
            public override Color SeparatorLight { get { return Theme.Surface; } }
        }

        private sealed class MenuRenderer : ToolStripProfessionalRenderer
        {
            public MenuRenderer() : base(new MenuColorTable()) { RoundedEdges = false; }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? Theme.TextPrimary : Theme.TextMuted;
                base.OnRenderItemText(e);
            }
        }
    }
}
