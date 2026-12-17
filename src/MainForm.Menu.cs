using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm
    {
        // ---- Context menu ------------------------------------------------------------

        private void BuildMenu()
        {
            _menu = new ContextMenuStrip();
            _menu.Font = Theme.Ui;
            _menu.Renderer = new MenuRenderer();

            _miOpen = new ToolStripMenuItem("Open", null, delegate { ActivateSelected(); });
            _miOpenWith = new ToolStripMenuItem("Open with...", null, delegate { OpenWithSelection(); });
            _miCopy = new ToolStripMenuItem("Copy", null, delegate { CopySelection(false); UpdateCommandStates(); });
            _miCopyPath = new ToolStripMenuItem("Copy as path", null, delegate { CopyPathSelection(); });
            _miCut = new ToolStripMenuItem("Cut", null, delegate { CopySelection(true); UpdateCommandStates(); });
            _miPaste = new ToolStripMenuItem("Paste", null, delegate { PasteIntoCurrent(); UpdateCommandStates(); });
            _miDelete = new ToolStripMenuItem("Delete", null, delegate { DeleteSelection(); });
            _miRename = new ToolStripMenuItem("Rename", null, delegate { RenameSelection(); });
            _miNewFolder = new ToolStripMenuItem("New folder", null, delegate { CreateNewFolder(); });
            _miNewText = new ToolStripMenuItem("New text document", null, delegate { CreateNewTextFile(); });
            _miProperties = new ToolStripMenuItem("Properties", null, delegate { ShowPropertiesSelection(); });
            _miRefresh = new ToolStripMenuItem("Refresh", null, delegate { RefreshCurrent(); });

            _menu.Items.Add(_miOpen);
            _menu.Items.Add(_miOpenWith);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_miCopy);
            _menu.Items.Add(_miCut);
            _menu.Items.Add(_miPaste);
            _menu.Items.Add(_miDelete);
            _menu.Items.Add(_miRename);
            _menu.Items.Add(_miCopyPath);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_miNewFolder);
            _menu.Items.Add(_miNewText);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_miProperties);
            _menu.Items.Add(_miRefresh);

            _menu.Opening += delegate
            {
                int count = _list.SelectedIndices.Count;
                bool hasSelection = count > 0;
                _miOpen.Enabled = hasSelection;
                _miOpenWith.Enabled = hasSelection;
                _miCopy.Enabled = hasSelection;
                _miCopyPath.Enabled = hasSelection;
                _miCut.Enabled = hasSelection;
                _miDelete.Enabled = hasSelection;
                _miRename.Enabled = count == 1;
                _miProperties.Enabled = hasSelection;
                _miPaste.Enabled = _clipboard.Count > 0 && _currentDir != null;
                _miNewFolder.Enabled = _currentDir != null;
                _miNewText.Enabled = _currentDir != null;
                UpdateCommandStates();
            };

            _miOpen.Font = new System.Drawing.Font(_miOpen.Font, System.Drawing.FontStyle.Bold);
            _list.ContextMenuStrip = _menu;
        }

        // ---- Menu commands -----------------------------------------------------------

        private void CopyPathSelection()
        {
            List<int> indices;
            string[] paths = SelectedFullPaths(out indices);
            if (paths.Length == 0) return;

            string text = "";
            for (int i = 0; i < paths.Length; i++)
            {
                if (i > 0) text += "\r\n";
                text += "\"" + paths[i] + "\"";
            }

            try
            {
                Clipboard.SetText(text);
                SetStatusMessage(paths.Length == 1 ? "Copied path." : "Copied paths.");
            }
            catch { }
        }

        private void CreateNewTextFile()
        {
            if (_currentDir == null) return;

            string name = "New text document.txt";
            int n = 2;
            while (File.Exists(Path.Combine(_currentDir, name)) ||
                   Directory.Exists(Path.Combine(_currentDir, name)))
            {
                name = "New text document (" + n + ").txt";
                n++;
            }

            try
            {
                File.WriteAllText(Path.Combine(_currentDir, name), "");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not create the file.\n\n" + ex.Message,
                    "New text document", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _selectAfterLoad = name;
            RefreshCurrent();
        }

        private void OpenWithSelection()
        {
            List<int> indices = SelectedEntryIndices();
            if (indices.Count != 1 || _currentDir == null) return;
            string full = Path.Combine(_currentDir, _entries[indices[0]].Name);
            ShellOps.OpenWith(Handle, full);
        }

        private void ShowPropertiesSelection()
        {
            List<int> indices = SelectedEntryIndices();
            if (indices.Count == 0 || _currentDir == null) return;
            string full = Path.Combine(_currentDir, _entries[indices[0]].Name);
            ShellOps.ShowProperties(Handle, full);
        }
    }
}
