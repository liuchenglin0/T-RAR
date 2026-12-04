using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class ExtractDialog : BaseDialog
    {
        private InputBox destBox;
        private ComboBox overwriteBox;
        private InputBox passwordBox;
        private CheckBox showPwd;
        private CheckBox openBox;
        private string archivePath;
        private List<string> entries;
        private string password;

        public ExtractOptions Options;
        public bool OpenAfter;

        public ExtractDialog(string archivePath, List<string> entries, int selectedCount, string defaultDest, string password)
            : base("解压到", 580, 420)
        {
            this.archivePath = archivePath;
            this.entries = entries ?? new List<string>();
            this.password = password ?? "";
            Body.Padding = new Padding(24, 14, 24, 18);

            Label title = new Label();
            title.Text = Path.GetFileName(archivePath);
            title.Font = Theme.Font(11f, FontStyle.Bold);
            title.ForeColor = Theme.Text;
            title.SetBounds(24, 10, 520, 24);
            Body.Controls.Add(title);

            Label summary = new Label();
            summary.Text = selectedCount > 0 ? ("将解压选中的 " + selectedCount + " 个项目") : "将解压压缩包中的全部内容";
            summary.Font = Theme.Font(8.8f, FontStyle.Regular);
            summary.ForeColor = Theme.SubText;
            summary.SetBounds(24, 34, 520, 20);
            Body.Controls.Add(summary);

            Label ld = MakeLabel("解压到", 24, 66);
            Body.Controls.Add(ld);
            destBox = new InputBox();
            destBox.Text = defaultDest;
            destBox.SetBounds(24, 86, 420, 34);
            Body.Controls.Add(destBox);

            AppButton browse = new AppButton();
            browse.Text = "浏览...";
            browse.SetBounds(454, 86, 82, 34);
            browse.Click += delegate { BrowseDest(); };
            Body.Controls.Add(browse);

            Label lo = MakeLabel("同名文件", 24, 132);
            Body.Controls.Add(lo);
            overwriteBox = new ComboBox();
            overwriteBox.DropDownStyle = ComboBoxStyle.DropDownList;
            overwriteBox.FlatStyle = FlatStyle.Standard;
            overwriteBox.Font = Theme.Font(9f, FontStyle.Regular);
            overwriteBox.Items.AddRange(new object[] { "覆盖已有文件", "跳过已有文件", "自动重命名新文件" });
            overwriteBox.SelectedIndex = 0;
            overwriteBox.SetBounds(24, 152, 180, 28);
            Body.Controls.Add(overwriteBox);

            Label lp = MakeLabel("密码", 224, 132);
            Body.Controls.Add(lp);
            passwordBox = new InputBox();
            passwordBox.PasswordChar = '●';
            passwordBox.Text = this.password;
            passwordBox.Placeholder = "如压缩包已加密，请输入密码";
            passwordBox.SetBounds(224, 152, 240, 34);
            Body.Controls.Add(passwordBox);

            showPwd = new CheckBox();
            showPwd.Text = "显示";
            showPwd.Font = Theme.Font(8.5f, FontStyle.Regular);
            showPwd.ForeColor = Theme.SubText;
            showPwd.SetBounds(474, 159, 62, 22);
            showPwd.CheckedChanged += delegate { passwordBox.PasswordChar = showPwd.Checked ? '\0' : '●'; };
            Body.Controls.Add(showPwd);

            openBox = new CheckBox();
            openBox.Text = "解压完成后打开目标文件夹";
            openBox.Font = Theme.Font(8.8f, FontStyle.Regular);
            openBox.ForeColor = Theme.Text;
            openBox.Checked = true;
            openBox.SetBounds(24, 204, 300, 22);
            Body.Controls.Add(openBox);

            int by = 420 - 46 - 18 - 38;
            AppButton cancel = new AppButton();
            cancel.Text = "取消";
            cancel.SetBounds(464, by, 92, 38);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Body.Controls.Add(cancel);

            AppButton ok = new AppButton();
            ok.Text = "开始解压";
            ok.Primary = true;
            ok.SetBounds(362, by, 92, 38);
            ok.Click += delegate { Accept(); };
            Body.Controls.Add(ok);
        }

        private Label MakeLabel(string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.Font(8.5f, FontStyle.Regular);
            l.ForeColor = Theme.SubText;
            l.SetBounds(x, y, 160, 20);
            return l;
        }

        private void BrowseDest()
        {
            FolderBrowserDialog dlg = new FolderBrowserDialog();
            dlg.Description = "选择解压目标文件夹";
            dlg.ShowNewFolderButton = true;
            string current = destBox.Text;
            if (!string.IsNullOrEmpty(current) && Directory.Exists(current)) dlg.SelectedPath = current;
            if (dlg.ShowDialog(this) == DialogResult.OK) destBox.Text = dlg.SelectedPath;
        }

        private void Accept()
        {
            string dest = destBox.Text.Trim();
            if (string.IsNullOrEmpty(dest))
            {
                AppMessageBox.Show(this, "请填写目标文件夹", "请选择解压到的文件夹。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { if (!Directory.Exists(dest)) Directory.CreateDirectory(dest); }
            catch (Exception ex)
            {
                AppMessageBox.Show(this, "无法创建文件夹", ex.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Options = new ExtractOptions();
            Options.ArchivePath = archivePath;
            Options.Destination = dest;
            Options.Password = passwordBox.Text;
            Options.OverwriteMode = overwriteBox.SelectedIndex;
            Options.Entries.AddRange(entries);
            OpenAfter = openBox.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
