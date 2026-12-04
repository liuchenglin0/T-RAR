using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class PathBar : Control
    {
        public event EventHandler BackRequested;
        public event EventHandler UpRequested;
        public event EventHandler RefreshRequested;
        public event EventHandler SearchChanged;

        private string archivePath = "";
        private string folderPath = "";
        private Rectangle backRect;
        private Rectangle upRect;
        private Rectangle refreshRect;
        private string hover = "";
        private SearchBox search;

        public PathBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Height = 50;
            search = new SearchBox();
            search.SearchTextChanged += delegate { if (SearchChanged != null) SearchChanged(this, EventArgs.Empty); };
            Controls.Add(search);
            search.Visible = false;
        }

        public SearchBox Search { get { return search; } }
        public bool CanGoBack { get; set; }
        public bool CanGoUp { get; set; }
        public bool HasArchive { get { return !string.IsNullOrEmpty(archivePath); } }

        public void SetPath(string archive, string folder)
        {
            archivePath = archive ?? "";
            folderPath = folder ?? "";
            search.Visible = archivePath.Length > 0;
            Invalidate();
        }

        public void SetSearchVisible(bool visible)
        {
            search.Visible = visible && archivePath.Length > 0;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (search == null) return;
            int s = Theme.S(this, 1);
            search.SetBounds(Width - 16 * s - 210 * s, (Height - 30 * s) / 2, 210 * s, 30 * s);
            backRect = new Rectangle(12 * s, (Height - 30 * s) / 2, 30 * s, 30 * s);
            upRect = new Rectangle(46 * s, (Height - 30 * s) / 2, 30 * s, 30 * s);
            refreshRect = new Rectangle(Width - 16 * s - 210 * s - 38 * s, (Height - 30 * s) / 2, 30 * s, 30 * s);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string h = "";
            if (backRect.Contains(e.Location) && CanGoBack) h = "back";
            else if (upRect.Contains(e.Location) && CanGoUp) h = "up";
            else if (refreshRect.Contains(e.Location) && HasArchive) h = "refresh";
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
            if (backRect.Contains(e.Location) && CanGoBack) { if (BackRequested != null) BackRequested(this, EventArgs.Empty); return; }
            if (upRect.Contains(e.Location) && CanGoUp) { if (UpRequested != null) UpRequested(this, EventArgs.Empty); return; }
            if (refreshRect.Contains(e.Location) && HasArchive) { if (RefreshRequested != null) RefreshRequested(this, EventArgs.Empty); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            g.Clear(Color.White);
            using (Pen pen = new Pen(Theme.Border, 1)) g.DrawLine(pen, 0, Height - 1, Width, Height - 1);

            DrawNav(g, backRect, "back", CanGoBack, hover == "back", s);
            DrawNav(g, upRect, "up", CanGoUp, hover == "up", s);

            int textX = 88 * s;
            int textRight = (search.Visible ? refreshRect.X : Width - 16 * s) - 12 * s;
            Rectangle tr = new Rectangle(textX, 0, Math.Max(50, textRight - textX), Height);
            if (string.IsNullOrEmpty(archivePath))
            {
                TextRenderer.DrawText(g, "未打开压缩包", Theme.Font(9.5f, FontStyle.Regular), tr, Theme.Muted, Theme.LeftCenter);
            }
            else
            {
                string name = Path.GetFileName(archivePath);
                using (Font bold = Theme.Font(9.5f, FontStyle.Bold))
                using (Font normal = Theme.Font(9.5f, FontStyle.Regular))
                {
                    Size nameSize = TextRenderer.MeasureText(name, bold);
                    int maxName = Math.Max(30, tr.Width - 10);
                    string shownName = Theme.Elide(name, bold, Math.Min(nameSize.Width, maxName));
                    Rectangle nr = new Rectangle(tr.X, tr.Y, Math.Min(TextRenderer.MeasureText(shownName, bold).Width + 4, maxName), tr.Height);
                    TextRenderer.DrawText(g, shownName, bold, nr, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    if (!string.IsNullOrEmpty(folderPath))
                    {
                        string crumb = "  ›  " + folderPath.Replace("\\", "  ›  ");
                        Rectangle cr = new Rectangle(nr.Right, tr.Y, Math.Max(10, tr.Right - nr.Right), tr.Height);
                        TextRenderer.DrawText(g, crumb, normal, cr, Theme.SubText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                    }
                }
            }

            if (HasArchive)
            {
                if (hover == "refresh") Theme.FillRound(g, Theme.PrimarySoft, refreshRect, 5 * s);
                int ico = 16 * s;
                VectorIcons.Draw(g, "refresh", new Rectangle(refreshRect.X + (refreshRect.Width - ico) / 2, refreshRect.Y + (refreshRect.Height - ico) / 2, ico, ico), Theme.SubText, 1.8f);
            }
        }

        private void DrawNav(Graphics g, Rectangle r, string icon, bool enabled, bool hover, int s)
        {
            if (hover && enabled) Theme.FillRound(g, Theme.PrimarySoft, r, 5 * s);
            int ico = 16 * s;
            Color c = enabled ? (hover ? Theme.Primary : Theme.SubText) : Theme.Muted;
            VectorIcons.Draw(g, icon, new Rectangle(r.X + (r.Width - ico) / 2, r.Y + (r.Height - ico) / 2, ico, ico), c, 1.9f);
        }
    }
}
