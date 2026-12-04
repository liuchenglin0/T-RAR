using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class EmptyView : Control
    {
        public event EventHandler OpenRequested;
        public event EventHandler NewRequested;
        public event EventHandler<string> RecentRequested;

        private List<string> recent = new List<string>();
        private Rectangle openRect;
        private Rectangle newRect;
        private List<Rectangle> recentRects = new List<Rectangle>();
        private string hover = "";
        private bool dragActive;

        public EmptyView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            AllowDrop = true;
        }

        public void SetRecent(List<string> list)
        {
            recent = list ?? new List<string>();
            if (recent.Count > 2) recent = recent.GetRange(0, 2);
            LayoutRects();
            Invalidate();
        }

        public bool DragActive
        {
            get { return dragActive; }
            set { if (dragActive != value) { dragActive = value; Invalidate(); } }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutRects();
        }

        private void LayoutRects()
        {
            int s = Theme.S(this, 1);
            int margin = 22 * s;
            int cardW = Math.Max(300, Width - margin * 2);
            int cardH = Math.Max(300, Height - margin * 2);
            int cardX = (Width - cardW) / 2;
            int cardY = (Height - cardH) / 2;
            int bw = 142 * s, bh = 38 * s, gap = 14 * s;
            int count = recent.Count;
            int recentTotal = count > 0 ? (26 + count * 40) * s : 0;
            int by = count > 0
                ? cardY + cardH - 22 * s - recentTotal - 14 * s - bh
                : cardY + cardH - 118 * s;
            openRect = new Rectangle(cardX + cardW / 2 - bw - gap / 2, by, bw, bh);
            newRect = new Rectangle(cardX + cardW / 2 + gap / 2, by, bw, bh);
            recentRects.Clear();
            int ry = by + bh + (count > 0 ? 40 * s : 26 * s);
            for (int i = 0; i < count; i++)
            {
                recentRects.Add(new Rectangle(cardX + 28 * s, ry + i * 40 * s, cardW - 56 * s, 36 * s));
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string h = "";
            if (openRect.Contains(e.Location)) h = "open";
            else if (newRect.Contains(e.Location)) h = "new";
            else
            {
                for (int i = 0; i < recentRects.Count; i++)
                {
                    if (recentRects[i].Contains(e.Location)) { h = "recent" + i; break; }
                }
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
            if (e.Button != MouseButtons.Left) return;
            if (openRect.Contains(e.Location)) { if (OpenRequested != null) OpenRequested(this, EventArgs.Empty); return; }
            if (newRect.Contains(e.Location)) { if (NewRequested != null) NewRequested(this, EventArgs.Empty); return; }
            for (int i = 0; i < recentRects.Count; i++)
            {
                if (recentRects[i].Contains(e.Location) && i < recent.Count)
                {
                    if (RecentRequested != null) RecentRequested(this, recent[i]);
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            int margin = 22 * s;
            Rectangle card = new Rectangle(margin, margin, Width - margin * 2, Height - margin * 2);
            using (GraphicsPath p = Theme.RoundRect(card, 10 * s))
            {
                using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, p);
                using (Pen pen = new Pen(dragActive ? Theme.Primary : Theme.Border, dragActive ? 2f : 1f))
                {
                    pen.DashStyle = dragActive ? DashStyle.Dash : DashStyle.Solid;
                    g.DrawPath(pen, p);
                }
            }
            if (dragActive)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(40, Theme.Primary))) g.FillPath(b, Theme.RoundRect(card, 10 * s));
            }

            int cx = card.X + card.Width / 2;
            int top = card.Y + 44 * s;
            int circ = 112 * s;
            Rectangle circle = new Rectangle(cx - circ / 2, top, circ, circ);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 249, 241))) g.FillEllipse(b, circle);
            using (Pen pen = new Pen(Color.FromArgb(199, 236, 214), 1.5f)) g.DrawEllipse(pen, circle);
            int ico = 54 * s;
            VectorIcons.Draw(g, "archive", new Rectangle(cx - ico / 2, top + (circ - ico) / 2, ico, ico), Theme.Primary, 1.55f);
            // little sparkles
            using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 193, 94)))
            {
                g.FillEllipse(b, cx + 66 * s, top + 10 * s, 7 * s, 7 * s);
                g.FillEllipse(b, cx - 78 * s, top + 66 * s, 5 * s, 5 * s);
            }

            string title = dragActive ? "松开鼠标，打开压缩包" : "拖拽压缩包到此处";
            Rectangle tr = new Rectangle(card.X, top + circ + 26 * s, card.Width, 34 * s);
            TextRenderer.DrawText(g, title, Theme.Font(17f, FontStyle.Bold), tr, Theme.Text, Theme.Center);

            Rectangle sr = new Rectangle(card.X, top + circ + 62 * s, card.Width, 24 * s);
            TextRenderer.DrawText(g, "支持 RAR / ZIP / 7Z / TAR / GZ / BZ2 / XZ 等格式", Theme.Font(9f, FontStyle.Regular), sr, Theme.SubText, Theme.Center);

            Rectangle nr = new Rectangle(card.X, top + circ + 86 * s, card.Width, 22 * s);
            TextRenderer.DrawText(g, "或点击下方按钮，从电脑中选择压缩包", Theme.Font(8.5f, FontStyle.Regular), nr, Theme.Muted, Theme.Center);

            DrawButton(g, openRect, "打开压缩包", true, hover == "open", s);
            DrawButton(g, newRect, "新建压缩包", false, hover == "new", s);

            if (recent.Count > 0 && recentRects.Count > 0)
            {
                Rectangle hr = new Rectangle(card.X + 28 * s, recentRects[0].Y - 26 * s, card.Width - 56 * s, 20 * s);
                TextRenderer.DrawText(g, "最近打开", Theme.Font(8.5f, FontStyle.Bold), hr, Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                for (int i = 0; i < recentRects.Count && i < recent.Count; i++)
                {
                    Rectangle rr = recentRects[i];
                    bool hov = hover == "recent" + i;
                    if (hov) Theme.FillRound(g, Theme.PrimarySoft, rr, 6 * s);
                    Bitmap icon = FileIcons.Get(recent[i], false, 22 * s);
                    g.DrawImage(icon, rr.X + 8 * s, rr.Y + (rr.Height - icon.Height) / 2, icon.Width, icon.Height);
                    string name = Path.GetFileName(recent[i]);
                    Rectangle nr2 = new Rectangle(rr.X + 38 * s, rr.Y + 2 * s, rr.Width - 46 * s, 18 * s);
                    TextRenderer.DrawText(g, name, Theme.Font(8.8f, FontStyle.Regular), nr2, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                    Rectangle pr = new Rectangle(rr.X + 38 * s, rr.Y + 19 * s, rr.Width - 46 * s, 16 * s);
                    TextRenderer.DrawText(g, Path.GetDirectoryName(recent[i]), Theme.Font(7.6f, FontStyle.Regular), pr, Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                }
            }
        }

        private void DrawButton(Graphics g, Rectangle r, string text, bool primary, bool hover, int s)
        {
            if (primary)
            {
                Theme.FillRound(g, hover ? Theme.PrimaryHover : Theme.Primary, r, 7 * s);
                TextRenderer.DrawText(g, text, Theme.Font(9.5f, FontStyle.Bold), r, Color.White, Theme.Center);
            }
            else
            {
                Theme.FillRound(g, hover ? Color.FromArgb(249, 250, 251) : Color.White, r, 7 * s);
                Theme.DrawRound(g, hover ? Theme.Primary : Theme.BorderStrong, r, 7 * s, 1f);
                TextRenderer.DrawText(g, text, Theme.Font(9.5f, FontStyle.Regular), r, Theme.Text, Theme.Center);
            }
        }
    }
}
