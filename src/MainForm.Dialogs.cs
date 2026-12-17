using System.Windows.Forms;

namespace FastExplorer
{
    public partial class MainForm
    {
        private void OnShellKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F1)
            {
                e.SuppressKeyPress = true;
                ShowHelp();
            }
        }

        private void ShowHelp()
        {
            using (HelpDialog d = new HelpDialog())
                d.ShowDialog(this);
        }

        private void ShowAbout()
        {
            using (AboutDialog d = new AboutDialog())
                d.ShowDialog(this);
        }
    }
}
