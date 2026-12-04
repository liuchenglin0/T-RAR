using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class AboutDialog : BaseDialog
    {
        public AboutDialog()
            : base("关于", 560, 380)
        {
            Body.Padding = new Padding(28, 18, 28, 18);

            Panel logo = new Panel();
            logo.SetBounds(28, 12, 64, 64);
            logo.Paint += delegate(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.SetHighQuality(g);
                Rectangle r = new Rectangle(0, 0, 64, 64);
                using (LinearGradientBrush b = new LinearGradientBrush(r, Theme.PrimaryHover, Theme.PrimaryDark, 90f))
                using (GraphicsPath p = Theme.RoundRect(r, 14)) g.FillPath(b, p);
                VectorIcons.Draw(g, "archive", new Rectangle(14, 14, 36, 36), Color.White, 1.9f);
            };
            Body.Controls.Add(logo);

            Label name = new Label();
            name.Text = "T-RAR";
            name.Font = Theme.Font(17f, FontStyle.Bold);
            name.ForeColor = Theme.Text;
            name.SetBounds(106, 14, 400, 32);
            Body.Controls.Add(name);

            Label ver = new Label();
            ver.Text = "版本 1.0.0  ·  Windows 桌面版";
            ver.Font = Theme.Font(8.8f, FontStyle.Regular);
            ver.ForeColor = Theme.SubText;
            ver.SetBounds(108, 48, 400, 20);
            Body.Controls.Add(ver);

            Panel line = new Panel();
            line.BackColor = Theme.Border;
            line.SetBounds(28, 92, 504, 1);
            Body.Controls.Add(line);

            Label desc = new Label();
            desc.Text = "一款由 JackyLau 出品的桌面压缩工具。支持 RAR、ZIP、7Z、TAR、GZ、BZ2、XZ 等格式的浏览、解压、创建与转换。";
            desc.Font = Theme.Font(9f, FontStyle.Regular);
            desc.ForeColor = Theme.Text;
            desc.SetBounds(28, 108, 504, 72);
            Body.Controls.Add(desc);

            Label copy = new Label();
            copy.Text = "© 2026 JackyLau 版权所有";
            copy.Font = Theme.Font(9.2f, FontStyle.Bold);
            copy.ForeColor = Theme.PrimaryDark;
            copy.SetBounds(28, 188, 504, 22);
            Body.Controls.Add(copy);

            int by = 380 - 46 - 18 - 36;
            AppButton ok = new AppButton();
            ok.Text = "确定";
            ok.Primary = true;
            ok.SetBounds(440, by, 92, 36);
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Body.Controls.Add(ok);

            AppButton copyInfo = new AppButton();
            copyInfo.Text = "复制版本信息";
            copyInfo.SetBounds(28, by, 116, 36);
            copyInfo.Click += delegate
            {
                try { Clipboard.SetText("T-RAR 1.0.0\r\n© 2026 JackyLau"); } catch { }
            };
            Body.Controls.Add(copyInfo);
        }
    }
}
