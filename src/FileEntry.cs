using System;
using System.IO;

namespace FastExplorer
{
    /// <summary>
    /// A single directory entry. Deliberately a class with plain fields and no
    /// property plumbing - 100k of these get created per large folder and every
    /// allocation counts.
    /// </summary>
    public sealed class FileEntry
    {
        public string Name;
        public long Size;
        public DateTime Modified;
        public FileAttributes Attributes;
        public bool IsDirectory;

        public bool IsHidden
        {
            get { return (Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0; }
        }

        internal static FileEntry FromFindData(ref Native.WIN32_FIND_DATA d)
        {
            FileEntry e = new FileEntry();
            e.Name = d.cFileName;
            e.Attributes = (FileAttributes)d.dwFileAttributes;
            e.IsDirectory = (d.dwFileAttributes & Native.FILE_ATTRIBUTE_DIRECTORY) != 0;
            e.Size = ((long)d.nFileSizeHigh << 32) | d.nFileSizeLow;
            e.Modified = DateTime.FromFileTimeUtc(((long)d.ftWriteHigh << 32) | d.ftWriteLow).ToLocalTime();
            return e;
        }

        /// <summary>
        /// Human-readable type label. Derived from the extension only - we never
        /// touch the registry here because that would be a per-file cost.
        /// </summary>
        public string TypeLabel
        {
            get
            {
                if (IsDirectory) return "File folder";
                string ext = Path.GetExtension(Name);
                if (string.IsNullOrEmpty(ext)) return "File";
                return ext.Substring(1).ToUpperInvariant() + " File";
            }
        }

        public string SizeLabel
        {
            get
            {
                if (IsDirectory) return "";
                return FormatSize(Size);
            }
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes.ToString() + " B";
            double v = bytes;
            string[] units = { "KB", "MB", "GB", "TB" };
            int u = -1;
            do { v /= 1024.0; u++; } while (v >= 1024.0 && u < units.Length - 1);
            if (v >= 100) return v.ToString("0") + " " + units[u];
            if (v >= 10) return v.ToString("0.0") + " " + units[u];
            return v.ToString("0.00") + " " + units[u];
        }
    }
}
