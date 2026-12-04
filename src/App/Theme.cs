using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public static class Theme
    {
        public static readonly Color Primary = Color.FromArgb(22, 163, 74);
        public static readonly Color PrimaryDark = Color.FromArgb(16, 138, 62);
        public static readonly Color PrimaryHover = Color.FromArgb(28, 178, 84);
        public static readonly Color PrimarySoft = Color.FromArgb(233, 248, 239);
        public static readonly Color PrimarySoft2 = Color.FromArgb(214, 242, 225);
        public static readonly Color Accent = Color.FromArgb(255, 138, 0);
        public static readonly Color Text = Color.FromArgb(31, 41, 55);
        public static readonly Color SubText = Color.FromArgb(107, 114, 128);
        public static readonly Color Muted = Color.FromArgb(156, 163, 175);
        public static readonly Color Border = Color.FromArgb(229, 231, 235);
        public static readonly Color BorderStrong = Color.FromArgb(209, 213, 219);
        public static readonly Color Background = Color.FromArgb(244, 246, 248);
        public static readonly Color Card = Color.White;
        public static readonly Color Sidebar = Color.FromArgb(251, 252, 253);
        public static readonly Color Header = Color.FromArgb(248, 250, 251);
        public static readonly Color RowHover = Color.FromArgb(246, 251, 248);
        public static readonly Color Selected = Color.FromArgb(232, 247, 238);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color Warning = Color.FromArgb(245, 158, 11);

        public static Font Font(float size, FontStyle style)
        {
            return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
        }

        public static Font UIFont { get { return Font(9f, FontStyle.Regular); } }
        public static Font UIFontBold { get { return Font(9f, FontStyle.Bold); } }
        public static Font TitleFont { get { return Font(10.5f, FontStyle.Bold); } }
        public static Font H1 { get { return Font(15f, FontStyle.Bold); } }
        public static Font H2 { get { return Font(11f, FontStyle.Bold); } }
        public static Font Small { get { return Font(8.25f, FontStyle.Regular); } }

        public static float Scale(Control c)
        {
            if (c == null) return 1f;
            return c.DeviceDpi / 96f;
        }

        public static int S(Control c, int px)
        {
            return (int)Math.Round(px * Scale(c));
        }

        public static GraphicsPath RoundRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, Color color, Rectangle rect, int radius)
        {
            using (GraphicsPath p = RoundRect(rect, radius))
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillPath(b, p);
            }
        }

        public static void DrawRound(Graphics g, Color color, Rectangle rect, int radius, float width)
        {
            using (GraphicsPath p = RoundRect(rect, radius))
            using (Pen pen = new Pen(color, width))
            {
                g.DrawPath(pen, p);
            }
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, Rectangle rect, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text ?? "", font, rect, color, flags);
        }

        public static readonly TextFormatFlags LeftCenter = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        public static readonly TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        public static readonly TextFormatFlags RightCenter = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

        public static string FormatSize(long bytes)
        {
            if (bytes < 0) return "—";
            if (bytes < 1024) return bytes + " B";
            double v = bytes;
            string[] units = new string[] { "KB", "MB", "GB", "TB" };
            int i = -1;
            do
            {
                v = v / 1024.0;
                i++;
            } while (v >= 1024 && i < units.Length - 1);
            if (v >= 100) return v.ToString("0") + " " + units[i];
            if (v >= 10) return v.ToString("0.0") + " " + units[i];
            return v.ToString("0.00") + " " + units[i];
        }

        public static string Elide(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (width <= 0) return "";
            if (TextRenderer.MeasureText(text, font).Width <= width) return text;
            string s = text;
            while (s.Length > 1 && TextRenderer.MeasureText(s + "...", font).Width > width)
            {
                s = s.Substring(0, s.Length - 1);
            }
            return s + "...";
        }

        public static void SetHighQuality(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        }

        public static Color Blend(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }
}
