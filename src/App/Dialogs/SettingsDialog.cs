using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class SettingsDialog : BaseDialog
    {
        private AppSettings settings;
        private ArchiveEngine engine;
        private ComboBox formatBox;
        private ComboBox levelBox;
        private ComboBox overwriteBox;
        private CheckBox openBox;
        private CheckBox infoPanelBox;
        private InputBox sevenBox;
        private Label sevenStatus;
        private Label rarInfo;
        private Label assocStatus;
        private CheckBox classicMenuBox;

        public bool Changed;
        public ArchiveEngine NewEngine;

        public SettingsDialog(AppSettings settings, ArchiveEngine engine)
            : base("设置", 740, 740)
        {
            this.settings = settings;
            this.engine = engine;
            Body.Padding = new Padding(26, 12, 26, 18);

            AddSection("常规设置", 12);
            Label l1 = MakeLabel("默认压缩格式", 26, 52, 140);
            Body.Controls.Add(l1);
            formatBox = MakeCombo(26, 72, 140);
            formatBox.Items.AddRange(new object[] { "RAR（默认）", "ZIP", "7Z", "TAR" });
            formatBox.SelectedIndex = 0;
            Body.Controls.Add(formatBox);

            Label l2 = MakeLabel("默认压缩级别（ZIP/7Z）", 184, 52, 160);
            Body.Controls.Add(l2);
            levelBox = MakeCombo(184, 72, 140);
            levelBox.Items.AddRange(new object[] { "存储（不压缩）", "最快", "较快", "标准", "较好", "最好" });
            Body.Controls.Add(levelBox);

            Label l3 = MakeLabel("同名文件处理", 342, 52, 150);
            Body.Controls.Add(l3);
            overwriteBox = MakeCombo(342, 72, 170);
            overwriteBox.Items.AddRange(new object[] { "覆盖已有文件", "跳过已有文件", "自动重命名" });
            Body.Controls.Add(overwriteBox);

            openBox = MakeCheck("解压完成后自动打开目标文件夹", 26, 112, 300);
            Body.Controls.Add(openBox);
            infoPanelBox = MakeCheck("显示右侧压缩包信息面板", 342, 112, 260);
            Body.Controls.Add(infoPanelBox);

            AddSection("压缩引擎", 152);

            Label l7 = MakeLabel("7-Zip", 26, 190, 64);
            Body.Controls.Add(l7);
            sevenBox = new InputBox();
            sevenBox.ReadOnly = true;
            sevenBox.SetBounds(100, 186, 480, 34);
            Body.Controls.Add(sevenBox);
            AppButton b7 = new AppButton();
            b7.Text = "浏览...";
            b7.SetBounds(590, 186, 82, 34);
            b7.Click += delegate { BrowseEngine(); };
            Body.Controls.Add(b7);
            sevenStatus = MakeStatusLabel(100, 222);
            Body.Controls.Add(sevenStatus);

            Label lr = MakeLabel("RAR5", 26, 254, 64);
            Body.Controls.Add(lr);

            rarInfo = new Label();
            rarInfo.Text = "T-RAR 原生 RAR5 引擎（librar5.dll）\r\n支持压缩级别、密码、分卷、恢复记录、固实压缩；不需要 WinRAR。";
            rarInfo.Font = Theme.Font(8.3f, FontStyle.Regular);
            rarInfo.ForeColor = Theme.PrimaryDark;
            rarInfo.BackColor = Color.White;
            rarInfo.SetBounds(100, 252, 580, 44);
            Body.Controls.Add(rarInfo);

            Label note = new Label();
            note.Text = "RAR5 原生引擎生成标准 .rar，可被 WinRAR / 7-Zip 打开；压缩由 librar5.dll 完成。";
            note.Font = Theme.Font(8f, FontStyle.Regular);
            note.ForeColor = Theme.Muted;
            note.BackColor = Color.White;
            note.SetBounds(26, 312, 650, 20);
            Body.Controls.Add(note);

            AppButton auto = new AppButton();
            auto.Text = "重新检测 7-Zip";
            auto.SetBounds(26, 338, 118, 32);
            auto.Click += delegate { AutoDetect(); };
            Body.Controls.Add(auto);

            AddSection("数据与版权", 388);
            Label data = new Label();
            data.Text = (AppSettings.IsPortable ? "便携版：配置保存在程序目录的 data 文件夹。" : "安装版：配置保存在 %APPDATA%\\JackyLau\\T-RAR。") +
                        "\r\n© 2026 JackyLau 版权所有  ·  版本 1.0.0";
            data.Font = Theme.Font(8.2f, FontStyle.Regular);
            data.ForeColor = Theme.SubText;
            data.SetBounds(26, 424, 650, 42);
            Body.Controls.Add(data);

            AppButton openData = new AppButton();
            openData.Text = "打开配置目录";
            openData.SetBounds(26, 474, 118, 32);
            openData.Click += delegate
            {
                try
                {
                    if (!Directory.Exists(settings.ConfigDir)) Directory.CreateDirectory(settings.ConfigDir);
                    Process.Start("explorer.exe", settings.ConfigDir);
                }
                catch { }
            };
            Body.Controls.Add(openData);

            assocStatus = new Label();
            assocStatus.Font = Theme.Font(8.2f, FontStyle.Regular);
            assocStatus.ForeColor = Theme.SubText;
            assocStatus.BackColor = Color.White;
            assocStatus.SetBounds(26, 514, 650, 18);
            Body.Controls.Add(assocStatus);

            AppButton register = new AppButton();
            register.Text = "注册/修复图标与菜单";
            register.SetBounds(26, 538, 170, 34);
            register.Click += delegate { RegisterShell(); };
            Body.Controls.Add(register);

            AppButton remove = new AppButton();
            remove.Text = "移除";
            remove.SetBounds(206, 538, 78, 34);
            remove.Click += delegate { RemoveShell(); };
            Body.Controls.Add(remove);

            AppButton defaults = new AppButton();
            defaults.Text = "默认应用";
            defaults.SetBounds(296, 538, 96, 34);
            defaults.Click += delegate
            {
                try { Process.Start("ms-settings:defaultapps"); } catch { }
            };
            Body.Controls.Add(defaults);

            Label assocNote = new Label();
            assocNote.Text = "图标只有在 .rar/.zip 默认应用为 T-RAR 时显示";
            assocNote.Font = Theme.Font(7.6f, FontStyle.Regular);
            assocNote.ForeColor = Theme.Muted;
            assocNote.BackColor = Color.White;
            assocNote.SetBounds(402, 546, 310, 18);
            Body.Controls.Add(assocNote);

            classicMenuBox = MakeCheck("使用经典右键菜单（Windows 11 新菜单不支持 T-RAR 子菜单）", 26, 580, 650);
            Body.Controls.Add(classicMenuBox);
            if (Environment.OSVersion.Version.Build < 22000) classicMenuBox.Visible = false;

            Label classicNote = new Label();
            classicNote.Text = "启用后需重启资源管理器；会影响所有文件的右键菜单样式。";
            classicNote.Font = Theme.Font(7.8f, FontStyle.Regular);
            classicNote.ForeColor = Theme.Muted;
            classicNote.BackColor = Color.White;
            classicNote.SetBounds(46, 604, 650, 18);
            Body.Controls.Add(classicNote);
            if (Environment.OSVersion.Version.Build < 22000) classicNote.Visible = false;

            int by = 740 - 46 - 18 - 38;
            AppButton cancel = new AppButton();
            cancel.Text = "取消";
            cancel.SetBounds(624, by, 92, 38);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Body.Controls.Add(cancel);

            AppButton save = new AppButton();
            save.Text = "保存设置";
            save.Primary = true;
            save.SetBounds(514, by, 100, 38);
            save.Click += delegate { SaveSettings(); };
            Body.Controls.Add(save);

            LoadValues();
        }

        private void AddSection(string text, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.Font(10f, FontStyle.Bold);
            l.ForeColor = Theme.Text;
            l.SetBounds(26, y, 300, 24);
            Body.Controls.Add(l);
            Panel line = new Panel();
            line.BackColor = Theme.Border;
            line.SetBounds(26, y + 30, 662, 1);
            Body.Controls.Add(line);
        }

        private Label MakeLabel(string text, int x, int y)
        {
            return MakeLabel(text, x, y, 140);
        }

        private Label MakeLabel(string text, int x, int y, int width)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.Font(8.5f, FontStyle.Regular);
            l.ForeColor = Theme.SubText;
            l.BackColor = Color.White;
            l.SetBounds(x, y, width, 20);
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        private Label MakeStatusLabel(int x, int y)
        {
            Label l = new Label();
            l.Font = Theme.Font(8f, FontStyle.Regular);
            l.ForeColor = Theme.Muted;
            l.SetBounds(x, y, 580, 20);
            return l;
        }

        private ComboBox MakeCombo(int x, int y, int w)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.FlatStyle = FlatStyle.Standard;
            c.Font = Theme.Font(9f, FontStyle.Regular);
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

        private void LoadValues()
        {
            switch ((settings.DefaultFormat ?? "rar").ToLowerInvariant())
            {
                case "zip": formatBox.SelectedIndex = 1; break;
                case "7z": formatBox.SelectedIndex = 2; break;
                case "tar": formatBox.SelectedIndex = 3; break;
                default: formatBox.SelectedIndex = 0; break;
            }
            levelBox.SelectedIndex = Math.Max(0, Math.Min(5, settings.Level));
            overwriteBox.SelectedIndex = Math.Max(0, Math.Min(2, settings.OverwriteMode));
            openBox.Checked = settings.OpenAfterExtract;
            infoPanelBox.Checked = settings.ShowInfoPanel;
            sevenBox.Text = engine.HasSevenZip ? engine.SevenZipPath : "";
            UpdateStatus();
            UpdateAssocStatus();
            if (classicMenuBox != null) classicMenuBox.Checked = ShellIntegration.IsClassicMenu();
        }

        private void UpdateStatus()
        {
            string sevenVer = engine.HasSevenZip ? ArchiveEngine.GetEngineVersion(engine.SevenZipPath) : "";
            sevenStatus.Text = engine.HasSevenZip ? ("已就绪  ·  " + ShortVersion(sevenVer)) : "未检测到 7-Zip 引擎（软件无法打开压缩包）";
            sevenStatus.ForeColor = engine.HasSevenZip ? Theme.PrimaryDark : Theme.Danger;
        }

        private static string ShortVersion(string v)
        {
            if (string.IsNullOrEmpty(v)) return "";
            if (v.Length > 52) return v.Substring(0, 52) + "...";
            return v;
        }

        private void BrowseEngine()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "选择 7z.exe";
            dlg.Filter = "7-Zip (7z.exe)|7z.exe|可执行文件 (*.exe)|*.exe";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            engine.SevenZipPath = dlg.FileName;
            sevenBox.Text = dlg.FileName;
            UpdateStatus();
        }

        private void AutoDetect()
        {
            string seven = ArchiveEngine.FindSevenZip("");
            engine.SevenZipPath = seven;
            sevenBox.Text = seven ?? "";
            UpdateStatus();
        }

        private void UpdateAssocStatus()
        {
            if (assocStatus == null) return;
            bool installed = ShellIntegration.IsInstalled();
            assocStatus.Text = "当前用户文件图标/右键菜单：" + (installed ? "已注册" : "未注册");
            assocStatus.ForeColor = installed ? Theme.PrimaryDark : Theme.Muted;
        }

        private void RegisterShell()
        {
            string error;
            if (!ShellIntegration.Install(out error))
            {
                AppMessageBox.Show(this, "注册失败", error, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            UpdateAssocStatus();
            AppMessageBox.Show(this, "已注册", "图标与右键菜单已写入当前用户，并已覆盖 Windows 的 ZIP 文件夹图标。\n\n如果仍显示旧图标：重启资源管理器，或执行 ie4uinit.exe -show。\n如需双击 .zip/.rar 也用 T-RAR 打开，请点击“默认应用”进行设置。", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void RemoveShell()
        {
            string error;
            if (!ShellIntegration.Uninstall(out error))
            {
                AppMessageBox.Show(this, "移除失败", error, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            UpdateAssocStatus();
            AppMessageBox.Show(this, "已移除", "已移除当前用户的 T-RAR 右键菜单和文件关联。", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void SaveSettings()
        {
            switch (formatBox.SelectedIndex)
            {
                case 1: settings.DefaultFormat = "zip"; break;
                case 2: settings.DefaultFormat = "7z"; break;
                case 3: settings.DefaultFormat = "tar"; break;
                default: settings.DefaultFormat = "rar"; break;
            }
            settings.Level = levelBox.SelectedIndex;
            settings.OverwriteMode = overwriteBox.SelectedIndex;
            settings.OpenAfterExtract = openBox.Checked;
            settings.ShowInfoPanel = infoPanelBox.Checked;
            settings.SevenZipPath = sevenBox.Text;
            bool classicMenu = ShellIntegration.IsClassicMenu();
            if (classicMenuBox.Checked != classicMenu)
            {
                ShellIntegration.SetClassicMenu(classicMenuBox.Checked);
                AppMessageBox.Show(this, "右键菜单设置已保存", "已" + (classicMenuBox.Checked ? "启用" : "关闭") + "经典右键菜单。\n请重启资源管理器，或注销后重新登录，设置才会生效。", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            settings.Save();
            NewEngine = engine;
            Changed = true;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
