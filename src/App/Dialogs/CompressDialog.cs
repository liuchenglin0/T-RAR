using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class CompressDialog : BaseDialog
    {
        private ArchiveEngine engine;
        private AppSettings settings;
        private bool addMode;
        private List<string> inputs = new List<string>();
        private string existingPassword;
        private bool autoName = true;
        private bool suppressNameEvent;
        private string defaultName;

        private InputBox nameBox;
        private ComboBox formatBox;
        private ComboBox levelBox;
        private ComboBox volumeBox;
        private ComboBox recoveryBox;
        private InputBox passwordBox;
        private InputBox commentBox;
        private CheckBox showPwd;
        private CheckBox encNames;
        private CheckBox solidBox;
        private ListView fileList;
        private Label summary;
        private AppButton addFileButton;
        private AppButton addFolderButton;
        private AppButton removeButton;

        public string CreatedArchive;
        public OperationResult Result;

        private static readonly long[] VolumeSizes = new long[]
        {
            0, 1L * 1024 * 1024, 10L * 1024 * 1024, 50L * 1024 * 1024,
            100L * 1024 * 1024, 650L * 1024 * 1024, 1024L * 1024 * 1024, 2L * 1024 * 1024 * 1024
        };

        public CompressDialog(ArchiveEngine engine, AppSettings settings, bool addMode, string archivePath,
            List<string> initialInputs, string password)
            : base(addMode ? "添加到压缩包" : "新建压缩包", 820, 660)
        {
            this.engine = engine;
            this.settings = settings;
            this.addMode = addMode;
            this.existingPassword = password ?? "";
            Body.Padding = new Padding(22, 10, 22, 18);

            Label l1 = MakeLabel("压缩包名称", 22, 2, 130);
            Body.Controls.Add(l1);
            nameBox = new InputBox();
            nameBox.SetBounds(22, 22, 520, 34);
            nameBox.Placeholder = @"例如 D:\文档\项目资料.rar";
            Body.Controls.Add(nameBox);
            nameBox.TextChanged += delegate
            {
                if (!suppressNameEvent) autoName = false;
            };

            AppButton browse = new AppButton();
            browse.Text = "浏览...";
            browse.SetBounds(552, 22, 76, 34);
            browse.Click += delegate { BrowseArchive(); };
            Body.Controls.Add(browse);

            Label lf = MakeLabel("格式", 656, 2, 80);
            Body.Controls.Add(lf);
            formatBox = MakeCombo(656, 22, 118);
            formatBox.Items.AddRange(new object[] { "RAR（默认）", "ZIP", "7Z", "TAR", "GZ", "BZ2", "XZ" });
            formatBox.SelectedIndexChanged += delegate { FormatChanged(); };
            Body.Controls.Add(formatBox);

            Label ll = MakeLabel("压缩级别", 22, 68, 130);
            Body.Controls.Add(ll);
            levelBox = MakeCombo(22, 94, 132);
            levelBox.Items.AddRange(new object[] { "存储（不压缩）", "最快", "较快", "标准", "较好", "最好" });
            Body.Controls.Add(levelBox);

            Label lv = MakeLabel("分卷大小", 170, 68, 150);
            Body.Controls.Add(lv);
            volumeBox = MakeCombo(170, 94, 140);
            volumeBox.Items.AddRange(new object[] { "不分卷", "1 MB", "10 MB", "50 MB", "100 MB", "650 MB", "1 GB", "2 GB" });
            Body.Controls.Add(volumeBox);

            Label lr = MakeLabel("恢复记录", 326, 68, 110);
            Body.Controls.Add(lr);
            recoveryBox = MakeCombo(326, 94, 100);
            recoveryBox.Items.AddRange(new object[] { "关闭", "3%", "5%", "10%" });
            Body.Controls.Add(recoveryBox);

            solidBox = MakeCheck("固实压缩", 442, 97, 94);
            Body.Controls.Add(solidBox);

            encNames = MakeCheck("加密文件名", 540, 97, 120);
            Body.Controls.Add(encNames);

            Label lp = MakeLabel("密码", 22, 136, 130);
            Body.Controls.Add(lp);
            passwordBox = new InputBox();
            passwordBox.PasswordChar = '●';
            passwordBox.Placeholder = "可选，设置解压密码";
            passwordBox.SetBounds(22, 158, 250, 34);
            Body.Controls.Add(passwordBox);

            showPwd = MakeCheck("显示", 280, 165, 80);
            showPwd.CheckedChanged += delegate { passwordBox.PasswordChar = showPwd.Checked ? '\0' : '●'; };
            Body.Controls.Add(showPwd);

            Label lc = MakeLabel("注释", 352, 136, 110);
            Body.Controls.Add(lc);
            commentBox = new InputBox();
            commentBox.Placeholder = "可选，仅 RAR 格式支持";
            commentBox.SetBounds(352, 158, 402, 34);
            Body.Controls.Add(commentBox);

            Label listLabel = MakeLabel("要压缩的文件和文件夹", 22, 204, 260);
            listLabel.Font = Theme.Font(9f, FontStyle.Bold);
            Body.Controls.Add(listLabel);

            addFileButton = new AppButton();
            addFileButton.Text = "添加文件";
            addFileButton.SetBounds(500, 200, 86, 30);
            addFileButton.Click += delegate { AddFiles(); };
            Body.Controls.Add(addFileButton);

            addFolderButton = new AppButton();
            addFolderButton.Text = "添加文件夹";
            addFolderButton.SetBounds(592, 200, 98, 30);
            addFolderButton.Click += delegate { AddFolder(); };
            Body.Controls.Add(addFolderButton);

            removeButton = new AppButton();
            removeButton.Text = "移除";
            removeButton.SetBounds(696, 200, 58, 30);
            removeButton.Click += delegate { RemoveSelected(); };
            Body.Controls.Add(removeButton);

            fileList = new ListView();
            fileList.View = View.Details;
            fileList.FullRowSelect = true;
            fileList.HideSelection = false;
            fileList.MultiSelect = true;
            fileList.BorderStyle = BorderStyle.FixedSingle;
            fileList.Font = Theme.Font(8.8f, FontStyle.Regular);
            fileList.BackColor = Color.White;
            fileList.Columns.Add("名称", 300);
            fileList.Columns.Add("大小", 80, HorizontalAlignment.Right);
            fileList.Columns.Add("位置", 350);
            fileList.SetBounds(22, 234, 754, 280);
            Body.Controls.Add(fileList);

            summary = new Label();
            summary.Font = Theme.Font(8.5f, FontStyle.Regular);
            summary.ForeColor = Theme.SubText;
            summary.SetBounds(22, 523, 620, 20);
            Body.Controls.Add(summary);

            int by = 660 - 46 - 18 - 38;
            AppButton cancel = new AppButton();
            cancel.Text = "取消";
            cancel.SetBounds(684, by, 92, 38);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Body.Controls.Add(cancel);

            AppButton ok = new AppButton();
            ok.Text = "立即压缩";
            ok.Primary = true;
            ok.SetBounds(574, by, 100, 38);
            ok.Click += delegate { StartCompress(); };
            Body.Controls.Add(ok);

            string ext = ".rar";
            int fmt = 0;
            if (addMode)
            {
                ArchiveFormat f = Formats.FromExtension(archivePath);
                fmt = FormatIndex(f);
                ext = Formats.Extension(f);
                nameBox.Text = archivePath;
                nameBox.ReadOnly = true;
                formatBox.SelectedIndex = fmt;
                formatBox.Enabled = false;
                levelBox.SelectedIndex = settings.Level;
                volumeBox.SelectedIndex = 0;
                recoveryBox.SelectedIndex = 0;
                passwordBox.Text = existingPassword;
                if (!string.IsNullOrEmpty(existingPassword)) encNames.Checked = false;
                if (initialInputs != null)
                {
                    foreach (string s in initialInputs) AddInput(s, false);
                }
                autoName = false;
            }
            else
            {
                formatBox.SelectedIndex = FormatIndex(ParseFormat(settings.DefaultFormat));
                levelBox.SelectedIndex = Math.Max(0, Math.Min(5, settings.Level));
                volumeBox.SelectedIndex = 0;
                recoveryBox.SelectedIndex = 0;
                string dir = settings.LastOpenDir;
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) dir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                defaultName = Path.Combine(dir, "新建压缩包" + ext);
                suppressNameEvent = true;
                nameBox.Text = defaultName;
                suppressNameEvent = false;
                autoName = true;
                if (initialInputs != null)
                {
                    foreach (string s in initialInputs) AddInput(s, true);
                }
            }
            try { nameBox.InnerTextBox.SelectionStart = 0; nameBox.InnerTextBox.SelectionLength = 0; } catch { }
            FormatChanged();
            UpdateSummary();
            RefreshList();
            try { nameBox.InnerTextBox.SelectionStart = 0; nameBox.InnerTextBox.SelectionLength = 0; } catch { }
        }

        private Label MakeLabel(string text, int x, int y)
        {
            return MakeLabel(text, x, y, 130);
        }

        private Label MakeLabel(string text, int x, int y, int width)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.Font(8.5f, FontStyle.Regular);
            l.ForeColor = Theme.SubText;
            l.BackColor = Color.White;
            l.SetBounds(x, y, width, 24);
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        private ComboBox MakeCombo(int x, int y, int w)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.FlatStyle = FlatStyle.Standard;
            c.Font = Theme.Font(9f, FontStyle.Regular);
            c.BackColor = Color.White;
            c.SetBounds(x, y, w, 28);
            return c;
        }

        private CheckBox MakeCheck(string text, int x, int y, int w)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.Font = Theme.Font(8.8f, FontStyle.Regular);
            c.ForeColor = Theme.Text;
            c.SetBounds(x, y, w, 22);
            return c;
        }

        private static ArchiveFormat ParseFormat(string s)
        {
            if (string.IsNullOrEmpty(s)) return ArchiveFormat.Rar;
            switch (s.ToLowerInvariant())
            {
                case "rar": return ArchiveFormat.Rar;
                case "zip": return ArchiveFormat.Zip;
                case "7z": return ArchiveFormat.SevenZip;
                case "tar": return ArchiveFormat.Tar;
                case "gz": return ArchiveFormat.GZip;
                case "bz2": return ArchiveFormat.BZip2;
                case "xz": return ArchiveFormat.Xz;
                default: return ArchiveFormat.Rar;
            }
        }

        private static int FormatIndex(ArchiveFormat f)
        {
            switch (f)
            {
                case ArchiveFormat.Zip: return 1;
                case ArchiveFormat.SevenZip: return 2;
                case ArchiveFormat.Tar: return 3;
                case ArchiveFormat.GZip: return 4;
                case ArchiveFormat.BZip2: return 5;
                case ArchiveFormat.Xz: return 6;
                default: return 0;
            }
        }

        private ArchiveFormat SelectedFormat
        {
            get
            {
                switch (formatBox.SelectedIndex)
                {
                    case 1: return ArchiveFormat.Zip;
                    case 2: return ArchiveFormat.SevenZip;
                    case 3: return ArchiveFormat.Tar;
                    case 4: return ArchiveFormat.GZip;
                    case 5: return ArchiveFormat.BZip2;
                    case 6: return ArchiveFormat.Xz;
                    default: return ArchiveFormat.Rar;
                }
            }
        }

        private void FormatChanged()
        {
            ArchiveFormat f = SelectedFormat;
            string ext = Formats.Extension(f);
            if (!addMode && autoName && !string.IsNullOrEmpty(nameBox.Text))
            {
                string cur = nameBox.Text;
                string oldExt = Path.GetExtension(cur).ToLowerInvariant();
                string[] known = new string[] { ".rar", ".zip", ".7z", ".tar", ".gz", ".bz2", ".xz" };
                if (Array.IndexOf(known, oldExt) >= 0)
                {
                    suppressNameEvent = true;
                    nameBox.Text = cur.Substring(0, cur.Length - oldExt.Length) + ext;
                    suppressNameEvent = false;
                }
            }
            bool rar = f == ArchiveFormat.Rar;
            bool seven = f == ArchiveFormat.SevenZip;
            bool rarNative = rar && engine != null && engine.HasRarNative;
            levelBox.Enabled = !rar || rarNative;
            if (rar && !rarNative) levelBox.SelectedIndex = 0;
            recoveryBox.Enabled = rarNative;
            if (!rarNative) recoveryBox.SelectedIndex = 0;
            commentBox.ReadOnly = !rarNative;
            if (!rarNative) commentBox.Text = "";
            encNames.Enabled = seven || rarNative;
            if (!seven && !rarNative) encNames.Checked = false;
            solidBox.Enabled = seven || rarNative;
            if (!seven && !rarNative) solidBox.Checked = false;
            volumeBox.Enabled = rarNative || (!rar && f != ArchiveFormat.Tar && !Formats.IsSingleStream(f));
            if (!volumeBox.Enabled) volumeBox.SelectedIndex = 0;
            passwordBox.ReadOnly = (rar && !rarNative) || f == ArchiveFormat.Tar;
            if ((rar && !rarNative) || f == ArchiveFormat.Tar) { passwordBox.Text = ""; encNames.Checked = false; }
            if (Formats.IsSingleStream(f))
            {
                volumeBox.SelectedIndex = 0;
                encNames.Checked = false;
            }
        }

        private void BrowseArchive()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Title = addMode ? "选择压缩包" : "保存压缩包";
            dlg.OverwritePrompt = false;
            ArchiveFormat f = SelectedFormat;
            switch (f)
            {
                case ArchiveFormat.Rar: dlg.Filter = "RAR 压缩包 (*.rar)|*.rar"; break;
                case ArchiveFormat.Zip: dlg.Filter = "ZIP 压缩包 (*.zip)|*.zip"; break;
                case ArchiveFormat.SevenZip: dlg.Filter = "7Z 压缩包 (*.7z)|*.7z"; break;
                case ArchiveFormat.Tar: dlg.Filter = "TAR 归档 (*.tar)|*.tar"; break;
                case ArchiveFormat.GZip: dlg.Filter = "GZip 压缩文件 (*.gz)|*.gz"; break;
                case ArchiveFormat.BZip2: dlg.Filter = "BZip2 压缩文件 (*.bz2)|*.bz2"; break;
                case ArchiveFormat.Xz: dlg.Filter = "XZ 压缩文件 (*.xz)|*.xz"; break;
            }
            dlg.FileName = nameBox.Text;
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                autoName = false;
                nameBox.Text = dlg.FileName;
            }
        }

        private void AddFiles()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "选择要压缩的文件";
            dlg.Multiselect = true;
            dlg.Filter = "所有文件 (*.*)|*.*";
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                foreach (string f in dlg.FileNames) AddInput(f, true);
                RefreshList();
            }
        }

        private void AddFolder()
        {
            FolderBrowserDialog dlg = new FolderBrowserDialog();
            dlg.Description = "选择要压缩的文件夹";
            dlg.ShowNewFolderButton = false;
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                AddInput(dlg.SelectedPath, true);
                RefreshList();
            }
        }

        private void RemoveSelected()
        {
            List<string> remove = new List<string>();
            foreach (ListViewItem it in fileList.SelectedItems)
            {
                if (it.Tag is string) remove.Add((string)it.Tag);
            }
            foreach (string r in remove) inputs.Remove(r);
            RefreshList();
        }

        private void AddInput(string path, bool updateName)
        {
            if (string.IsNullOrEmpty(path)) return;
            string full;
            try { full = Path.GetFullPath(path); } catch { return; }
            if (!File.Exists(full) && !Directory.Exists(full)) return;
            foreach (string s in inputs)
            {
                if (string.Equals(s, full, StringComparison.OrdinalIgnoreCase)) return;
            }
            inputs.Add(full);
            if (updateName && !addMode && autoName)
            {
                string baseName;
                if (Directory.Exists(full)) baseName = new DirectoryInfo(full).Name;
                else baseName = Path.GetFileNameWithoutExtension(full);
                if (string.IsNullOrEmpty(baseName)) baseName = "新建压缩包";
                string dir = Path.GetDirectoryName(full);
                if (string.IsNullOrEmpty(dir)) dir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                suppressNameEvent = true;
                nameBox.Text = Path.Combine(dir, baseName + Formats.Extension(SelectedFormat));
                suppressNameEvent = false;
            }
        }

        private void RefreshList()
        {
            fileList.BeginUpdate();
            fileList.Items.Clear();
            foreach (string path in inputs)
            {
                bool dir = Directory.Exists(path);
                ListViewItem it = new ListViewItem(dir ? Path.GetFileName(path.TrimEnd('\\')) : Path.GetFileName(path));
                it.SubItems.Add(dir ? "文件夹" : Theme.FormatSize(new FileInfo(path).Length));
                string parent = Path.GetDirectoryName(path);
                it.SubItems.Add(parent ?? "");
                it.Tag = path;
                fileList.Items.Add(it);
            }
            fileList.EndUpdate();
            UpdateSummary();
        }

        private void UpdateSummary()
        {
            long total = 0;
            int files = 0;
            foreach (string p in inputs)
            {
                try
                {
                    if (File.Exists(p)) { total += new FileInfo(p).Length; files++; }
                    else if (Directory.Exists(p)) { files++; }
                }
                catch { }
            }
            string suffix = "";
            if (SelectedFormat == ArchiveFormat.Rar)
                suffix = (engine != null && engine.HasRarNative)
                    ? "  ·  RAR5 原生压缩（librar5.dll）"
                    : "  ·  RAR5 存储模式（未找到 librar5.dll）";
            else if (addMode) suffix = "（将追加到压缩包）";
            summary.Text = "共 " + inputs.Count + " 个项目，约 " + Theme.FormatSize(total) + suffix;
        }

        private CompressOptions BuildOptions()
        {
            ArchiveFormat f = SelectedFormat;
            CompressOptions o = new CompressOptions();
            o.ArchivePath = nameBox.Text.Trim();
            o.Format = f;
            o.Level = (f == ArchiveFormat.Rar && (engine == null || !engine.HasRarNative)) ? 0 : levelBox.SelectedIndex;
            o.Inputs.AddRange(inputs);
            o.Password = passwordBox.Text;
            o.EncryptNames = encNames.Checked;
            o.Solid = solidBox.Checked;
            o.Comment = commentBox.Text.Trim();
            o.RecoveryPercent = recoveryBox.SelectedIndex == 1 ? 3 : (recoveryBox.SelectedIndex == 2 ? 5 : (recoveryBox.SelectedIndex == 3 ? 10 : 0));
            o.VolumeSize = volumeBox.SelectedIndex >= 0 && volumeBox.SelectedIndex < VolumeSizes.Length ? VolumeSizes[volumeBox.SelectedIndex] : 0;
            o.AddMode = addMode;
            o.Overwrite = true;
            return o;
        }

        private bool ValidateInputs(CompressOptions o)
        {
            if (inputs.Count == 0)
            {
                AppMessageBox.Show(this, "请先添加文件", "请添加至少一个要压缩的文件或文件夹。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (string.IsNullOrEmpty(o.ArchivePath))
            {
                AppMessageBox.Show(this, "请填写压缩包名称", "请指定压缩包的保存路径。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                nameBox.Focus();
                return false;
            }
            if (o.Format == ArchiveFormat.Rar && (engine == null || !engine.HasRarNative))
            {
                AppMessageBox.Show(this, "RAR 引擎缺失", "未找到 librar5.dll，无法创建压缩 RAR。\n请重新安装 T-RAR 完整版，或改用 ZIP / 7Z 格式。", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            if (Formats.IsSingleStream(o.Format) && inputs.Count != 1)
            {
                AppMessageBox.Show(this, "格式限制", Formats.DisplayName(o.Format) + " 是单文件压缩格式，只能添加一个文件。\n如需压缩多个文件，请选择 RAR、ZIP、7Z 或 TAR。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (Formats.IsSingleStream(o.Format) && Directory.Exists(inputs[0]))
            {
                AppMessageBox.Show(this, "格式限制", Formats.DisplayName(o.Format) + " 不能直接压缩文件夹。\n请选择 RAR、ZIP、7Z 或 TAR 格式。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (o.Format == ArchiveFormat.Tar && !string.IsNullOrEmpty(o.Password))
            {
                AppMessageBox.Show(this, "格式限制", "TAR 格式不支持密码加密。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            string dir = Path.GetDirectoryName(o.ArchivePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                try { Directory.CreateDirectory(dir); }
                catch (Exception ex)
                {
                    AppMessageBox.Show(this, "无法创建目录", ex.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
            if (!addMode && File.Exists(o.ArchivePath))
            {
                if (AppMessageBox.Show(this, "压缩包已存在", "目标位置已存在同名文件：\n" + o.ArchivePath + "\n\n是否覆盖？", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return false;
            }
            return true;
        }

        private void StartCompress()
        {
            ArchiveFormat f = SelectedFormat;
            CompressOptions o = BuildOptions();
            if (!ValidateInputs(o)) return;

            ProgressDialog pd = new ProgressDialog("正在压缩", "正在创建 " + o.ArchivePath);
            pd.Work = delegate(Action<int> progress, Action<string> status, Func<bool> cancel)
            {
                return engine.Create(o, progress, status, cancel);
            };
            pd.ShowDialog(this);
            if (pd.Error != null)
            {
                HandleError(pd.Error);
                return;
            }
            if (pd.Result == null) return;
            if (pd.Result.Cancelled) return;
            if (!pd.Result.Success)
            {
                AppMessageBox.Show(this, "压缩失败", pd.Result.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            CreatedArchive = pd.Result.ProducedPath;
            Result = pd.Result;
            settings.Level = o.Level;
            settings.DefaultFormat = Formats.DisplayName(o.Format).ToLowerInvariant();
            settings.LastOpenDir = Path.GetDirectoryName(o.ArchivePath);
            settings.Save();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void HandleError(Exception ex)
        {
            EngineMissingException em = ex as EngineMissingException;
            if (em != null)
            {
                AppMessageBox.Show(this, "缺少压缩引擎", em.Message, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            ArchiveOperationException ae = ex as ArchiveOperationException;
            if (ae != null)
            {
                AppMessageBox.Show(this, "操作失败", ae.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            AppMessageBox.Show(this, "操作失败", ex.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
