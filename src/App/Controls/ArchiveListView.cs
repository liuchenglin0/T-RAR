using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class ArchiveListItem
    {
        public ArchiveEntry Entry;
        public bool IsChecked;
        public string DisplayName;
        public string ToolTipText;

        public string Text
        {
            get { return DisplayName; }
            set { DisplayName = value; }
        }
    }

    public class ArchiveListView : Control
    {
        private List<ArchiveListItem> items = new List<ArchiveListItem>();
        private List<ArchiveListItem> selected = new List<ArchiveListItem>();
        private ArchiveListItem anchor;
        private int hoverIndex = -1;
        private int sortColumn = 0;
        private bool sortAscending = true;
        private int scrollRow;
        private VScrollBar vbar;
        private ToolTip tips;
        private Font boldFont;
        private Font headerFont;

        private static readonly string[] Headers = new string[] { "名称", "大小", "压缩后", "类型", "修改时间", "CRC32" };
        private int[] widths = new int[6];

        public event EventHandler ItemSelectionChanged;

        public ArchiveListView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Font = Theme.Font(9f, FontStyle.Regular);
            boldFont = Theme.Font(9f, FontStyle.Bold);
            headerFont = Theme.Font(8.5f, FontStyle.Regular);
            vbar = new VScrollBar();
            vbar.Visible = false;
            vbar.ValueChanged += delegate { scrollRow = vbar.Value; Invalidate(); };
            Controls.Add(vbar);
            tips = new ToolTip();
            tips.InitialDelay = 500;
            AdjustColumnWidths();
        }

        public List<ArchiveListItem> Items { get { return items; } }
        public List<ArchiveListItem> SelectedItems
        {
            get
            {
                List<ArchiveListItem> result = new List<ArchiveListItem>();
                foreach (ArchiveListItem it in items)
                {
                    if (selected.Contains(it)) result.Add(it);
                }
                return result;
            }
        }

        public List<ArchiveListItem> CheckedArchiveItems
        {
            get
            {
                List<ArchiveListItem> result = new List<ArchiveListItem>();
                foreach (ArchiveListItem it in items) if (it.IsChecked) result.Add(it);
                return result;
            }
        }

        public List<ArchiveListItem> SelectedArchiveItems { get { return SelectedItems; } }
        public int SortColumn { get { return sortColumn; } }
        public bool SortAscending { get { return sortAscending; } }

        public void BeginUpdate() { }
        public void EndUpdate()
        {
            if (selected.Count > 0)
            {
                List<ArchiveListItem> keep = new List<ArchiveListItem>();
                foreach (ArchiveListItem it in selected) if (items.Contains(it)) keep.Add(it);
                selected = keep;
            }
            UpdateScrollBar();
            Invalidate();
        }

        public void AdjustColumnWidths()
        {
            if (vbar == null) return;
            int s = Theme.S(this, 1);
            int available = Math.Max(200, ClientSize.Width - (vbar.Visible ? vbar.Width : 0) - 2);
            int fixedW = 82 * s + 82 * s + 84 * s + 146 * s + 80 * s;
            int name = Math.Max(120 * s, available - fixedW);
            widths[0] = name;
            widths[1] = 82 * s;
            widths[2] = 82 * s;
            widths[3] = 84 * s;
            widths[4] = 146 * s;
            widths[5] = Math.Max(60 * s, available - name - (82 + 82 + 84 + 146) * s);
            Invalidate();
        }

        public void SortNow()
        {
            if (items.Count <= 1) return;
            items.Sort(delegate(ArchiveListItem a, ArchiveListItem b)
            {
                if (a.Entry.IsDirectory != b.Entry.IsDirectory) return a.Entry.IsDirectory ? -1 : 1;
                int cmp = 0;
                switch (sortColumn)
                {
                    case 1: cmp = a.Entry.Size.CompareTo(b.Entry.Size); break;
                    case 2: cmp = a.Entry.PackedSize.CompareTo(b.Entry.PackedSize); break;
                    case 3: cmp = string.Compare(a.Entry.TypeText, b.Entry.TypeText, StringComparison.CurrentCultureIgnoreCase); break;
                    case 4: cmp = a.Entry.Modified.CompareTo(b.Entry.Modified); break;
                    case 5: cmp = string.Compare(a.Entry.Crc, b.Entry.Crc, StringComparison.OrdinalIgnoreCase); break;
                    default: cmp = string.Compare(a.DisplayName ?? "", b.DisplayName ?? "", StringComparison.CurrentCultureIgnoreCase); break;
                }
                if (cmp == 0) cmp = string.Compare(a.DisplayName ?? "", b.DisplayName ?? "", StringComparison.CurrentCultureIgnoreCase);
                return sortAscending ? cmp : -cmp;
            });
            scrollRow = 0;
            UpdateScrollBar();
            Invalidate();
        }

        public void SelectAllItems(bool select)
        {
            selected.Clear();
            if (select)
            {
                foreach (ArchiveListItem it in items) selected.Add(it);
            }
            Invalidate();
            if (ItemSelectionChanged != null) ItemSelectionChanged(this, EventArgs.Empty);
        }

        public void ClearSelection()
        {
            selected.Clear();
            if (ItemSelectionChanged != null) ItemSelectionChanged(this, EventArgs.Empty);
            Invalidate();
        }

        private int RowHeight { get { return Theme.S(this, 36); } }
        private int HeaderHeight { get { return Theme.S(this, 34); } }

        private void UpdateScrollBar()
        {
            if (vbar == null) return;
            int visible = Math.Max(1, (Height - HeaderHeight) / Math.Max(1, RowHeight));
            int max = Math.Max(0, items.Count - visible);
            if (scrollRow > max) scrollRow = max;
            vbar.Bounds = new Rectangle(Width - Theme.S(this, 16), HeaderHeight, Theme.S(this, 16), Math.Max(0, Height - HeaderHeight));
            vbar.Minimum = 0;
            vbar.Maximum = Math.Max(0, items.Count - 1);
            vbar.LargeChange = Math.Max(1, visible);
            vbar.SmallChange = 1;
            vbar.Value = Math.Min(scrollRow, vbar.Maximum);
            vbar.Visible = items.Count > visible;
            if (!vbar.Visible) scrollRow = 0;
            AdjustColumnWidths();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScrollBar();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!vbar.Visible) return;
            int delta = e.Delta > 0 ? -3 : 3;
            int max = Math.Max(0, vbar.Maximum - vbar.LargeChange + 1);
            int v = Math.Max(0, Math.Min(max, scrollRow + delta));
            if (v != scrollRow)
            {
                scrollRow = v;
                vbar.Value = v;
                Invalidate();
            }
        }

        private int ItemIndexAt(Point p)
        {
            if (p.Y < HeaderHeight) return -1;
            int idx = scrollRow + (p.Y - HeaderHeight) / Math.Max(1, RowHeight);
            if (idx >= 0 && idx < items.Count) return idx;
            return -1;
        }

        private Rectangle ItemRect(int index)
        {
            return new Rectangle(0, HeaderHeight + (index - scrollRow) * RowHeight, Width - (vbar.Visible ? vbar.Width : 0), RowHeight);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = ItemIndexAt(e.Location);
            if (idx != hoverIndex)
            {
                hoverIndex = idx;
                Invalidate();
            }
            if (idx >= 0)
            {
                Rectangle r = ItemRect(idx);
                Rectangle cb = new Rectangle(r.Left + Theme.S(this, 10), r.Top + (r.Height - Theme.S(this, 16)) / 2, Theme.S(this, 16), Theme.S(this, 16));
                Cursor = cb.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
                string text = items[idx].ToolTipText ?? items[idx].Entry.Path;
                if (text != null) tips.SetToolTip(this, text);
            }
            else
            {
                Cursor = Cursors.Default;
                tips.SetToolTip(this, "");
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverIndex = -1;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left && e.Y < HeaderHeight)
            {
                int x = 0;
                for (int i = 0; i < widths.Length; i++)
                {
                    if (e.X >= x && e.X < x + widths[i])
                    {
                        if (sortColumn == i) sortAscending = !sortAscending;
                        else { sortColumn = i; sortAscending = true; }
                        SortNow();
                        return;
                    }
                    x += widths[i];
                }
                return;
            }
            int idx = ItemIndexAt(e.Location);
            if (idx < 0)
            {
                if (e.Button == MouseButtons.Left) ClearSelection();
                return;
            }
            Rectangle r = ItemRect(idx);
            Rectangle cb = new Rectangle(r.Left + Theme.S(this, 10), r.Top + (r.Height - Theme.S(this, 16)) / 2, Theme.S(this, 16), Theme.S(this, 16));
            if (e.Button == MouseButtons.Left && cb.Contains(e.Location))
            {
                items[idx].IsChecked = !items[idx].IsChecked;
                Invalidate();
                return;
            }
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right)
            {
                bool ctrl = (Control.ModifierKeys & Keys.Control) == Keys.Control;
                bool shift = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;
                if (shift && anchor != null)
                {
                    int a = items.IndexOf(anchor);
                    if (a >= 0)
                    {
                        selected.Clear();
                        int lo = Math.Min(a, idx), hi = Math.Max(a, idx);
                        for (int i = lo; i <= hi; i++) selected.Add(items[i]);
                    }
                }
                else if (ctrl)
                {
                    if (selected.Contains(items[idx])) selected.Remove(items[idx]);
                    else selected.Add(items[idx]);
                    anchor = items[idx];
                }
                else
                {
                    selected.Clear();
                    selected.Add(items[idx]);
                    anchor = items[idx];
                }
                Invalidate();
                if (ItemSelectionChanged != null) ItemSelectionChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            int idx = ItemIndexAt(e.Location);
            if (idx >= 0)
            {
                selected.Clear();
                selected.Add(items[idx]);
                Invalidate();
                if (ItemSelectionChanged != null) ItemSelectionChanged(this, EventArgs.Empty);
            }
            base.OnMouseDoubleClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int current = selected.Count > 0 ? items.IndexOf(selected[selected.Count - 1]) : -1;
            if (e.KeyCode == Keys.Down)
            {
                SelectIndex(Math.Min(items.Count - 1, current + 1));
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                SelectIndex(Math.Max(0, current - 1));
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.PageDown)
            {
                int step = Math.Max(1, (Height - HeaderHeight) / RowHeight - 1);
                SelectIndex(Math.Min(items.Count - 1, current + step));
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.PageUp)
            {
                int step = Math.Max(1, (Height - HeaderHeight) / RowHeight - 1);
                SelectIndex(Math.Max(0, current - step));
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Home)
            {
                SelectIndex(0);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.End)
            {
                SelectIndex(items.Count - 1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Space)
            {
                foreach (ArchiveListItem it in SelectedItems) it.IsChecked = !it.IsChecked;
                Invalidate();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.A)
            {
                SelectAllItems(true);
                e.Handled = true;
            }
            if (!e.Handled) base.OnKeyDown(e);
        }

        private void SelectIndex(int index)
        {
            if (index < 0 || index >= items.Count) return;
            selected.Clear();
            selected.Add(items[index]);
            anchor = items[index];
            EnsureVisible(index);
            Invalidate();
            if (ItemSelectionChanged != null) ItemSelectionChanged(this, EventArgs.Empty);
        }

        private void EnsureVisible(int index)
        {
            int visible = Math.Max(1, (Height - HeaderHeight) / RowHeight);
            if (index < scrollRow) scrollRow = index;
            else if (index >= scrollRow + visible) scrollRow = index - visible + 1;
            if (vbar.Visible) vbar.Value = Math.Max(0, Math.Min(scrollRow, vbar.Maximum));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            g.Clear(Color.White);
            int hh = HeaderHeight;
            int width = Width - (vbar.Visible ? vbar.Width : 0);

            using (SolidBrush b = new SolidBrush(Theme.Header)) g.FillRectangle(b, 0, 0, width, hh);
            using (Pen p = new Pen(Theme.Border, 1)) g.DrawLine(p, 0, hh - 1, width, hh - 1);
            int x = 0;
            for (int i = 0; i < Headers.Length; i++)
            {
                Rectangle hr = new Rectangle(x, 0, widths[i], hh);
                TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                if (i == 1 || i == 2) flags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
                Rectangle tr = new Rectangle(hr.X + 12 * s, hr.Y, Math.Max(10, hr.Width - 24 * s), hr.Height);
                TextRenderer.DrawText(g, Headers[i], headerFont, tr, Theme.SubText, flags);
                if (i == sortColumn)
                {
                    int ax = hr.Right - 14 * s;
                    int ay = hr.Top + hr.Height / 2;
                    using (SolidBrush b = new SolidBrush(Theme.SubText))
                    using (GraphicsPath path = new GraphicsPath())
                    {
                        if (sortAscending) path.AddPolygon(new Point[] { new Point(ax - 4 * s, ay + 2 * s), new Point(ax + 4 * s, ay + 2 * s), new Point(ax, ay - 3 * s) });
                        else path.AddPolygon(new Point[] { new Point(ax - 4 * s, ay - 2 * s), new Point(ax + 4 * s, ay - 2 * s), new Point(ax, ay + 3 * s) });
                        g.FillPath(b, path);
                    }
                }
                x += widths[i];
            }

            int rh = RowHeight;
            int visible = (Height - hh) / Math.Max(1, rh) + 1;
            int end = Math.Min(items.Count, scrollRow + visible);
            for (int i = scrollRow; i < end; i++)
            {
                ArchiveListItem item = items[i];
                Rectangle row = ItemRect(i);
                bool isSel = selected.Contains(item);
                Color back = Color.White;
                if (isSel) back = Theme.Selected;
                else if (item.IsChecked) back = Color.FromArgb(248, 253, 250);
                else if (i == hoverIndex) back = Theme.RowHover;
                using (SolidBrush b = new SolidBrush(back)) g.FillRectangle(b, row);
                using (Pen p = new Pen(Color.FromArgb(242, 244, 246), 1)) g.DrawLine(p, row.Left + 8 * s, row.Bottom - 1, row.Right, row.Bottom - 1);

                Rectangle cb = new Rectangle(row.Left + 10 * s, row.Top + (rh - 16 * s) / 2, 16 * s, 16 * s);
                Theme.FillRound(g, item.IsChecked ? Theme.Primary : Color.White, cb, 4 * s);
                if (!item.IsChecked) Theme.DrawRound(g, Color.FromArgb(203, 210, 219), cb, 4 * s, 1f);
                if (item.IsChecked)
                {
                    using (Pen p = new Pen(Color.White, Math.Max(1.4f, 1.6f * s)))
                    {
                        p.StartCap = LineCap.Round;
                        p.EndCap = LineCap.Round;
                        g.DrawLine(p, cb.Left + 4 * s, cb.Top + 8 * s, cb.Left + 7 * s, cb.Top + 11 * s);
                        g.DrawLine(p, cb.Left + 7 * s, cb.Top + 11 * s, cb.Left + 12 * s, cb.Top + 5 * s);
                    }
                }
                Bitmap ico = FileIcons.Get(item.Entry.Path, item.Entry.IsDirectory, 18 * s);
                int ix = cb.Right + 8 * s;
                g.DrawImage(ico, ix, row.Top + (rh - ico.Height) / 2, ico.Width, ico.Height);
                int textLeft = ix + ico.Width + 8 * s;
                Rectangle nameRect = new Rectangle(textLeft, row.Top, Math.Max(10, widths[0] - (textLeft - row.Left) - 6 * s), rh);
                Font f = item.Entry.IsDirectory ? boldFont : Font;
                TextRenderer.DrawText(g, item.Text ?? "", f, nameRect, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

                int cx = row.Left + widths[0];
                for (int c = 1; c < 6; c++)
                {
                    string text = "";
                    if (c == 1) text = item.Entry.IsDirectory ? "" : Theme.FormatSize(item.Entry.Size);
                    else if (c == 2) text = item.Entry.IsDirectory ? "" : Theme.FormatSize(item.Entry.PackedSize);
                    else if (c == 3) text = item.Entry.TypeText;
                    else if (c == 4) text = item.Entry.Modified.Year > 1900 ? item.Entry.Modified.ToString("yyyy-MM-dd HH:mm") : "";
                    else if (c == 5) text = item.Entry.Crc ?? "";
                    if (!string.IsNullOrEmpty(text))
                    {
                        Rectangle cr = new Rectangle(cx, row.Top, widths[c], rh);
                        TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                        if (c == 1 || c == 2) flags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
                        Rectangle tr = new Rectangle(cr.X + 8 * s, cr.Y, Math.Max(10, cr.Width - 16 * s), cr.Height);
                        TextRenderer.DrawText(g, text, Font, tr, Theme.SubText, flags);
                    }
                    cx += widths[c];
                }
            }

            if (items.Count == 0)
            {
                TextRenderer.DrawText(g, "此文件夹为空", Theme.Font(9.5f, FontStyle.Regular),
                    new Rectangle(0, hh, width, Height - hh), Theme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }
}
