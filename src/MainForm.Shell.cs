using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm
    {
        // ---- Command bar -------------------------------------------------------------

        private void BuildCommandBar()
        {
            _commandBar = new Panel();
            _commandBar.Dock = DockStyle.Top;
            _commandBar.Height = Theme.S(46);
            _commandBar.BackColor = Theme.WindowBg;
            _commandBar.Resize += delegate { LayoutCommandBar(); };

            _btnBack = MakeIconButton(IconKind.Back, "Back  (Alt+Left)", delegate { GoBack(); });
            _btnForward = MakeIconButton(IconKind.Forward, "Forward  (Alt+Right)", delegate { GoForward(); });
            _btnUp = MakeIconButton(IconKind.Up, "Up one level  (Backspace)", delegate { GoUp(); });
            _btnRefresh = MakeIconButton(IconKind.Refresh, "Refresh  (F5)", delegate { RefreshCurrent(); });

            _btnNew = MakeIconButton(IconKind.FolderPlus, "New folder  (Ctrl+Shift+N)", delegate { CreateNewFolder(); });
            _btnCut = MakeIconButton(IconKind.Cut, "Cut  (Ctrl+X)", delegate { CopySelection(true); UpdateCommandStates(); });
            _btnCopy = MakeIconButton(IconKind.Copy, "Copy  (Ctrl+C)", delegate { CopySelection(false); UpdateCommandStates(); });
            _btnPaste = MakeIconButton(IconKind.Paste, "Paste  (Ctrl+V)", delegate { PasteIntoCurrent(); UpdateCommandStates(); });
            _btnRename = MakeIconButton(IconKind.Rename, "Rename  (F2)", delegate { RenameSelection(); });
            _btnDelete = MakeIconButton(IconKind.Delete, "Delete  (Del)", delegate { DeleteSelection(); });
            _btnView = MakeIconButton(IconKind.View, "View", delegate { ShowViewMenu(); });
            _btnMore = MakeIconButton(IconKind.More, "More", delegate { ShowOverflowMenu(); });

            _commandBar.Controls.Add(_btnBack);
            _commandBar.Controls.Add(_btnForward);
            _commandBar.Controls.Add(_btnUp);
            _commandBar.Controls.Add(_btnRefresh);
            _commandBar.Controls.Add(_btnNew);
            _commandBar.Controls.Add(_btnCut);
            _commandBar.Controls.Add(_btnCopy);
            _commandBar.Controls.Add(_btnPaste);
            _commandBar.Controls.Add(_btnRename);
            _commandBar.Controls.Add(_btnDelete);
            _commandBar.Controls.Add(_btnView);
            _commandBar.Controls.Add(_btnMore);

            // --- Search box ----------------------------------------------------------
            _searchHost = new Panel();
            _searchHost.BackColor = Theme.WindowBg;
            _searchHost.Paint += OnSearchHostPaint;
            _searchHost.Resize += delegate { LayoutSearchHost(); };

            _searchBox = new TextBox();
            _searchBox.BorderStyle = BorderStyle.None;
            _searchBox.BackColor = Theme.Surface;
            _searchBox.ForeColor = Theme.TextPrimary;
            _searchBox.Font = Theme.Ui;
            _searchBox.TextChanged += delegate { OnSearchChanged(); };
            _searchBox.GotFocus += delegate { _searchHint.Visible = false; _searchHost.Invalidate(); };
            _searchBox.LostFocus += delegate { _searchHint.Visible = _searchBox.Text.Length == 0; _searchHost.Invalidate(); };
            _searchBox.KeyDown += OnSearchKeyDown;
            _searchHost.Controls.Add(_searchBox);

            _searchHint = new Label();
            _searchHint.Text = "Search";
            _searchHint.ForeColor = Theme.TextMuted;
            _searchHint.BackColor = Theme.Surface;
            _searchHint.Font = Theme.Ui;
            _searchHint.AutoSize = false;
            _searchHint.Cursor = Cursors.IBeam;
            _searchHint.Click += delegate { _searchBox.Focus(); };
            _searchHost.Controls.Add(_searchHint);
            _searchHint.BringToFront();

            _commandBar.Controls.Add(_searchHost);
        }

        private IconButton MakeIconButton(IconKind kind, string tip, EventHandler click)
        {
            IconButton b = new IconButton();
            b.Kind = kind;
            b.Click += click;
            _tips.SetToolTip(b, tip);
            return b;
        }

        private void LayoutCommandBar()
        {
            if (_btnBack == null || _searchHost == null) return;

            int pad = Theme.S(8);
            int size = Theme.S(32);
            int y = (_commandBar.Height - size) / 2;

            int searchW = Math.Min(Theme.S(260), Math.Max(Theme.S(140), _commandBar.Width / 4));
            _searchHost.Bounds = new Rectangle(_commandBar.Width - pad - searchW, y, searchW, size);

            int x = pad;
            x = PlaceButton(_btnBack, x, y, size);
            x = PlaceButton(_btnForward, x, y, size);
            x = PlaceButton(_btnUp, x, y, size);
            x = PlaceButton(_btnRefresh, x, y, size);
            x += Theme.S(10);
            x = PlaceButton(_btnNew, x, y, size);
            x = PlaceButton(_btnCut, x, y, size);
            x = PlaceButton(_btnCopy, x, y, size);
            x = PlaceButton(_btnPaste, x, y, size);
            x = PlaceButton(_btnRename, x, y, size);
            x = PlaceButton(_btnDelete, x, y, size);
            x = PlaceButton(_btnView, x, y, size);
            x = PlaceButton(_btnMore, x, y, size);
        }

        private static int PlaceButton(Control c, int x, int y, int size)
        {
            c.Bounds = new Rectangle(x, y, size, size);
            return x + size + Theme.S(2);
        }

        // ---- Address bar -------------------------------------------------------------

        private void BuildAddressBar()
        {
            _addressBar = new Panel();
            _addressBar.Dock = DockStyle.Top;
            _addressBar.Height = Theme.S(38);
            _addressBar.BackColor = Theme.WindowBg;
            _addressBar.Resize += delegate { LayoutAddressBar(); };

            _driveBox = new ComboBox();
            _driveBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _driveBox.FlatStyle = FlatStyle.Flat;
            _driveBox.Font = Theme.Ui;
            _driveBox.BackColor = Theme.Surface;
            _driveBox.ForeColor = Theme.TextPrimary;
            _driveBox.SelectedIndexChanged += OnDriveChanged;
            _addressBar.Controls.Add(_driveBox);

            _pathHost = new Panel();
            _pathHost.BackColor = Theme.WindowBg;
            _pathHost.Paint += OnPathHostPaint;
            _pathHost.Resize += delegate { LayoutPathHost(); };
            _addressBar.Controls.Add(_pathHost);

            _pathBox = new TextBox();
            _pathBox.BorderStyle = BorderStyle.None;
            _pathBox.BackColor = Theme.Surface;
            _pathBox.ForeColor = Theme.TextPrimary;
            _pathBox.Font = Theme.Ui;
            _pathBox.KeyDown += OnPathKeyDown;
            _pathBox.GotFocus += delegate { _pathHost.Invalidate(); };
            _pathBox.LostFocus += delegate { _pathHost.Invalidate(); };
            _pathHost.Controls.Add(_pathBox);
        }

        private void LayoutAddressBar()
        {
            if (_driveBox == null || _pathHost == null) return;

            int pad = Theme.S(8);
            int h = Theme.S(28);
            int y = (_addressBar.Height - h) / 2;

            int ch = _driveBox.GetPreferredSize(new Size(Theme.S(160), 0)).Height;
            _driveBox.Bounds = new Rectangle(pad, y + (h - ch) / 2, Theme.S(160), ch);

            int x = pad + Theme.S(160) + Theme.S(8);
            _pathHost.Bounds = new Rectangle(x, y, Math.Max(Theme.S(80), _addressBar.Width - x - pad), h);
        }

        private void LayoutPathHost()
        {
            if (_pathBox == null) return;
            int inset = Theme.S(8);
            int ph = _pathBox.PreferredHeight;
            _pathBox.Bounds = new Rectangle(inset, Math.Max(0, (_pathHost.Height - ph) / 2),
                Math.Max(0, _pathHost.Width - inset * 2), ph);
        }

        private void LayoutSearchHost()
        {
            if (_searchBox == null) return;
            int left = Theme.S(28);
            int right = Theme.S(8);
            int ph = _searchBox.PreferredHeight;
            int y = Math.Max(0, (_searchHost.Height - ph) / 2);
            _searchBox.Bounds = new Rectangle(left, y,
                Math.Max(0, _searchHost.Width - left - right), ph);
            _searchHint.Bounds = new Rectangle(left + Theme.S(1), y - Theme.S(1),
                Math.Max(0, _searchHost.Width - left - right - Theme.S(1)), ph + Theme.S(2));
        }

        private void OnPathHostPaint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, _pathHost.Width - 1, _pathHost.Height - 1);
            Color border = _pathBox != null && _pathBox.Focused ? Theme.Accent : Theme.InputBorder;
            Theme.DrawRounded(e.Graphics, r, Theme.Sf(4), Theme.Surface, border, 1f);
        }

        private void OnSearchHostPaint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, _searchHost.Width - 1, _searchHost.Height - 1);
            Color border = _searchBox != null && _searchBox.Focused ? Theme.Accent : Theme.InputBorder;
            Theme.DrawRounded(e.Graphics, r, Theme.Sf(4), Theme.Surface, border, 1f);

            float ic = Theme.Sf(14);
            Theme.DrawIcon(e.Graphics, IconKind.Search,
                new RectangleF(Theme.S(8), (_searchHost.Height - ic) / 2f, ic, ic),
                Theme.TextMuted, 1.4f);
        }

        // ---- Overflow menu -----------------------------------------------------------

        private void BuildOverflowMenu()
        {
            _overflowMenu = new ContextMenuStrip();
            _overflowMenu.Font = Theme.Ui;
            _overflowMenu.Renderer = new MenuRenderer();

            _miShowHidden = new ToolStripMenuItem("Show hidden items", null, delegate { ToggleHidden(); });
            _miHelp = new ToolStripMenuItem("Help", null, delegate { ShowHelp(); });
            _miAbout = new ToolStripMenuItem("About FastExplorer", null, delegate { ShowAbout(); });

            _overflowMenu.Items.Add(_miShowHidden);
            _overflowMenu.Items.Add(new ToolStripSeparator());
            _overflowMenu.Items.Add(_miHelp);
            _overflowMenu.Items.Add(_miAbout);

            _overflowMenu.Opening += delegate { _miShowHidden.Checked = _showHidden; };
        }

        private void ShowOverflowMenu()
        {
            _overflowMenu.Show(_btnMore, new Point(0, _btnMore.Height + Theme.S(2)));
        }

        private void ToggleHidden()
        {
            _showHidden = !_showHidden;
            _selectAfterLoad = null;
            RefreshCurrent();
        }
    }
}
