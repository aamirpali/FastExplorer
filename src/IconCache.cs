using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FastExplorer
{
    /// <summary>
    /// Shell icon cache keyed by file extension rather than by file. A folder with
    /// 50,000 files typically has 20-40 distinct extensions, so after the first screen
    /// full of rows every icon lookup is a dictionary hit with no shell call at all.
    /// </summary>
    public sealed class IconCache : IDisposable
    {
        private readonly ImageList _images;
        private readonly Dictionary<string, int> _map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly int _size;

        public ImageList Images { get { return _images; } }

        public IconCache(int dpi)
        {
            _size = Math.Max(16, (int)Math.Round(16.0 * dpi / 96.0));
            _images = new ImageList();
            _images.ColorDepth = ColorDepth.Depth32Bit;
            _images.ImageSize = new Size(_size, _size);
            _images.TransparentColor = Color.Transparent;
        }

        public int GetIconIndex(FileEntry e, string directory)
        {
            string key;
            if (e.IsDirectory)
                key = "<dir>";
            else
            {
                string ext = Path.GetExtension(e.Name);
                // Executables and shortcuts carry per-file icons worth the extra shell call.
                if (string.Equals(ext, ".exe", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".lnk", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".ico", StringComparison.OrdinalIgnoreCase))
                    key = Path.Combine(directory, e.Name);
                else
                    key = string.IsNullOrEmpty(ext) ? "<file>" : ext;
            }

            int idx;
            if (_map.TryGetValue(key, out idx)) return idx;

            idx = LoadIcon(e, directory);
            _map[key] = idx;
            return idx;
        }

        private int LoadIcon(FileEntry e, string directory)
        {
            Native.SHFILEINFO info = new Native.SHFILEINFO();
            uint flags = Native.SHGFI_ICON | Native.SHGFI_SMALLICON;

            uint attrs;
            string probe;
            if (e.IsDirectory)
            {
                // USEFILEATTRIBUTES keeps the shell from hitting the disk for the path;
                // it resolves purely from the attribute bits + extension.
                flags |= Native.SHGFI_USEFILEATTRIBUTES;
                attrs = Native.FILE_ATTRIBUTE_DIRECTORY;
                probe = "folder";
            }
            else
            {
                bool perFile = string.Equals(Path.GetExtension(e.Name), ".exe", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(Path.GetExtension(e.Name), ".lnk", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(Path.GetExtension(e.Name), ".ico", StringComparison.OrdinalIgnoreCase);
                if (!perFile) flags |= Native.SHGFI_USEFILEATTRIBUTES;
                attrs = Native.FILE_ATTRIBUTE_NORMAL;
                probe = perFile ? Path.Combine(directory, e.Name) : (e.Name);
            }

            IntPtr r = Native.SHGetFileInfo(probe, attrs, ref info,
                (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.SHFILEINFO)), flags);

            if (r == IntPtr.Zero || info.hIcon == IntPtr.Zero)
            {
                _images.Images.Add(NewBlank());
                return _images.Images.Count - 1;
            }

            using (Icon ic = Icon.FromHandle(info.hIcon))
            {
                try
                {
                    Image src = ic.ToBitmap();
                    Bitmap scaled = new Bitmap(src, _size, _size);
                    src.Dispose();
                    _images.Images.Add(scaled);   // ImageList takes ownership of the bitmap
                }
                finally
                {
                    Native.DestroyIcon(info.hIcon);
                }
            }
            return _images.Images.Count - 1;
        }

        private Bitmap NewBlank()
        {
            return new Bitmap(_size, _size);
        }

        public void Dispose()
        {
            _images.Dispose();
        }
    }
}
