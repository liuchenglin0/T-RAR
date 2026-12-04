using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class SidebarItem
    {
        public string Id;
        public string Text;
        public string Icon;
        public bool IsGroupHeader;
        public bool Enabled = true;
        public Rectangle Bounds;
        public int GroupIndex;
    }

    public class Sidebar : Control
    {
        public event EventHandler<string> ItemClicked;
        private List<SidebarItem> items = new List<SidebarItem>();
        private string selectedId = "";
        private string hoverId = "";
        private Rectangle engineRect;
        private bool engineHover;
        private string engineTitle = "RAR5 原生引擎";
        private string engineSub = "原生压缩 · librar5.dll";
        private bool engineOk = true;

        public Sidebar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Sidebar;
            Width = 190;
            Font = Theme.UIFont;

            AddGroup("压缩包", 0);
            AddItem("open", "打开压缩包", "folder", 0);
            AddItem("recent", "最近打开", "clock", 0);
            AddItem("new", "新建压缩包", "plus", 0);
            AddGroup("工具箱", 1);
            AddItem("batch-compress", "批量压缩", "layers", 1);
            AddItem("batch-extract", "批量解压", "archive", 1);
            AddItem("convert", "压缩包转换", "convert", 1);
            AddGroup("其他", 2);
            AddItem("settings", "设置", "settings", 2);
            AddItem("about", "关于与帮助", "info", 2);
        }

        public string SelectedId { get { return selectedId; } set { selectedId = value ?? ""; Invalidate(); } }

        public void SetEngineStatus(bool ok, string title, string sub)
        {
            engineOk = ok;
            engineTitle = title;
            engineSub = sub;
            Invalidate();
        }

        private void AddGroup(string text, int group)
        {
            SidebarItem it = new SidebarItem();
            it.Text = text;
            it.IsGroupHeader = true;
            it.GroupIndex = group;
            items.Add(it);
        }

        private void AddItem(string id, string text, string icon, int group)
        {
            SidebarItem it = new SidebarItem();
            it.Id = id;
            it.Text = text;
            it.Icon = icon;
            it.GroupIndex = group;
            items.Add(it);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutItems();
        }

        private void LayoutItems()
        {
            int s = Theme.S(this, 1);
            int x = 12 * s;
            int y = 14 * s;
            int w = Width - 24 * s;
            int lastGroup = -1;
            foreach (SidebarItem it in items)
            {
                if (it.IsGroupHeader)
                {
                    if (lastGroup >= 0) y += 10 * s;
                    it.Bounds = new Rectangle(x + 8 * s, y, w - 8 * s, 24 * s);
                    y += 26 * s;
                    lastGroup = it.GroupIndex;
                }
                else
                {
                    it.Bounds = new Rectangle(x, y, w, 36 * s);
                    y += 38 * s;
                }
            }
            int bottom = Height - 78 * s;
            engineRect = new Rectangle(x, bottom, w, 54 * s);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string newHover = "";
            foreach (SidebarItem it in items)
            {
                if (!it.IsGroupHeader && it.Bounds.Contains(e.Location)) { newHover = it.Id; break; }
            }
            bool newEngineHover = engineRect.Contains(e.Location);
            if (newHover != hoverId || newEngineHover != engineHover)
            {
                hoverId = newHover;
                engineHover = newEngineHover;
                Cursor = (newHover.Length > 0 || newEngineHover) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverId = "";
            engineHover = false;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            foreach (SidebarItem it in items)
            {
                if (!it.IsGroupHeader && it.Bounds.Contains(e.Location))
                {
                    if (ItemClicked != null) ItemClicked(this, it.Id);
                    return;
                }
            }
            if (engineRect.Contains(e.Location))
            {
                if (ItemClicked != null) ItemClicked(this, "engine");
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            g.Clear(Theme.Sidebar);
            using (Pen pen = new Pen(Theme.Border, 1)) g.DrawLine(pen, Width - 1, 0, Width - 1, Height);

            foreach (SidebarItem it in items)
            {
                if (it.IsGroupHeader)
                {
                    TextRenderer.DrawText(g, it.Text, Theme.Font(8f, FontStyle.Bold), it.Bounds, Theme.Muted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    continue;
                }
                bool selected = it.Id == selectedId;
                bool hover = it.Id == hoverId;
                Rectangle r = it.Bounds;
                if (selected)
                {
                    Theme.FillRound(g, Theme.PrimarySoft, r, 7 * s);
                    using (SolidBrush b = new SolidBrush(Theme.Primary))
                    {
                        g.FillRectangle(b, r.X, r.Y + 9 * s, 3 * s, r.Height - 18 * s);
                    }
                }
                else if (hover)
                {
                    Theme.FillRound(g, Color.FromArgb(243, 246, 244), r, 7 * s);
                }
                Color fore = selected ? Theme.PrimaryDark : (hover ? Theme.Text : Theme.SubText);
                int ico = 17 * s;
                int ix = r.X + 12 * s;
                int iy = r.Y + (r.Height - ico) / 2;
                VectorIcons.Draw(g, it.Icon, new Rectangle(ix, iy, ico, ico), selected ? Theme.Primary : Theme.SubText, 1.65f);
                using (Font f = Theme.Font(9.5f, selected ? FontStyle.Bold : FontStyle.Regular))
                {
                    Rectangle tr = new Rectangle(r.X + 40 * s, r.Y, r.Width - 48 * s, r.Height);
                    TextRenderer.DrawText(g, it.Text, f, tr, fore, Theme.LeftCenter);
                }
            }

            // engine card
            Color cardBack = engineHover ? (engineOk ? Color.FromArgb(235, 248, 240) : Color.FromArgb(255, 248, 230))
                                         : (engineOk ? Color.FromArgb(243, 249, 245) : Color.FromArgb(255, 250, 240));
            Theme.FillRound(g, cardBack, engineRect, 8 * s);
            Color dot = engineOk ? Theme.Primary : Theme.Warning;
            using (SolidBrush b = new SolidBrush(dot)) g.FillEllipse(b, engineRect.X + 12 * s, engineRect.Y + 19 * s, 7 * s, 7 * s);
            using (Font f = Theme.Font(8.6f, FontStyle.Bold))
            {
                Rectangle tr = new Rectangle(engineRect.X + 26 * s, engineRect.Y + 9 * s, engineRect.Width - 34 * s, 20 * s);
                TextRenderer.DrawText(g, engineTitle, f, tr, engineOk ? Color.FromArgb(22, 101, 52) : Color.FromArgb(146, 64, 14), Theme.LeftCenter);
            }
            using (Font f = Theme.Font(7.8f, FontStyle.Regular))
            {
                Rectangle tr = new Rectangle(engineRect.X + 26 * s, engineRect.Y + 27 * s, engineRect.Width - 34 * s, 18 * s);
                TextRenderer.DrawText(g, engineSub, f, tr, engineOk ? Color.FromArgb(75, 120, 91) : Color.FromArgb(146, 100, 30), Theme.LeftCenter);
            }

            Rectangle footer = new Rectangle(12 * s, Height - 22 * s, Width - 24 * s, 18 * s);
            TextRenderer.DrawText(g, "© 2026 JackyLau", Theme.Font(7.3f, FontStyle.Regular), footer, Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
