using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public static class WindowEffects
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        public static void EnableRoundedCorners(Form form)
        {
            try
            {
                int value = 2;
                DwmSetWindowAttribute(form.Handle, 33, ref value, sizeof(int));
            }
            catch { }
        }

        public static void DragMove(Form form)
        {
            ReleaseCapture();
            SendMessage(form.Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }
    }

    public class BaseDialog : Form
    {
        protected Panel Body;
        private WindowButton closeButton;
        private string dialogTitle;

        public BaseDialog(string title, int width, int height)
        {
            dialogTitle = title;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Color.White;
            ClientSize = new Size(width, height);
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;
            Font = Theme.UIFont;

            Body = new Panel();
            Body.Dock = DockStyle.Fill;
            Body.BackColor = Color.White;
            Body.Padding = new Padding(22, 16, 22, 18);
            Controls.Add(Body);
            Padding = new Padding(0, 46, 0, 0);

            closeButton = new WindowButton();
            closeButton.Icon = "close";
            closeButton.CloseButton = true;
            closeButton.Size = new Size(44, 42);
            closeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            closeButton.Location = new Point(ClientSize.Width - 44, 0);
            closeButton.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(closeButton);
            closeButton.BringToFront();

            MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && e.Y < 46) WindowEffects.DragMove(this);
            };
            Paint += BaseDialog_Paint;
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            };
        }

        private bool dpiScaled;

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!dpiScaled)
            {
                dpiScaled = true;
                float f = DeviceDpi / 96f;
                if (f > 1.01f)
                {
                    SuspendLayout();
                    Scale(new SizeF(f, f));
                    ResumeLayout(true);
                }
            }
            WindowEffects.EnableRoundedCorners(this);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle = cp.ClassStyle | 0x20000;
                return cp;
            }
        }

        protected string DialogTitle
        {
            get { return dialogTitle; }
            set { dialogTitle = value; Invalidate(); }
        }

        private void BaseDialog_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            using (Pen pen = new Pen(Theme.Border, 1)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            using (Font f = Theme.Font(10.5f, FontStyle.Bold))
            {
                Rectangle tr = new Rectangle(22, 0, Width - 80, 46);
                TextRenderer.DrawText(g, dialogTitle, f, tr, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (closeButton != null) closeButton.Location = new Point(ClientSize.Width - closeButton.Width, 0);
        }
    }

    public class AppMessageBox : BaseDialog
    {

        private AppMessageBox(string title, string message, MessageBoxButtons buttons, MessageBoxIcon icon)
            : base(title, 460, 250)
        {
            Body.Padding = new Padding(24, 20, 24, 18);
            int textLeft = 74;
            int lines = 1;
            foreach (char c in message) if (c == '\n') lines++;
            int textHeight = Math.Min(120, Math.Max(48, lines * 22 + 12));
            Label lbl = new Label();
            lbl.Text = message;
            lbl.Font = Theme.Font(9.5f, FontStyle.Regular);
            lbl.ForeColor = Theme.Text;
            lbl.AutoSize = false;
            lbl.SetBounds(textLeft, 18, 460 - textLeft - 30, textHeight);
            Body.Controls.Add(lbl);

            Panel iconPanel = new Panel();
            iconPanel.SetBounds(24, 18, 38, 38);
            iconPanel.Paint += delegate(object sender, PaintEventArgs e) { DrawIcon(e.Graphics, icon); };
            Body.Controls.Add(iconPanel);

            int buttonY = 250 - 46 - 58;
            int bw = 92, bh = 36;
            if (buttons == MessageBoxButtons.OK)
            {
                AppButton ok = MakeButton("确定", true);
                ok.SetBounds(460 - 24 - bw, buttonY, bw, bh);
                ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
                Body.Controls.Add(ok);
                AcceptButton = null;
            }
            else if (buttons == MessageBoxButtons.OKCancel)
            {
                AppButton cancel = MakeButton("取消", false);
                cancel.SetBounds(460 - 24 - bw, buttonY, bw, bh);
                cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
                Body.Controls.Add(cancel);
                AppButton ok = MakeButton("确定", true);
                ok.SetBounds(460 - 24 - bw * 2 - 10, buttonY, bw, bh);
                ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
                Body.Controls.Add(ok);
            }
            else
            {
                AppButton no = MakeButton("否", false);
                no.SetBounds(460 - 24 - bw, buttonY, bw, bh);
                no.Click += delegate { DialogResult = DialogResult.No; Close(); };
                Body.Controls.Add(no);
                AppButton yes = MakeButton("是", true);
                yes.SetBounds(460 - 24 - bw * 2 - 10, buttonY, bw, bh);
                yes.Click += delegate { DialogResult = DialogResult.Yes; Close(); };
                Body.Controls.Add(yes);
            }
        }

        private AppButton MakeButton(string text, bool primary)
        {
            AppButton b = new AppButton();
            b.Text = text;
            b.Primary = primary;
            b.Size = new Size(92, 36);
            return b;
        }

        private void DrawIcon(Graphics g, MessageBoxIcon icon)
        {
            Theme.SetHighQuality(g);
            Color c = Theme.Primary;
            string glyph = "i";
            if (icon == MessageBoxIcon.Warning) { c = Theme.Warning; glyph = "!"; }
            else if (icon == MessageBoxIcon.Error) { c = Theme.Danger; glyph = "!"; }
            else if (icon == MessageBoxIcon.Question) { c = Color.FromArgb(59, 130, 246); glyph = "?"; }
            using (SolidBrush b = new SolidBrush(Color.FromArgb(30, c))) g.FillEllipse(b, 0, 0, 38, 38);
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, 4, 4, 30, 30);
            using (Font f = new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                TextRenderer.DrawText(g, glyph, f, new Rectangle(4, 4, 30, 30), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        public static DialogResult Show(IWin32Window owner, string message)
        {
            return Show(owner, "提示", message, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static DialogResult Show(IWin32Window owner, string title, string message, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            using (AppMessageBox box = new AppMessageBox(title, message, buttons, icon))
            {
                return box.ShowDialog(owner);
            }
        }
    }

    public class ProgressBarEx : Control
    {
        private int value;
        private bool marquee;
        private int marqueePos;
        private Timer timer;

        public ProgressBarEx()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 10;
            timer = new Timer();
            timer.Interval = 30;
            timer.Tick += delegate
            {
                marqueePos += 3;
                if (marqueePos > Width + 80) marqueePos = -80;
                Invalidate();
            };
            timer.Start();
        }

        public int Value
        {
            get { return value; }
            set { this.value = Math.Max(0, Math.Min(100, value)); Invalidate(); }
        }

        public bool Marquee
        {
            get { return marquee; }
            set { marquee = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(this, 1);
            Rectangle r = new Rectangle(0, 0, Width, Height);
            Theme.FillRound(g, Color.FromArgb(233, 237, 242), r, Height / 2);
            if (marquee)
            {
                int w = Math.Max(40 * s, Width / 4);
                int x = marqueePos;
                Rectangle mr = new Rectangle(x, 0, w, Height);
                using (GraphicsPath p = Theme.RoundRect(mr, Height / 2))
                using (LinearGradientBrush b = new LinearGradientBrush(mr, Color.FromArgb(120, Theme.Primary), Theme.Primary, 0f))
                {
                    g.FillPath(b, p);
                }
            }
            else if (value > 0)
            {
                int w = Math.Max(Height, (int)(Width * (value / 100.0)));
                Rectangle fr = new Rectangle(0, 0, w, Height);
                using (GraphicsPath p = Theme.RoundRect(fr, Height / 2))
                using (LinearGradientBrush b = new LinearGradientBrush(fr, Theme.PrimaryHover, Theme.PrimaryDark, 0f))
                {
                    g.FillPath(b, p);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && timer != null) timer.Dispose();
            base.Dispose(disposing);
        }
    }

    public class ProgressDialog : BaseDialog
    {
        public Func<Action<int>, Action<string>, Func<bool>, OperationResult> Work;
        public OperationResult Result;
        public Exception Error;
        private ProgressBarEx bar;
        private Label statusLabel;
        private Label detailLabel;
        private Label percentLabel;
        private AppButton cancelButton;
        private volatile bool cancelRequested;
        private volatile bool running;
        private bool closing;

        public ProgressDialog(string title, string initialStatus)
            : base(title, 470, 236)
        {
            Body.Padding = new Padding(26, 18, 26, 18);
            statusLabel = new Label();
            statusLabel.Text = initialStatus;
            statusLabel.Font = Theme.Font(10f, FontStyle.Bold);
            statusLabel.ForeColor = Theme.Text;
            statusLabel.AutoSize = false;
            statusLabel.SetBounds(26, 16, 410, 24);
            Body.Controls.Add(statusLabel);

            detailLabel = new Label();
            detailLabel.Text = "正在准备...";
            detailLabel.Font = Theme.Font(8.5f, FontStyle.Regular);
            detailLabel.ForeColor = Theme.SubText;
            detailLabel.AutoSize = false;
            detailLabel.SetBounds(26, 44, 410, 20);
            Body.Controls.Add(detailLabel);

            bar = new ProgressBarEx();
            bar.SetBounds(26, 78, 410, 10);
            Body.Controls.Add(bar);

            percentLabel = new Label();
            percentLabel.Text = "0%";
            percentLabel.Font = Theme.Font(8.5f, FontStyle.Regular);
            percentLabel.ForeColor = Theme.SubText;
            percentLabel.TextAlign = ContentAlignment.MiddleRight;
            percentLabel.SetBounds(346, 94, 90, 18);
            Body.Controls.Add(percentLabel);

            cancelButton = new AppButton();
            cancelButton.Text = "取消";
            cancelButton.Size = new Size(92, 36);
            cancelButton.SetBounds(470 - 26 - 92, 236 - 46 - 18 - 36 - 8, 92, 36);
            cancelButton.Click += delegate
            {
                if (!running) return;
                cancelRequested = true;
                cancelButton.Enabled = false;
                cancelButton.Text = "正在取消";
                detailLabel.Text = "正在等待当前文件处理结束...";
            };
            Body.Controls.Add(cancelButton);

            Shown += delegate { StartWork(); };
        }

        private void StartWork()
        {
            if (Work == null) { Close(); return; }
            running = true;
            bar.Marquee = true;
            System.Threading.Thread t = new System.Threading.Thread(delegate()
            {
                try
                {
                    Result = Work(
                        delegate(int p)
                        {
                            SafeInvoke(delegate
                            {
                                bar.Marquee = false;
                                bar.Value = p;
                                percentLabel.Text = p + "%";
                            });
                        },
                        delegate(string s)
                        {
                            SafeInvoke(delegate { detailLabel.Text = s; });
                        },
                        delegate { return cancelRequested; });
                }
                catch (Exception ex)
                {
                    Error = ex;
                }
                SafeInvoke(delegate { Finish(); });
            });
            t.IsBackground = true;
            t.Start();
        }

        private void SafeInvoke(Action action)
        {
            if (IsDisposed) return;
            try
            {
                if (InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch { }
        }

        private void Finish()
        {
            running = false;
            closing = true;
            if (Error != null) DialogResult = DialogResult.Abort;
            else DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (running && !closing)
            {
                cancelRequested = true;
                cancelButton.Enabled = false;
                cancelButton.Text = "正在取消";
                detailLabel.Text = "正在等待当前文件处理结束...";
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }
    }

    public class PasswordDialog : BaseDialog
    {
        private InputBox input;
        private Label error;
        private string password;

        public PasswordDialog(string archiveName, bool wrong)
            : base("输入密码", 430, 300)
        {
            Body.Padding = new Padding(24, 16, 24, 18);
            Label msg = new Label();
            msg.Text = "压缩包已加密，请输入密码：";
            msg.Font = Theme.Font(9.5f, FontStyle.Regular);
            msg.ForeColor = Theme.Text;
            msg.SetBounds(24, 14, 380, 24);
            Body.Controls.Add(msg);

            Label name = new Label();
            name.Text = archiveName;
            name.Font = Theme.Font(8.5f, FontStyle.Regular);
            name.ForeColor = Theme.SubText;
            name.SetBounds(24, 38, 380, 20);
            Body.Controls.Add(name);

            input = new InputBox();
            input.PasswordChar = '●';
            input.Placeholder = "请输入密码";
            input.SetBounds(24, 68, 380, 34);
            Body.Controls.Add(input);

            error = new Label();
            error.Text = wrong ? "密码错误，请重新输入。" : "";
            error.Font = Theme.Font(8.5f, FontStyle.Regular);
            error.ForeColor = Theme.Danger;
            error.SetBounds(24, 106, 380, 18);
            Body.Controls.Add(error);

            CheckBox show = new CheckBox();
            show.Text = "显示密码";
            show.Font = Theme.Font(8.5f, FontStyle.Regular);
            show.ForeColor = Theme.SubText;
            show.SetBounds(24, 128, 100, 22);
            show.CheckedChanged += delegate { input.PasswordChar = show.Checked ? '\0' : '●'; };
            Body.Controls.Add(show);

            AppButton cancel = new AppButton();
            cancel.Text = "取消";
            cancel.Size = new Size(92, 36);
            cancel.SetBounds(430 - 24 - 92, 300 - 46 - 18 - 36 - 6, 92, 36);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Body.Controls.Add(cancel);

            AppButton ok = new AppButton();
            ok.Text = "确定";
            ok.Primary = true;
            ok.Size = new Size(92, 36);
            ok.SetBounds(430 - 24 - 92 * 2 - 10, 300 - 46 - 18 - 36 - 6, 92, 36);
            ok.Click += delegate
            {
                if (string.IsNullOrEmpty(input.Text))
                {
                    error.Text = "密码不能为空。";
                    input.Focus();
                    return;
                }
                password = input.Text;
                DialogResult = DialogResult.OK;
                Close();
            };
            Body.Controls.Add(ok);
            Shown += delegate { input.Focus(); input.InnerTextBox.Focus(); };
            AcceptButton = null;
            input.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { ok.PerformClick(); e.SuppressKeyPress = true; }
            };
        }

        public string Password { get { return password; } }
    }
}
