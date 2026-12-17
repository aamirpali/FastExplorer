using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FastExplorer
{
    /// <summary>
    /// File operations delegated to the shell so we inherit the native progress
    /// dialog, Recycle Bin semantics, collision prompts and elevation handling
    /// instead of reimplementing them badly.
    /// </summary>
    public static class ShellOps
    {
        public static void Open(string fullPath, bool isDirectory)
        {
            if (isDirectory)
                return; // caller navigates instead

            try
            {
                Process.Start(new ProcessStartInfo(fullPath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Cannot open this file.\n\n" + ex.Message,
                    "FastExplorer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public static bool Delete(IntPtr owner, string[] paths)
        {
            if (paths == null || paths.Length == 0) return false;

            Native.SHFILEOPSTRUCT op = new Native.SHFILEOPSTRUCT();
            op.hwnd = owner;
            op.wFunc = Native.FO_DELETE;
            op.pFrom = Native.BuildPathList(paths);
            op.fFlags = (ushort)(Native.FOF_ALLOWUNDO | Native.FOF_NOCONFIRMATION | Native.FOF_WANTNUKEWARNING);

            int r = Native.SHFileOperation(ref op);
            return r == 0 && !op.fAnyOperationsAborted;
        }

        public static bool Copy(IntPtr owner, string[] paths, string destination)
        {
            return Transfer(owner, paths, destination, Native.FO_COPY);
        }

        public static bool Move(IntPtr owner, string[] paths, string destination)
        {
            return Transfer(owner, paths, destination, Native.FO_MOVE);
        }

        private static bool Transfer(IntPtr owner, string[] paths, string destination, uint func)
        {
            if (paths == null || paths.Length == 0) return false;
            if (string.IsNullOrEmpty(destination)) return false;

            Native.SHFILEOPSTRUCT op = new Native.SHFILEOPSTRUCT();
            op.hwnd = owner;
            op.wFunc = func;
            op.pFrom = Native.BuildPathList(paths);
            op.pTo = destination + "\0\0";
            op.fFlags = (ushort)(Native.FOF_NOCONFIRMMKDIR | Native.FOF_WANTNUKEWARNING);

            int r = Native.SHFileOperation(ref op);
            return r == 0 && !op.fAnyOperationsAborted;
        }

        /// <summary>
        /// Sanitises a user-typed name and rejects the cases Windows will reject anyway,
        /// so we fail before touching the filesystem.
        /// </summary>
        public static bool IsValidFileName(string name, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(name)) { error = "Name cannot be empty."; return false; }
            if (name == "." || name == "..") { error = "That name is reserved."; return false; }

            char[] bad = Path.GetInvalidFileNameChars();
            foreach (char c in name)
            {
                if (Array.IndexOf(bad, c) >= 0)
                {
                    error = "A name cannot contain the character '" + c + "'.";
                    return false;
                }
            }

            string trimmed = name.TrimEnd(' ', '.');
            if (trimmed != name) { error = "Names cannot end with a space or a period."; return false; }

            string upper = name.ToUpperInvariant();
            string[] reserved = { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5",
                                  "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4",
                                  "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };
            string stem = upper;
            int dot = upper.IndexOf('.');
            if (dot > 0) stem = upper.Substring(0, dot);
            if (Array.IndexOf(reserved, stem) >= 0)
            {
                error = "'" + name + "' is a reserved device name.";
                return false;
            }

            return true;
        }

        // ---- Shell verbs -------------------------------------------------------------

        /// <summary>Opens the "Open with" picker for a file or folder.</summary>
        public static void OpenWith(IntPtr owner, string fullPath)
        {
            if (!Execute(owner, fullPath, "openas"))
            {
                MessageBox.Show("Open with is not available for this item.",
                    "FastExplorer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Shows the shell properties dialog (same one Explorer uses).</summary>
        public static void ShowProperties(IntPtr owner, string fullPath)
        {
            Execute(owner, fullPath, "properties");
        }

        private static bool Execute(IntPtr owner, string fullPath, string verb)
        {
            Native.SHELLEXECUTEINFO info = new Native.SHELLEXECUTEINFO();
            info.cbSize = Marshal.SizeOf(typeof(Native.SHELLEXECUTEINFO));
            info.fMask = Native.SEE_MASK_INVOKEIDLIST;
            info.hwnd = owner;
            info.lpVerb = verb;
            info.lpFile = fullPath;
            info.nShow = Native.SW_SHOWNORMAL;

            try
            {
                if (Native.ShellExecuteEx(ref info)) return true;
            }
            catch (Exception) { }

            // Windows 7 fallback for "Open with".
            if (string.Equals(verb, "openas", StringComparison.Ordinal))
            {
                try
                {
                    Process.Start(new ProcessStartInfo("rundll32.exe",
                        "shell32.dll,OpenAs_RunDLL \"" + fullPath + "\"")
                        { UseShellExecute = true });
                    return true;
                }
                catch { }
            }
            return false;
        }
    }
}
