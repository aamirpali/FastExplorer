using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm : Form
    {
        // ---- Controls ---------------------------------------------------------------
        private ListView _list;
        private Panel _content, _commandBar, _addressBar;
        private IconButton _btnBack, _btnForward, _btnUp, _btnRefresh;
        private IconButton _btnNew, _btnCut, _btnCopy, _btnPaste, _btnRename, _btnDelete, _btnMore;
        private ComboBox _driveBox;
        private Panel _pathHost, _searchHost;
        private TextBox _pathBox, _searchBox;
        private Label _searchHint, _emptyLabel;
        private ListBox _sidebar;
        private StatusStrip _status;
        private ToolStripStatusLabel _statusCount, _statusSpace;
        private ContextMenuStrip _menu, _overflowMenu;
        private ToolStripMenuItem _miOpen, _miCopy, _miCut, _miPaste, _miDelete, _miRename, _miNewFolder, _miRefresh;
        private ToolStripMenuItem _miOpenWith, _miProperties, _miCopyPath, _miNewText;
        private ToolStripMenuItem _miShowHidden, _miHelp, _miAbout;
        private ToolTip _tips;
        private ImageList _rowSpacer, _rowSpacerCompact;

        // ---- State ------------------------------------------------------------------
        private List<FileEntry> _allEntries = new List<FileEntry>();
        private List<FileEntry> _entries = new List<FileEntry>();
        private ListViewItem[] _itemCache = new ListViewItem[0];
        private string _currentDir;
        private CancellationTokenSource _cts;
        private IconCache _icons;

        private int _sortColumn = 0;
        private bool _sortAsc = true;
        private bool _showHidden = false;
        private bool _loading = false;
        private bool _updatingUi = false;
        private bool _suppressFilter = false;
        private string _selectAfterLoad = null;

        private readonly Stack<string> _back = new Stack<string>();
        private readonly Stack<string> _forward = new Stack<string>();

        private string _typeAhead = "";
        private DateTime _typeAheadAt = DateTime.MinValue;

        private readonly List<string> _clipboard = new List<string>();
        private bool _clipboardCut = false;

        private readonly HashSet<int> _selectedSet = new HashSet<int>();
        private bool _selectedDirty = true;
        private int _hoverIndex = -1;

        private static readonly string[] ColumnNames = { "Name", "Size", "Type", "Date modified" };

        // ---- Construction -----------------------------------------------------------

        public MainForm()
        {
            Text = "FastExplorer";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1100, 700);
            MinimumSize = new Size(760, 460);
            Font = new Font("Segoe UI", 9f);
            KeyPreview = false;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.WindowBg;
            DoubleBuffered = true;

            // Theme sizing must be known before any control is measured.
            int dpi = 96;
            try { using (Graphics g = CreateGraphics()) { dpi = (int)g.DpiX; } } catch { }
            Theme.Scale = dpi / 96f;

            BuildControls();
            BuildMenu();

            Load += OnFormLoad;
            FormClosing += OnFormClosing;
        }

        private readonly string _startPath;

        /// <summary>Entry point used by Program so the shell can pass a start folder.</summary>
        public MainForm(string[] args) : this()
        {
            if (args != null && args.Length > 0 && !string.IsNullOrEmpty(args[0]))
                _startPath = args[0];
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            int dpi = 96;
            try { using (Graphics g = CreateGraphics()) { dpi = (int)g.DpiX; } } catch { }
            float s = dpi / 96f;

            _icons = new IconCache(dpi);

            _list.Columns[0].Width = (int)(380 * s);
            _list.Columns[1].Width = (int)(100 * s);
            _list.Columns[2].Width = (int)(130 * s);
            _list.Columns[3].Width = (int)(170 * s);

            string start = _startPath;
            if (string.IsNullOrEmpty(start) || !Directory.Exists(start))
                start = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(start) || !Directory.Exists(start)) start = "C:\\";
            Navigate(start, false);
            _list.Focus();
            LayoutColumns();
            LoadDrivesAsync();
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            try { if (_cts != null) _cts.Cancel(); } catch { }
            try { if (_icons != null) _icons.Dispose(); } catch { }
            try { if (_rowSpacer != null) _rowSpacer.Dispose(); } catch { }
        }

        private void BuildControls()
        {
            _tips = new ToolTip();
            _tips.AutoPopDelay = 8000;
            _tips.InitialDelay = 350;

            // --- File list -----------------------------------------------------------
            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            _list.View = View.Details;
            _list.VirtualMode = true;
            _list.FullRowSelect = true;
            _list.HideSelection = false;
            _list.MultiSelect = true;
            _list.BorderStyle = BorderStyle.None;
            _list.LabelEdit = false;
            _list.ShowItemToolTips = false;
            _list.OwnerDraw = true;
            _list.GridLines = false;
            _list.BackColor = Theme.Surface;
            _list.ForeColor = Theme.TextPrimary;
            _list.Font = Theme.Ui;

            _list.Columns.Add(ColumnNames[0], 380);
            _list.Columns.Add(ColumnNames[1], 100, HorizontalAlignment.Right);
            _list.Columns.Add(ColumnNames[2], 130);
            _list.Columns.Add(ColumnNames[3], 170);

            // The native row height follows the small image list; a 1px spacer
            // gives tall, modern rows while icons are drawn by owner-draw.
            _rowSpacer = MakeRowSpacer(Theme.S(26));
            _rowSpacerCompact = MakeRowSpacer(Theme.S(22));
            _list.SmallImageList = _rowSpacer;

            _list.RetrieveVirtualItem += OnRetrieveVirtualItem;
            _list.ColumnClick += OnColumnClick;
            _list.ItemActivate += OnItemActivate;
            _list.KeyDown += OnListKeyDown;
            _list.KeyPress += OnListKeyPress;
            _list.KeyUp += delegate { UpdateCommandStates(); };
            _list.SelectedIndexChanged += delegate
            {
                MarkSelectionDirty();
                UpdateSelectionStatus();
                UpdateCommandStates();
                UpdatePreview();
            };
            _list.MouseDown += OnListMouseDown;
            _list.MouseMove += OnListMouseMove;
            _list.MouseLeave += delegate { SetHoverRow(-1); };
            _list.MouseWheel += delegate { SetHoverRow(-1); };
            _list.DrawItem += OnDrawItem;
            _list.DrawSubItem += OnDrawSubItem;
            _list.DrawColumnHeader += OnDrawColumnHeader;
            _list.Resize += delegate { LayoutColumns(); };
            _list.KeyDown += OnShellKeyDown;
            SetDoubleBuffered(_list);

            // --- Empty state overlay ------------------------------------------------
            _emptyLabel = new Label();
            _emptyLabel.AutoSize = false;
            _emptyLabel.TextAlign = ContentAlignment.MiddleCenter;
            _emptyLabel.BackColor = Theme.Surface;
            _emptyLabel.ForeColor = Theme.TextSecondary;
            _emptyLabel.Font = Theme.Subtitle;
            _emptyLabel.Visible = false;
            _emptyLabel.Click += delegate { _list.Focus(); };

            // --- Content area -------------------------------------------------------
            _content = new Panel();
            _content.Dock = DockStyle.Fill;
            _content.BackColor = Theme.Surface;

            BuildCommandBar();
            BuildAddressBar();
            BuildSidebar();
            BuildStatus();
            BuildMenu();
            BuildOverflowMenu();

            BuildPreview();
            _content.Controls.Add(_listRow);
            _content.Controls.Add(_addressBar);
            _content.Controls.Add(_emptyLabel);
            _content.Resize += delegate { LayoutEmptyLabel(); };

            // Docking order: the Fill control is added first.
            Controls.Add(_content);
            Controls.Add(_sidebar);
            Controls.Add(_status);
            Controls.Add(_commandBar);
        }

        private static void SetDoubleBuffered(Control c)
        {
            try
            {
                PropertyInfo p = typeof(Control).GetProperty("DoubleBuffered",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (p != null) p.SetValue(c, true, null);
            }
            catch { }
        }
    }
}
