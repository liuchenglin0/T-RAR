using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public static class FileIcons
    {
        private static Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();

        public static Bitmap Get(string path, bool isDirectory, int size)
        {
            string ext = "";
            if (!isDirectory && !string.IsNullOrEmpty(path))
            {
                try { ext = Path.GetExtension(path).ToLowerInvariant(); } catch { }
            }
            string key = (isDirectory ? "dir" : ext) + "_" + size;
            if (cache.ContainsKey(key)) return cache[key];
            Bitmap bmp = Render(isDirectory, ext, size);
            cache[key] = bmp;
            return bmp;
        }

        private static Bitmap LoadArchiveIcon(string ext, int size)
        {
            string name = ArchiveIconName(ext);
            if (name == null) return null;
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons", "new7z", name + ".png");
                if (!File.Exists(path)) return null;
                using (Image src = Image.FromFile(path))
                {
                    Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(src, 0, 0, size, size);
                    }
                    return bmp;
                }
            }
            catch { return null; }
        }

        private static string ArchiveIconName(string ext)
        {
            switch (ext)
            {
                case ".rar": return "rar";
                case ".zip": case ".zipx": return "zip";
                case ".7z": return "7z";
                case ".tar": case ".tgz": return "tar";
                case ".gz": return "gz";
                case ".bz2": return "bz2";
                case ".xz": return "xz";
                case ".iso": return "iso";
                default: return null;
            }
        }

        private static Bitmap Render(bool isDirectory, string ext, int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                float s = size;
                Bitmap archive = LoadArchiveIcon(ext, size);
                if (archive != null) return archive;
                if (isDirectory)
                {
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        float x = s * 0.08f, y = s * 0.22f, w = s * 0.84f, h = s * 0.60f;
                        p.AddLine(x, y + h * 0.18f, x + w * 0.36f, y + h * 0.18f);
                        p.AddLine(x + w * 0.36f, y + h * 0.18f, x + w * 0.44f, y);
                        p.AddLine(x + w * 0.44f, y, x + w, y);
                        p.AddLine(x + w, y, x + w, y + h);
                        p.AddLine(x + w, y + h, x, y + h);
                        p.CloseFigure();
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 190, 61))) g.FillPath(b, p);
                        using (Pen pen = new Pen(Color.FromArgb(230, 160, 20), Math.Max(1f, s * 0.03f))) g.DrawPath(pen, p);
                    }
                    return bmp;
                }
                Color fill;
                string label;
                switch (ext)
                {
                    case ".rar": fill = Color.FromArgb(124, 58, 237); label = "RAR"; break;
                    case ".zip": case ".zipx": fill = Color.FromArgb(234, 179, 8); label = "ZIP"; break;
                    case ".7z": fill = Color.FromArgb(13, 148, 136); label = "7Z"; break;
                    case ".tar": case ".gz": case ".tgz": case ".bz2": case ".xz": case ".zst":
                        fill = Color.FromArgb(100, 116, 139); label = ext.TrimStart('.').ToUpperInvariant(); break;
                    case ".txt": case ".log": case ".ini": case ".md":
                        fill = Color.FromArgb(96, 165, 250); label = "TXT"; break;
                    case ".doc": case ".docx": case ".rtf":
                        fill = Color.FromArgb(37, 99, 235); label = "DOC"; break;
                    case ".xls": case ".xlsx": case ".csv":
                        fill = Color.FromArgb(22, 163, 74); label = "XLS"; break;
                    case ".ppt": case ".pptx":
                        fill = Color.FromArgb(234, 88, 12); label = "PPT"; break;
                    case ".pdf":
                        fill = Color.FromArgb(220, 38, 38); label = "PDF"; break;
                    case ".jpg": case ".jpeg": case ".png": case ".gif": case ".bmp": case ".webp": case ".svg":
                        fill = Color.FromArgb(236, 72, 153); label = "IMG"; break;
                    case ".mp4": case ".avi": case ".mkv": case ".mov": case ".wmv": case ".flv":
                        fill = Color.FromArgb(147, 51, 234); label = "VID"; break;
                    case ".mp3": case ".wav": case ".flac": case ".aac": case ".ogg":
                        fill = Color.FromArgb(217, 70, 239); label = "AUD"; break;
                    case ".exe": case ".msi": case ".bat": case ".cmd":
                        fill = Color.FromArgb(71, 85, 105); label = "EXE"; break;
                    case ".dll": case ".sys": fill = Color.FromArgb(100, 116, 139); label = "DLL"; break;
                    case ".iso": fill = Color.FromArgb(79, 70, 229); label = "ISO"; break;
                    case ".cs": case ".js": case ".ts": case ".py": case ".java": case ".cpp": case ".h": case ".json": case ".xml": case ".html": case ".css":
                        fill = Color.FromArgb(8, 145, 178); label = "COD"; break;
                    default:
                        if (string.IsNullOrEmpty(ext)) { fill = Color.FromArgb(148, 163, 184); label = "FILE"; }
                        else { fill = Color.FromArgb(148, 163, 184); label = ext.TrimStart('.').ToUpperInvariant(); }
                        break;
                }
                if (label.Length > 3) label = label.Substring(0, 3);
                int r = Math.Max(2, (int)(s * 0.18f));
                Rectangle rect = new Rectangle(0, (int)(s * 0.06f), size, (int)(s * 0.88f));
                using (GraphicsPath p = Theme.RoundRect(rect, r))
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Font f = new Font("Segoe UI", Math.Max(4.5f, s * 0.23f), FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    TextRenderer.DrawText(g, label, f, rect, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
            return bmp;
        }
    }
}
