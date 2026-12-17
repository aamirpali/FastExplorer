using System;
using System.Drawing;
using System.Windows.Forms;

namespace FastExplorer
{
    /// <summary>
    /// Small modal single-line prompt used for rename (the list view deliberately
    /// does not use in-place label editing so virtual mode stays simple and fast).
    /// </summary>
    public sealed class PromptDialog : Form
    {
        private readonly TextBox _box;
        private readonly Panel _boxHost;
        private readonly Button _ok;
        private readonly Button _cancel;

        public string Value { get; private set; }

        private PromptDialog(string title, string prompt, string initial)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            AutoScaleMode = AutoScaleMode.None;
            Font = Theme.Ui;
            BackColor = Theme.Surface;
            ForeColor = Theme.TextPrimary;
            ClientSize = new Size(Theme.S(420), Theme.S(132));
            KeyPreview = true;
            DoubleBuffered = true;

            Label lbl = new Label();
            lbl.AutoSize = false;
            lbl.Text = prompt;
            lbl.ForeColor = Theme.TextSecondary;
            lbl.Font = Theme.Ui;
            lbl.Location = new Point(Theme.S(14), Theme.S(14));
            lbl.Size = new Size(ClientSize.Width - Theme.S(28), Theme.S(20));
            lbl.AutoEllipsis = true;
            Controls.Add(lbl);

            _boxHost = new Panel();
            _boxHost.BackColor = Theme.Surface;
            _boxHost.Location = new Point(Theme.S(14), Theme.S(40));
            _boxHost.Size = new Size(ClientSize.Width - Theme.S(28), Theme.S(30));
            _boxHost.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _boxHost.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Theme.DrawRounded(e.Graphics,
                    new Rectangle(0, 0, _boxHost.Width - 1, _boxHost.Height - 1),
                    Theme.Sf(4), Theme.Surface,
                    _box.Focused ? Theme.Accent : Theme.InputBorder, 1f);
            };
            Controls.Add(_boxHost);

            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.BackColor = Theme.Surface;
            _box.ForeColor = Theme.TextPrimary;
            _box.Font = Theme.Ui;
            _box.Text = initial ?? "";
            _box.GotFocus += delegate { _boxHost.Invalidate(); };
            _box.LostFocus += delegate { _boxHost.Invalidate(); };
            _boxHost.Controls.Add(_box);
            _boxHost.Resize += delegate { LayoutBox(); };
            LayoutBox();

            _ok = new Button();
            _ok.Text = "OK";
            _ok.FlatStyle = FlatStyle.Flat;
            _ok.FlatAppearance.BorderColor = Theme.Accent;
            _ok.BackColor = Theme.Accent;
            _ok.ForeColor = Color.White;
            _ok.Font = Theme.Ui;
            _ok.Size = new Size(Theme.S(88), Theme.S(28));
            _ok.Location = new Point(ClientSize.Width - Theme.S(14) - _ok.Width,
                ClientSize.Height - Theme.S(14) - _ok.Height);
            _ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _ok.Click += OnOk;
            Controls.Add(_ok);

            _cancel = new Button();
            _cancel.Text = "Cancel";
            _cancel.FlatStyle = FlatStyle.Flat;
            _cancel.FlatAppearance.BorderColor = Theme.BorderStrong;
            _cancel.BackColor = Theme.Surface;
            _cancel.ForeColor = Theme.TextPrimary;
            _cancel.Font = Theme.Ui;
            _cancel.Size = new Size(Theme.S(88), Theme.S(28));
            _cancel.Location = new Point(_ok.Left - Theme.S(8) - _cancel.Width, _ok.Top);
            _cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_cancel);

            AcceptButton = _ok;
            CancelButton = _cancel;

            Shown += delegate
            {
                _box.Focus();
                _box.SelectAll();
            };
        }

        private void LayoutBox()
        {
            int inset = Theme.S(8);
            int h = _box.PreferredHeight;
            _box.Bounds = new Rectangle(inset, Math.Max(0, (_boxHost.Height - h) / 2),
                Math.Max(0, _boxHost.Width - inset * 2), h);
        }

        private void OnOk(object sender, EventArgs e)
        {
            string text = _box.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                System.Media.SystemSounds.Beep.Play();
                _box.Focus();
                return;
            }
            Value = text;
            DialogResult = DialogResult.OK;
        }

        /// <summary>Returns the entered text, or null if the user cancelled.</summary>
        public static string Show(IWin32Window owner, string title, string prompt, string initial)
        {
            using (PromptDialog dlg = new PromptDialog(title, prompt, initial))
            {
                if (dlg.ShowDialog(owner) == DialogResult.OK) return dlg.Value;
                return null;
            }
        }
    }
}
