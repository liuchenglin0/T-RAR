using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class InfoPanel : Control
    {
        public event EventHandler ExtractRequested;
        public event EventHandler TestRequested;

        private ArchiveInfo info;
        private Rectangle extractRect;
        private Rectangle testRect;
        private string hover = "";

        public InfoPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Width = 236;
        }

        public ArchiveInfo Info
        {
            get { return info; }
            set { info = value; Invalidate(); }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int s = Theme.S(this, 1);
            int x = 16 * s;
            int w = Width - 32 * s;
            int bottom = Height - 16 * s;
            testRect = new Rectangle(x, bottom - 36 * s, w, 36 * s);
            extractRect = new Rectangle(x, bottom - 36 * s - 8 * s - 36 * s, w, 36 * s);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string h = "";
            if (info != null)
            {
                if (extractRect.Contains(e.Location)) h = "extract";
                else if (testRect.Contains(e.Location)) h = "test";
            }
            if (h != hover)
            {
                hover = h;
                Cursor = h.Length > 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = "";
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (info == null) return;
            if (extractRect.Contains(e.Location)) { if (ExtractRequested != null) ExtractRequested(this, EventArgs.Empty); }
            else if (testRect.Contains(e.Location)) { if (TestRequested != null) TestRequested(this, EventArgs.Empty); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            g.Clear(Color.White);
            using (Pen pen = new Pen(Theme.Border, 1)) g.DrawLine(pen, 0, 0, 0, Height);
            Rectangle header = new Rectangle(16 * s, 16 * s, Width - 32 * s, 24 * s);
            TextRenderer.DrawText(g, "压缩包信息", Theme.Font(10f, FontStyle.Bold), header, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            if (info == null)
            {
                Rectangle r = new Rectangle(16 * s, 60 * s, Width - 32 * s, Height - 80 * s);
                TextRenderer.DrawText(g, "打开一个压缩包\r\n即可查看详细信息", Theme.Font(9f, FontStyle.Regular), r, Theme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
                return;
            }

            int y = 52 * s;
            int iconSize = 38 * s;
            Bitmap ico = FileIcons.Get(info.ArchivePath, false, iconSize);
            g.DrawImage(ico, 16 * s, y, iconSize, iconSize);
            string name = Path.GetFileName(info.ArchivePath);
            Rectangle nr = new Rectangle(16 * s + iconSize + 10 * s, y + 1 * s, Width - 32 * s - iconSize - 10 * s, 20 * s);
            TextRenderer.DrawText(g, name, Theme.Font(9.2f, FontStyle.Bold), nr, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            Rectangle fr = new Rectangle(nr.X, y + 21 * s, nr.Width, 18 * s);
            TextRenderer.DrawText(g, Formats.DisplayName(info.Format) + " 压缩包", Theme.Font(8f, FontStyle.Regular), fr, Theme.SubText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int dy = y + iconSize + 16 * s;
            using (Pen pen = new Pen(Theme.Border, 1)) g.DrawLine(pen, 16 * s, dy, Width - 16 * s, dy);
            y = dy + 14 * s;

            DrawRow(g, "原始大小", Theme.FormatSize(info.TotalSize), ref y, s, Theme.Text);
            DrawRow(g, "压缩后", Theme.FormatSize(info.PackedSize), ref y, s, Theme.Text);
            DrawRow(g, "压缩率", info.Ratio.ToString("0.0") + "%", ref y, s, Theme.PrimaryDark);
            DrawRow(g, "文件数量", info.FileCount + " 个", ref y, s, Theme.Text);
            DrawRow(g, "文件夹", info.FolderCount + " 个", ref y, s, Theme.Text);
            DrawRow(g, "加密", info.IsEncrypted ? (info.HasEncryptedNames ? "是（隐藏文件名）" : "是") : "否", ref y, s, info.IsEncrypted ? Theme.Accent : Theme.Text);
            DrawRow(g, "分卷", info.VolumeCount > 1 ? info.VolumeCount + " 卷" : "单卷", ref y, s, Theme.Text);

            int pathY = y + 14 * s;
            if (pathY + 48 * s < extractRect.Y)
            {
                using (Pen pen = new Pen(Theme.Border, 1)) g.DrawLine(pen, 16 * s, pathY, Width - 16 * s, pathY);
                Rectangle pl = new Rectangle(16 * s, pathY + 10 * s, Width - 32 * s, 16 * s);
                TextRenderer.DrawText(g, "所在位置", Theme.Font(7.8f, FontStyle.Regular), pl, Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                Rectangle pv = new Rectangle(16 * s, pathY + 27 * s, Width - 32 * s, 18 * s);
                TextRenderer.DrawText(g, Path.GetDirectoryName(info.ArchivePath), Theme.Font(8f, FontStyle.Regular), pv, Theme.SubText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.PathEllipsis);
            }

            bool hov = hover == "extract";
            Theme.FillRound(g, hov ? Theme.PrimaryHover : Theme.Primary, extractRect, 7 * s);
            TextRenderer.DrawText(g, "解压到...", Theme.Font(9.5f, FontStyle.Bold), extractRect, Color.White, Theme.Center);

            Theme.FillRound(g, hover == "test" ? Color.FromArgb(249, 250, 251) : Color.White, testRect, 7 * s);
            Theme.DrawRound(g, hover == "test" ? Theme.Primary : Theme.BorderStrong, testRect, 7 * s, 1f);
            TextRenderer.DrawText(g, "测试压缩包", Theme.Font(9f, FontStyle.Regular), testRect, Theme.Text, Theme.Center);
        }

        private void DrawRow(Graphics g, string label, string value, ref int y, int s, Color valueColor)
        {
            Rectangle lr = new Rectangle(16 * s, y, 96 * s, 26 * s);
            TextRenderer.DrawText(g, label, Theme.Font(8.5f, FontStyle.Regular), lr, Theme.SubText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            Rectangle vr = new Rectangle(Width - 16 * s - 124 * s, y, 124 * s, 26 * s);
            TextRenderer.DrawText(g, value, Theme.Font(8.6f, FontStyle.Regular), vr, valueColor, Theme.RightCenter);
            y += 27 * s;
        }
    }
}
