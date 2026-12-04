using System;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class Md5Dialog : BaseDialog
    {
        private InputBox fileBox;
        private InputBox resultBox;
        private InputBox expectedBox;
        private Label status;
        private volatile string computed;

        public Md5Dialog(string initialFile)
            : base("MD5 验证", 640, 430)
        {
            Body.Padding = new Padding(26, 16, 26, 18);

            Label title = new Label();
            title.Text = "文件 MD5 校验";
            title.Font = Theme.Font(12f, FontStyle.Bold);
            title.ForeColor = Theme.Text;
            title.SetBounds(26, 12, 500, 28);
            Body.Controls.Add(title);

            Label lf = MakeLabel("文件");
            lf.SetBounds(26, 58, 80, 20);
            Body.Controls.Add(lf);
            fileBox = new InputBox();
            fileBox.Placeholder = "选择要计算 MD5 的文件";
            fileBox.SetBounds(26, 80, 470, 34);
            Body.Controls.Add(fileBox);
            AppButton browse = new AppButton();
            browse.Text = "浏览...";
            browse.SetBounds(506, 80, 82, 34);
            browse.Click += delegate { Browse(); };
            Body.Controls.Add(browse);

            AppButton calc = new AppButton();
            calc.Text = "计算 MD5";
            calc.Primary = true;
            calc.SetBounds(26, 132, 110, 34);
            calc.Click += delegate { Compute(); };
            Body.Controls.Add(calc);

            Label lr = MakeLabel("MD5 值");
            lr.SetBounds(26, 186, 100, 20);
            Body.Controls.Add(lr);
            resultBox = new InputBox();
            resultBox.ReadOnly = true;
            resultBox.Placeholder = "计算后显示 32 位 MD5";
            resultBox.SetBounds(26, 208, 360, 34);
            Body.Controls.Add(resultBox);

            AppButton copy = new AppButton();
            copy.Text = "复制";
            copy.SetBounds(396, 208, 70, 34);
            copy.Click += delegate { CopyResult(); };
            Body.Controls.Add(copy);

            Label le = MakeLabel("期望的 MD5（可选）");
            le.SetBounds(26, 260, 200, 20);
            Body.Controls.Add(le);
            expectedBox = new InputBox();
            expectedBox.Placeholder = "粘贴预期的 MD5，用于自动比对";
            expectedBox.SetBounds(26, 282, 440, 34);
            Body.Controls.Add(expectedBox);

            AppButton compare = new AppButton();
            compare.Text = "比对";
            compare.SetBounds(476, 282, 112, 34);
            compare.Click += delegate { Compare(); };
            Body.Controls.Add(compare);

            status = new Label();
            status.Text = "请选择文件并计算 MD5";
            status.Font = Theme.Font(9f, FontStyle.Bold);
            status.ForeColor = Theme.Muted;
            status.BackColor = Color.White;
            status.SetBounds(26, 330, 580, 24);
            Body.Controls.Add(status);

            int by = 430 - 46 - 18 - 38;
            AppButton close = new AppButton();
            close.Text = "关闭";
            close.SetBounds(526, by, 88, 38);
            close.Click += delegate { Close(); };
            Body.Controls.Add(close);

            if (!string.IsNullOrEmpty(initialFile)) fileBox.Text = initialFile;
        }

        private Label MakeLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.Font(8.8f, FontStyle.Regular);
            l.ForeColor = Theme.Text;
            l.BackColor = Color.White;
            return l;
        }

        private void Browse()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "选择要计算 MD5 的文件";
            dlg.Filter = "所有文件 (*.*)|*.*";
            if (dlg.ShowDialog(this) == DialogResult.OK) fileBox.Text = dlg.FileName;
        }

        private void Compute()
        {
            string path = fileBox.Text.Trim();
            if (!File.Exists(path))
            {
                AppMessageBox.Show(this, "文件不存在", "请选择有效的文件。", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            computed = null;
            resultBox.Text = "";
            status.Text = "正在计算...";
            status.ForeColor = Theme.Muted;
            ProgressDialog pd = new ProgressDialog("MD5 验证", "正在读取文件...");
            pd.Work = delegate(Action<int> progress, Action<string> statusText, Func<bool> cancel)
            {
                try
                {
                    computed = Md5Util.Compute(path, progress, statusText, cancel);
                    if (computed == null) return new OperationResult { Success = false, Cancelled = true, Message = "操作已取消" };
                    return new OperationResult { Success = true, Message = computed };
                }
                catch (Exception ex)
                {
                    return new OperationResult { Success = false, Message = ex.Message };
                }
            };
            pd.ShowDialog(this);
            if (pd.Error != null)
            {
                status.Text = "计算失败：" + pd.Error.Message;
                status.ForeColor = Theme.Danger;
                return;
            }
            if (pd.Result == null || pd.Result.Cancelled) { status.Text = "已取消"; return; }
            if (!pd.Result.Success)
            {
                status.Text = "计算失败：" + pd.Result.Message;
                status.ForeColor = Theme.Danger;
                return;
            }
            resultBox.Text = computed;
            status.Text = "MD5 计算完成";
            status.ForeColor = Theme.PrimaryDark;
            if (!string.IsNullOrEmpty(expectedBox.Text.Trim())) Compare();
        }

        private void Compare()
        {
            if (computed == null)
            {
                Compute();
                if (computed == null) return;
            }
            string expected = Normalize(expectedBox.Text);
            if (expected.Length == 0)
            {
                status.Text = "请输入期望的 MD5 后再比对";
                status.ForeColor = Theme.Muted;
                return;
            }
            if (expected.Length != 32)
            {
                status.Text = "MD5 应为 32 位十六进制字符";
                status.ForeColor = Theme.Danger;
                return;
            }
            if (string.Equals(expected, computed, StringComparison.OrdinalIgnoreCase))
            {
                status.Text = "✓ 一致：文件 MD5 与期望值相同";
                status.ForeColor = Theme.PrimaryDark;
            }
            else
            {
                status.Text = "✗ 不一致：文件 MD5 与期望值不同";
                status.ForeColor = Theme.Danger;
            }
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            StringBuilder sb = new StringBuilder();
            foreach (char c in value)
            {
                if (Uri.IsHexDigit(c)) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        private void CopyResult()
        {
            if (string.IsNullOrEmpty(resultBox.Text)) return;
            try { Clipboard.SetText(resultBox.Text); status.Text = "MD5 已复制到剪贴板"; status.ForeColor = Theme.PrimaryDark; } catch { }
        }
    }
}
