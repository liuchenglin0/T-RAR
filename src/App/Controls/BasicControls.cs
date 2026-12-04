using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class AppButton : Control
    {
        public bool Primary;
        public bool Danger;
        public int Radius = 6;

        public void PerformClick()
        {
            if (Enabled) OnClick(EventArgs.Empty);
        }
        private bool hover;
        private bool pressed;

        public AppButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = Theme.UIFont;
            Size = new Size(92, 34);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color back, fore, border;
            if (!Enabled)
            {
                back = Color.FromArgb(243, 244, 246);
                fore = Theme.Muted;
                border = Theme.Border;
            }
            else if (Primary)
            {
                back = pressed ? Theme.PrimaryDark : (hover ? Theme.PrimaryHover : Theme.Primary);
                fore = Color.White;
                border = back;
            }
            else if (Danger)
            {
                back = hover ? Color.FromArgb(254, 242, 242) : Color.White;
                fore = Theme.Danger;
                border = hover ? Color.FromArgb(252, 165, 165) : Theme.BorderStrong;
            }
            else
            {
                back = pressed ? Color.FromArgb(240, 242, 245) : (hover ? Color.FromArgb(249, 250, 251) : Color.White);
                fore = Theme.Text;
                border = hover ? Color.FromArgb(190, 197, 205) : Theme.BorderStrong;
            }
            if (BackColor != Color.Transparent && !Primary && !Danger && BackColor != Color.White)
            {
                back = BackColor;
            }
            Theme.FillRound(g, back, r, Radius * s);
            Theme.DrawRound(g, border, r, Radius * s, 1f);
            TextRenderer.DrawText(g, Text, Font, r, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    public class IconButton : Control
    {
        public string Icon = "open";
        public Color IconColor = Theme.SubText;
        public Color HoverColor = Theme.PrimarySoft;
        public int Radius = 5;
        private bool hover;
        private bool pressed;

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(30, 30);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            if (hover && Enabled)
            {
                Theme.FillRound(g, pressed ? Theme.PrimarySoft2 : HoverColor, new Rectangle(0, 0, Width - 1, Height - 1), Radius * s);
            }
            Color c = Enabled ? IconColor : Theme.Muted;
            int pad = Theme.S(this, 7);
            VectorIcons.Draw(g, Icon, new Rectangle(pad, pad, Width - pad * 2, Height - pad * 2), c, 1.8f);
        }
    }

    public class WindowButton : Control
    {
        public string Icon = "close";
        public bool CloseButton;
        private bool hover;
        private bool pressed;

        public WindowButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(46, 44);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            Color back = Color.Transparent;
            Color fore = Theme.SubText;
            if (hover)
            {
                if (CloseButton) { back = Color.FromArgb(232, 17, 35); fore = Color.White; }
                else { back = Color.FromArgb(243, 244, 246); fore = Theme.Text; }
            }
            if (pressed && !CloseButton) back = Color.FromArgb(235, 237, 240);
            if (back != Color.Transparent) g.FillRectangle(new SolidBrush(back), ClientRectangle);
            int s = Theme.S(this, 1);
            int pad = Theme.S(this, 13);
            VectorIcons.Draw(g, Icon, new Rectangle(pad, pad, Width - pad * 2, Height - pad * 2), fore, 1.6f);
        }
    }

    public class RibbonButton : Control
    {
        public string Icon = "archive";
        public bool PrimaryTile;
        private bool hover;
        private bool pressed;

        public RibbonButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = Theme.Font(9f, FontStyle.Regular);
            Size = new Size(88, 74);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            Rectangle r = new Rectangle(2, 1, Width - 5, Height - 3);
            Color iconColor;
            Color textColor;
            if (!Enabled)
            {
                iconColor = Color.FromArgb(190, 196, 204);
                textColor = Theme.Muted;
                if (PrimaryTile)
                {
                    Theme.FillRound(g, Color.FromArgb(229, 231, 235), r, 8 * s);
                }
            }
            else if (PrimaryTile)
            {
                Color top = pressed ? Theme.PrimaryDark : (hover ? Theme.PrimaryHover : Theme.Primary);
                using (LinearGradientBrush b = new LinearGradientBrush(r, top, Theme.Blend(top, Color.Black, 0.08), 90f))
                using (GraphicsPath p = Theme.RoundRect(r, 8 * s))
                {
                    g.FillPath(b, p);
                }
                iconColor = Color.White;
                textColor = Color.White;
            }
            else
            {
                if (hover) Theme.FillRound(g, pressed ? Theme.PrimarySoft2 : Theme.PrimarySoft, r, 8 * s);
                iconColor = hover ? Theme.PrimaryDark : Theme.Primary;
                textColor = Theme.Text;
            }
            int iconSize = Theme.S(this, 27);
            int iconX = (Width - iconSize) / 2;
            int iconY = Theme.S(this, 11);
            VectorIcons.Draw(g, Icon, new Rectangle(iconX, iconY, iconSize, iconSize), iconColor, 1.75f);
            Rectangle textRect = new Rectangle(2, Theme.S(this, 44), Width - 4, Theme.S(this, 22));
            TextRenderer.DrawText(g, Text, Font, textRect, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    public class InputBox : UserControl
    {
        private TextBox box;
        private string placeholder = "";
        private bool focused;
        private readonly int radius = 6;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public InputBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.White;
            Height = 34;
            box = new TextBox();
            box.BorderStyle = BorderStyle.None;
            box.Font = Theme.Font(9.5f, FontStyle.Regular);
            box.BackColor = Color.White;
            box.ForeColor = Theme.Text;
            box.TabStop = true;
            box.TextChanged += delegate { OnTextChanged(EventArgs.Empty); };
            box.Enter += delegate { focused = true; Invalidate(); };
            box.Leave += delegate { focused = false; Invalidate(); };
            box.KeyDown += delegate(object sender, KeyEventArgs e) { OnKeyDown(e); };
            Controls.Add(box);
            BackColor = Color.White;
        }

        public TextBox InnerTextBox { get { return box; } }

        public override string Text
        {
            get { return box.Text; }
            set { box.Text = value; }
        }

        public string Placeholder
        {
            get { return placeholder; }
            set
            {
                placeholder = value;
                if (box.IsHandleCreated)
                {
                    SendMessage(box.Handle, 0x1501, (IntPtr)1, value);
                }
            }
        }

        public bool ReadOnly
        {
            get { return box.ReadOnly; }
            set { box.ReadOnly = value; box.BackColor = value ? Color.FromArgb(249, 250, 251) : Color.White; }
        }

        public char PasswordChar
        {
            get { return box.PasswordChar; }
            set { box.PasswordChar = value; }
        }

        public int MaxLength
        {
            get { return box.MaxLength; }
            set { box.MaxLength = value; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!string.IsNullOrEmpty(placeholder)) SendMessage(box.Handle, 0x1501, (IntPtr)1, placeholder);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (box == null) return;
            int left = Theme.S(this, 11);
            int right = Theme.S(this, 11);
            box.SetBounds(left, (Height - box.PreferredHeight) / 2 + 1, Math.Max(10, Width - left - right), box.PreferredHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, ReadOnly ? Color.FromArgb(249, 250, 251) : Color.White, r, radius * s);
            Color border = focused ? Theme.Primary : Theme.BorderStrong;
            Theme.DrawRound(g, border, r, radius * s, focused ? 1.4f : 1f);
        }
    }

    public class SearchBox : UserControl
    {
        private TextBox box;
        private bool focused;
        private string placeholder = "搜索文件";

        public event EventHandler SearchTextChanged;

        public SearchBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 30;
            Width = 210;
            box = new TextBox();
            box.BorderStyle = BorderStyle.None;
            box.Font = Theme.Font(9f, FontStyle.Regular);
            box.BackColor = Color.FromArgb(244, 246, 248);
            box.ForeColor = Theme.Text;
            box.TextChanged += delegate { if (SearchTextChanged != null) SearchTextChanged(this, EventArgs.Empty); Invalidate(); };
            box.Enter += delegate { focused = true; Invalidate(); };
            box.Leave += delegate { focused = false; Invalidate(); };
            box.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape)
                {
                    box.Text = "";
                    e.SuppressKeyPress = true;
                }
            };
            Controls.Add(box);
        }

        public string Placeholder
        {
            get { return placeholder; }
            set { placeholder = value; Invalidate(); }
        }

        public override string Text
        {
            get { return box.Text; }
            set { box.Text = value; }
        }

        public void Clear() { box.Text = ""; }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (box == null) return;
            int left = Theme.S(this, 30);
            box.SetBounds(left, (Height - box.PreferredHeight) / 2, Math.Max(10, Width - left - 10), box.PreferredHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, Color.FromArgb(244, 246, 248), r, 15 * s);
            if (focused) Theme.DrawRound(g, Theme.Primary, r, 15 * s, 1.3f);
            int icon = Theme.S(this, 13);
            VectorIcons.Draw(g, "search", new Rectangle(Theme.S(this, 10), (Height - icon) / 2, icon, icon),
                focused ? Theme.Primary : Theme.Muted, 1.8f);
            if (string.IsNullOrEmpty(box.Text))
            {
                Rectangle tr = new Rectangle(Theme.S(this, 30), 0, Width - Theme.S(this, 40), Height);
                TextRenderer.DrawText(g, placeholder, Theme.Font(8.8f, FontStyle.Regular), tr, Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }
}
