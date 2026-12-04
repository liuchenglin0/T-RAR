using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class ConvertDialog : BaseDialog
    {
        private string archivePath;
        private InputBox pathBox;
        private ComboBox formatBox;
        private InputBox passwordBox;
        private CheckBox showPwd;
        private bool updating;

        public ArchiveFormat TargetFormat;
        public string OutputPath;
        public string Password;

        public ConvertDialog(string archivePath, AppSettings settings)
            : base("压缩包转换", 580, 390)
        {
            this.archivePath = archivePath;
            Body.Padding = new Padding(24, 14, 24, 18);

            Label title = new Label();
            title.Text = "将 " + Path.GetFileName(archivePath) + " 转换为：";
            title.Font = Theme.Font(10.5f, FontStyle.Bold);
            title.ForeColor = Theme.Text;
            title.SetBounds(24, 10, 520, 26);
            Body.Controls.Add(title);

            Label lf = MakeLabel("目标格式", 24, 50);
            Body.Controls.Add(lf);
            formatBox = new ComboBox();
            formatBox.DropDownStyle = ComboBoxStyle.DropDownList;
            formatBox.FlatStyle = FlatStyle.Standard;
            formatBox.Font = Theme.Font(9f, FontStyle.Regular);
            formatBox.Items.AddRange(new object[] { "RAR", "ZIP", "7Z" });
            formatBox.SelectedIndex = 1;
            formatBox.SetBounds(24, 72, 140, 28);
            formatBox.SelectedIndexChanged += delegate { FormatChanged(); };
            Body.Controls.Add(formatBox);

            Label lp = MakeLabel("输出文件", 24, 116);
            Body.Controls.Add(lp);
            pathBox = new InputBox();
            pathBox.SetBounds(24, 138, 440, 34);
            Body.Controls.Add(pathBox);

            AppButton browse = new AppButton();
            browse.Text = "浏览...";
            browse.SetBounds(474, 138, 82, 34);
            browse.Click += delegate { Browse(); };
            Body.Controls.Add(browse);

            Label lpw = MakeLabel("密码（可选）", 24, 186);
            Body.Controls.Add(lpw);
            passwordBox = new InputBox();
            passwordBox.PasswordChar = '●';
            passwordBox.Placeholder = "为新的压缩包设置密码";
            passwordBox.SetBounds(24, 208, 250, 34);
            Body.Controls.Add(passwordBox);

            showPwd = new CheckBox();
            showPwd.Text = "显示";
            showPwd.Font = Theme.Font(8.5f, FontStyle.Regular);
            showPwd.ForeColor = Theme.SubText;
            showPwd.SetBounds(284, 215, 70, 22);
            showPwd.CheckedChanged += delegate { passwordBox.PasswordChar = showPwd.Checked ? '\0' : '●'; };
            Body.Controls.Add(showPwd);

            Label note = new Label();
            note.Text = "转换会先将压缩包解压到临时目录，再按目标格式重新压缩。\r\n原压缩包不会被修改；RAR 目标由 librar5.dll 压缩。";
            note.Font = Theme.Font(8.2f, FontStyle.Regular);
            note.ForeColor = Theme.Muted;
            note.SetBounds(24, 254, 520, 40);
            Body.Controls.Add(note);

            int by = 390 - 46 - 18 - 38;
            AppButton cancel = new AppButton();
            cancel.Text = "取消";
            cancel.SetBounds(464, by, 92, 38);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Body.Controls.Add(cancel);

            AppButton ok = new AppButton();
            ok.Text = "开始转换";
            ok.Primary = true;
            ok.SetBounds(352, by, 102, 38);
            ok.Click += delegate { Accept(); };
            Body.Controls.Add(ok);

            FormatChanged();
        }

        private Label MakeLabel(string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.Font(8.5f, FontStyle.Regular);
            l.ForeColor = Theme.SubText;
            l.BackColor = Color.White;
            l.SetBounds(x, y, 180, 22);
            return l;
        }

        private ArchiveFormat SelectedFormat
        {
            get
            {
                if (formatBox.SelectedIndex == 0) return ArchiveFormat.Rar;
                if (formatBox.SelectedIndex == 2) return ArchiveFormat.SevenZip;
                return ArchiveFormat.Zip;
            }
        }

        private void FormatChanged()
        {
            if (updating) return;
            updating = true;
            string ext = Formats.Extension(SelectedFormat);
            string current = pathBox.Text;
            if (string.IsNullOrEmpty(current))
            {
                string dir = Path.GetDirectoryName(archivePath);
                string name = Path.GetFileNameWithoutExtension(archivePath);
                pathBox.Text = Path.Combine(dir, name + ext);
            }
            else
            {
                string oldExt = Path.GetExtension(current).ToLowerInvariant();
                string[] known = new string[] { ".rar", ".zip", ".7z" };
                if (Array.IndexOf(known, oldExt) >= 0)
                {
                    pathBox.Text = current.Substring(0, current.Length - oldExt.Length) + ext;
                }
            }
            passwordBox.ReadOnly = false;
            updating = false;
        }

        private void Browse()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Title = "保存转换后的压缩包";
            dlg.FileName = pathBox.Text;
            switch (SelectedFormat)
            {
                case ArchiveFormat.Rar: dlg.Filter = "RAR 压缩包 (*.rar)|*.rar"; break;
                case ArchiveFormat.SevenZip: dlg.Filter = "7Z 压缩包 (*.7z)|*.7z"; break;
                default: dlg.Filter = "ZIP 压缩包 (*.zip)|*.zip"; break;
            }
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                updating = true;
                pathBox.Text = dlg.FileName;
                updating = false;
            }
        }

        private void Accept()
        {
            string output = pathBox.Text.Trim();
            if (string.IsNullOrEmpty(output))
            {
                AppMessageBox.Show(this, "请填写输出文件", "请选择转换后的压缩包保存位置。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            TargetFormat = SelectedFormat;
            OutputPath = output;
            Password = passwordBox.Text;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
