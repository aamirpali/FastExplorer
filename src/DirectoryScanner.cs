using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace FastExplorer
{
    /// <summary>
    /// Directory enumeration via FindFirstFileExW with FindExInfoBasic and
    /// FIND_FIRST_EX_LARGE_FETCH. Compared with DirectoryInfo.GetFiles this avoids
    /// opening a handle per entry and pulls 8.3 names out of the payload, which is
    /// usually a 3-10x win on directories with thousands of entries.
    /// </summary>
    public static class DirectoryScanner
    {
        private const int ERROR_FILE_NOT_FOUND = 2;
        private const int ERROR_NO_MORE_FILES = 18;

        public const int BatchSize = 2048;

        /// <summary>
        /// Enumerates <paramref name="directory"/> on the calling thread and streams
        /// results to <paramref name="onBatch"/> in chunks so the UI can start showing
        /// rows before the directory is fully scanned. Call from a worker thread.
        /// </summary>
        public static void Scan(
            string directory,
            bool includeHidden,
            CancellationToken ct,
            Action<List<FileEntry>> onBatch,
            Action<string> onError)
        {
            string dir = directory;

            // Long-path opt-in. \\?\ disables Win32 path normalization, so it must be
            // applied before we append the wildcard.
            if (dir.Length >= 240 && !dir.StartsWith(@"\\?\", StringComparison.Ordinal))
                dir = @"\\?\" + dir;

            string pattern = dir.EndsWith("\\", StringComparison.Ordinal) ? dir + "*" : dir + "\\*";

            Native.WIN32_FIND_DATA data;
            IntPtr h = Native.FindFirstFileEx(
                pattern,
                Native.FindExInfoBasic,
                out data,
                Native.FindExSearchNameMatch,
                IntPtr.Zero,
                Native.FIND_FIRST_EX_LARGE_FETCH);

            if (h == new IntPtr(Native.INVALID_HANDLE_VALUE))
            {
                int err = Marshal.GetLastWin32Error();
                // An empty directory is reported as FILE_NOT_FOUND by FindFirstFileEx.
                if (err != ERROR_FILE_NOT_FOUND)
                    onError(new System.ComponentModel.Win32Exception(err).Message);
                return;
            }

            List<FileEntry> batch = new List<FileEntry>(BatchSize);
            try
            {
                while (true)
                {
                    ct.ThrowIfCancellationRequested();

                    string name = data.cFileName;
                    if (name != "." && name != "..")
                    {
                        bool hidden = (data.dwFileAttributes &
                            (uint)(FileAttributes.Hidden | FileAttributes.System)) != 0;
                        if (includeHidden || !hidden)
                        {
                            batch.Add(FileEntry.FromFindData(ref data));
                            if (batch.Count >= BatchSize)
                            {
                                onBatch(batch);
                                batch = new List<FileEntry>(BatchSize);
                            }
                        }
                    }

                    if (!Native.FindNextFile(h, out data))
                    {
                        int err = Marshal.GetLastWin32Error();
                        if (err != ERROR_NO_MORE_FILES)
                            onError(new System.ComponentModel.Win32Exception(err).Message);
                        break;
                    }
                }
            }
            finally
            {
                Native.FindClose(h);
            }

            if (batch.Count > 0)
                onBatch(batch);
        }
    }
}
