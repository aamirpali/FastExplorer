using System;
using System.Windows.Forms;

namespace FastExplorer
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            // Must run before any window is created. Falls back gracefully so the
            // same binary works on Windows 7 (no per-monitor API) and Windows 11.
            Native.EnableDpiAwareness();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(args));
        }
    }
}
