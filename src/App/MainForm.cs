using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class MainForm : Form
    {
        private AppSettings settings;
        private ArchiveEngine engine;
        private string[] startupArgs;
        private ArchiveInfo info;
        private string currentArchive = "";
        private string currentFolder = "";
        private string currentPassword = "";
        private Stack<string> backStack = new Stack<string>();
        private string tempRoot = "";

        private Panel headerHost;
        private Panel titleBar;
        private Panel ribbon;
        private Panel content;
        private Sidebar sidebar;
        private InfoPanel infoPanel;
        private Panel center;
        private PathBar pathBar;
        private Panel listHost;
        private ArchiveListView list;
        private EmptyView emptyView;
        private Panel statusBar;
        private string statusLeft = "就绪";
        private string statusRight = "";

        private RibbonButton btnExtract;
        private RibbonButton btnOneClick;
        private RibbonButton btnAdd;
        private RibbonButton btnNew;
        private RibbonButton btnDelete;
        private RibbonButton btnTest;
        private RibbonButton btnRepair;
        private RibbonButton btnImage;
        private RibbonButton btnMd5;
        private RibbonButton btnMore;
        private WindowButton btnMin;
        private WindowButton btnMax;
        private WindowButton btnClose;
        private IconButton btnSettings;
        private IconButton btnHelp;
        private ToolTip tips;

        public MainForm(AppSettings settings, ArchiveEngine engine, string[] args)
        {
            this.settings = settings;
            this.engine = engine;
            this.startupArgs = args ?? new string[0];

            Text = "T-RAR";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = Theme.UIFont;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;
            MinimumSize = new Size(1020, 660);
            ClientSize = new Size(Math.Max(1020, settings.WindowWidth), Math.Max(660, settings.WindowHeight));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            AllowDrop = true;

            tips = new ToolTip();
            tips.SetToolTip(this, "T-RAR");

            headerHost = new Panel();
            headerHost.BackColor = Color.White;
            Controls.Add(headerHost);

            BuildTitleBar();
            BuildRibbon();
            BuildContent();
            BuildStatusBar();

            Controls.Add(content);
            Controls.Add(statusBar);
            LayoutMain();

            DragEnter += MainForm_DragEnter;
            DragDrop += MainForm_DragDrop;
            DragLeave += MainForm_DragLeave;
            EnableFileDrop(this);
            EnableFileDrop(content);
            EnableFileDrop(center);
            EnableFileDrop(listHost);
            EnableFileDrop(list);
            EnableFileDrop(emptyView);

            Resize += delegate
            {
                if (btnMax != null)
                {
                    btnMax.Icon = WindowState == FormWindowState.Maximized ? "restore" : "maximize";
                    btnMax.Invalidate();
                }
            };
            Shown += delegate
            {
                MaximizedBounds = Screen.FromControl(this).WorkingArea;
                if (settings.WindowMaximized) WindowState = FormWindowState.Maximized;
                RefreshEngineStatus();
                UpdateUi();
                ProcessStartupArgs();
                MaybePromptPortableMenu();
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
                    MinimumSize = new Size((int)Math.Round(1020 * f), (int)Math.Round(660 * f));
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

        private void BuildTitleBar()
        {
            titleBar = new Panel();
            titleBar.BackColor = Color.White;
            titleBar.Paint += TitleBar_Paint;
            titleBar.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) WindowEffects.DragMove(this);
            };
            titleBar.DoubleClick += delegate { ToggleMaximize(); };

            btnClose = new WindowButton();
            btnClose.Icon = "close";
            btnClose.CloseButton = true;
            btnClose.Click += delegate { Close(); };
            titleBar.Controls.Add(btnClose);

            btnMax = new WindowButton();
            btnMax.Icon = "maximize";
            btnMax.Click += delegate { ToggleMaximize(); };
            titleBar.Controls.Add(btnMax);

            btnMin = new WindowButton();
            btnMin.Icon = "minimize";
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            titleBar.Controls.Add(btnMin);

            btnSettings = new IconButton();
            btnSettings.Icon = "settings";
            btnSettings.Size = new Size(34, 34);
            btnSettings.Click += delegate { ShowSettings(); };
            titleBar.Controls.Add(btnSettings);
            tips.SetToolTip(btnSettings, "设置");

            btnHelp = new IconButton();
            btnHelp.Icon = "help";
            btnHelp.Size = new Size(34, 34);
            btnHelp.Click += delegate { ShowAbout(); };
            titleBar.Controls.Add(btnHelp);
            tips.SetToolTip(btnHelp, "关于与帮助");

            titleBar.Resize += delegate { LayoutTitleBar(); };
            headerHost.Controls.Add(titleBar);
        }

        private void LayoutTitleBar()
        {
            int y = (titleBar.Height - btnClose.Height) / 2;
            int x = titleBar.Width;
            x -= btnClose.Width; btnClose.Location = new Point(x, y);
            x -= btnMax.Width; btnMax.Location = new Point(x, y);
            x -= btnMin.Width; btnMin.Location = new Point(x, y);
            x -= btnSettings.Width + Theme.S(titleBar, 6); btnSettings.Location = new Point(x, (titleBar.Height - btnSettings.Height) / 2);
            x -= btnHelp.Width + Theme.S(titleBar, 2); btnHelp.Location = new Point(x, (titleBar.Height - btnHelp.Height) / 2);
        }

        private void TitleBar_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(titleBar, 1);
            using (Pen pen = new Pen(Theme.Border, 1)) g.DrawLine(pen, 0, titleBar.Height - 1, titleBar.Width, titleBar.Height - 1);

            Rectangle logo = new Rectangle(16 * s, 9 * s, 26 * s, 26 * s);
            using (LinearGradientBrush b = new LinearGradientBrush(logo, Theme.PrimaryHover, Theme.PrimaryDark, 90f))
            using (GraphicsPath p = Theme.RoundRect(logo, 6 * s)) g.FillPath(b, p);
            VectorIcons.Draw(g, "archive", new Rectangle(logo.X + 5 * s, logo.Y + 5 * s, 16 * s, 16 * s), Color.White, 1.8f);

            using (Font f = Theme.Font(10.5f, FontStyle.Bold))
            {
                Rectangle tr = new Rectangle(50 * s, 0, 180 * s, titleBar.Height);
                TextRenderer.DrawText(g, "T-RAR", f, tr, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                int tw = TextRenderer.MeasureText("T-RAR", f).Width;
                Rectangle badge = new Rectangle(50 * s + tw + 10 * s, (titleBar.Height - 20 * s) / 2, 64 * s, 20 * s);
                if (badge.Right < btnHelp.Left - 20 * s)
                {
                    Theme.FillRound(g, Theme.PrimarySoft, badge, 4 * s);
                    TextRenderer.DrawText(g, "JackyLau", Theme.Font(7f, FontStyle.Regular), badge, Theme.PrimaryDark,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
        }

        private void BuildRibbon()
        {
            ribbon = new Panel();
            ribbon.BackColor = Color.White;
            ribbon.Paint += Ribbon_Paint;

            btnExtract = NewRibbonButton("解压到", "extract", true);
            btnExtract.Click += delegate { ExtractArchive(false); };

            btnOneClick = NewRibbonButton("一键解压", "oneclick", false);
            btnOneClick.Click += delegate { ExtractArchive(true); };

            btnAdd = NewRibbonButton("添加到压缩包", "add", false);
            btnAdd.Click += delegate { AddToArchive(); };

            btnNew = NewRibbonButton("新建压缩包", "new", false);
            btnNew.Click += delegate { NewArchive(null); };

            btnDelete = NewRibbonButton("删除", "trash", false);
            btnDelete.Click += delegate { DeleteSelected(); };

            btnTest = NewRibbonButton("测试", "test", false);
            btnTest.Click += delegate { TestArchive(); };

            btnRepair = NewRibbonButton("修复", "repair", false);
            btnRepair.Click += delegate { RepairArchive(); };

            btnImage = NewRibbonButton("图片压缩", "layers", false);
            btnImage.Click += delegate { using (ImageCompressDialog dlg = new ImageCompressDialog()) dlg.ShowDialog(this); };

            btnMd5 = NewRibbonButton("MD5验证", "shield", false);
            btnMd5.Click += delegate { using (Md5Dialog dlg = new Md5Dialog(currentArchive)) dlg.ShowDialog(this); };

            btnMore = NewRibbonButton("更多", "more", false);
            btnMore.Click += delegate { ShowMoreMenu(); };

            RibbonButton[] buttons = new RibbonButton[] { btnExtract, btnOneClick, btnAdd, btnNew, btnDelete, btnTest, btnRepair, btnImage, btnMd5, btnMore };
            foreach (RibbonButton b in buttons) ribbon.Controls.Add(b);
            ribbon.Resize += delegate { LayoutRibbon(); };
            headerHost.Controls.Add(ribbon);
        }

        private RibbonButton NewRibbonButton(string text, string icon, bool primary)
        {
            RibbonButton b = new RibbonButton();
            b.Text = text;
            b.Icon = icon;
            b.PrimaryTile = primary;
            b.Size = new Size(primary ? 104 : 88, 72);
            tips.SetToolTip(b, text);
            return b;
        }

        private void LayoutRibbon()
        {
            int s = Theme.S(ribbon, 1);
            int x = 16 * s;
            int y = (ribbon.Height - btnExtract.Height) / 2;
            RibbonButton[] buttons = new RibbonButton[] { btnExtract, btnOneClick, btnAdd, btnNew, btnDelete, btnTest, btnRepair, btnImage, btnMd5, btnMore };
            foreach (RibbonButton b in buttons)
            {
                b.Location = new Point(x, y);
                x += b.Width + 4 * s;
            }
        }

        private void Ribbon_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(ribbon, 1);
            using (Pen pen = new Pen(Theme.Border, 1)) g.DrawLine(pen, 0, ribbon.Height - 1, ribbon.Width, ribbon.Height - 1);
            // separator after 新建
            int sepX = btnNew.Right + 10 * s;
            if (btnMore.Left > sepX)
            {
                using (Pen pen = new Pen(Theme.Border, 1)) g.DrawLine(pen, sepX, 18 * s, sepX, ribbon.Height - 18 * s);
            }
            // right hint
            int hintX = btnMore.Right + 24 * s;
            if (hintX < ribbon.Width - 220 * s)
            {
                Rectangle tr = new Rectangle(hintX, 0, ribbon.Width - hintX - 22 * s, ribbon.Height);
                string fmt = "RAR";
                try { fmt = (settings.DefaultFormat ?? "rar").ToUpperInvariant(); } catch { }
                string text = "默认压缩格式：" + fmt + "     拖入文件即可快速压缩";
                TextRenderer.DrawText(g, text, Theme.Font(8.5f, FontStyle.Regular), tr, Theme.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }

        private void BuildContent()
        {
            content = new Panel();
            content.BackColor = Theme.Background;

            sidebar = new Sidebar();
            sidebar.ItemClicked += Sidebar_ItemClicked;

            infoPanel = new InfoPanel();
            infoPanel.Visible = false;
            infoPanel.ExtractRequested += delegate { ExtractArchive(false); };
            infoPanel.TestRequested += delegate { TestArchive(); };

            center = new Panel();
            center.BackColor = Theme.Background;

            pathBar = new PathBar();
            pathBar.BackRequested += delegate { GoBack(); };
            pathBar.UpRequested += delegate { GoUp(); };
            pathBar.RefreshRequested += delegate { ReloadArchive(); };
            pathBar.SearchChanged += delegate { LoadFolder(); UpdateStatus(); };

            listHost = new Panel();
            listHost.BackColor = Color.White;

            list = new ArchiveListView();
            list.Dock = DockStyle.Fill;
            list.DoubleClick += delegate { OpenSelected(); };
            list.KeyDown += List_KeyDown;
            list.MouseClick += delegate { UpdateStatus(); };
            list.ItemSelectionChanged += delegate { UpdateStatus(); };
            list.Resize += delegate { list.AdjustColumnWidths(); };
            list.ContextMenuStrip = BuildListMenu();

            listHost.Controls.Add(list);

            emptyView = new EmptyView();
            emptyView.OpenRequested += delegate { OpenArchiveDialog(); };
            emptyView.NewRequested += delegate { NewArchive(null); };
            emptyView.RecentRequested += delegate(object sender, string path) { OpenArchive(path); };

            center.Controls.Add(listHost);
            center.Controls.Add(emptyView);
            center.Controls.Add(pathBar);
            pathBar.BringToFront();

            content.Controls.Add(center);
            content.Controls.Add(sidebar);
            content.Controls.Add(infoPanel);
        }

        private void BuildStatusBar()
        {
            statusBar = new Panel();
            statusBar.BackColor = Color.White;
            statusBar.Paint += StatusBar_Paint;
        }

        private void StatusBar_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            int s = Theme.S(statusBar, 1);
            using (Pen pen = new Pen(Theme.Border, 1)) g.DrawLine(pen, 0, 0, statusBar.Width, 0);
            Rectangle lr = new Rectangle(16 * s, 0, statusBar.Width - 420 * s, statusBar.Height);
            TextRenderer.DrawText(g, statusLeft, Theme.Font(8.2f, FontStyle.Regular), lr, Theme.SubText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            bool ready = engine != null && engine.HasSevenZip;
            int dot = 6 * s;
            Rectangle dr = new Rectangle(statusBar.Width - 16 * s - 6 * s, (statusBar.Height - dot) / 2, dot, dot);
            using (SolidBrush b = new SolidBrush(ready ? Theme.Primary : Theme.Warning)) g.FillEllipse(b, dr);
            Rectangle rr = new Rectangle(statusBar.Width - 380 * s, 0, 350 * s, statusBar.Height);
            TextRenderer.DrawText(g, statusRight, Theme.Font(8f, FontStyle.Regular), rr, Theme.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutMain();
        }

        private void LayoutMain()
        {
            if (headerHost == null || content == null || statusBar == null) return;
            int s = Theme.S(this, 1);
            int titleH = 44 * s;
            int ribbonH = 92 * s;
            int statusH = 30 * s;
            headerHost.SetBounds(0, 0, ClientSize.Width, titleH + ribbonH);
            titleBar.SetBounds(0, 0, headerHost.Width, titleH);
            ribbon.SetBounds(0, titleH, headerHost.Width, ribbonH);
            statusBar.SetBounds(0, ClientSize.Height - statusH, ClientSize.Width, statusH);
            content.SetBounds(0, titleH + ribbonH, ClientSize.Width, Math.Max(0, ClientSize.Height - titleH - ribbonH - statusH));
            LayoutContent();
        }

        private void LayoutContent()
        {
            if (content == null || sidebar == null) return;
            int s = Theme.S(this, 1);
            int sidebarW = 190 * s;
            int infoW = (infoPanel != null && infoPanel.Visible) ? 236 * s : 0;
            sidebar.SetBounds(0, 0, sidebarW, content.Height);
            if (infoPanel != null) infoPanel.SetBounds(content.Width - infoW, 0, infoW, content.Height);
            center.SetBounds(sidebarW, 0, Math.Max(0, content.Width - sidebarW - infoW), content.Height);
            int pathH = 50 * s;
            pathBar.SetBounds(0, 0, center.Width, pathH);
            listHost.SetBounds(0, pathH, center.Width, Math.Max(0, center.Height - pathH));
            emptyView.SetBounds(0, pathH, center.Width, Math.Max(0, center.Height - pathH));
        }

        private void UpdateUi()
        {
            bool has = info != null;
            if (has)
            {
                pathBar.SetPath(currentArchive, currentFolder);
                pathBar.CanGoBack = backStack.Count > 0;
                pathBar.CanGoUp = currentFolder.Length > 0;
            }
            else
            {
                pathBar.SetPath("", "");
                pathBar.CanGoBack = false;
                pathBar.CanGoUp = false;
            }
            btnExtract.Enabled = has;
            btnOneClick.Enabled = has;
            btnAdd.Enabled = has && info != null && info.Format != ArchiveFormat.Rar;
            btnDelete.Enabled = has && info != null && info.Format != ArchiveFormat.Rar;
            btnTest.Enabled = has;
            btnRepair.Enabled = false;
            btnNew.Enabled = true;

            emptyView.Visible = !has;
            listHost.Visible = has;
            infoPanel.Visible = has && settings.ShowInfoPanel;
            infoPanel.Info = has ? info : null;
            if (!has) emptyView.SetRecent(settings.Recent);
            Text = has ? "T-RAR - " + Path.GetFileName(currentArchive) : "T-RAR";
            LayoutMain();
            if (list != null) list.AdjustColumnWidths();
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (info == null)
            {
                statusLeft = "就绪  ·  拖入压缩包，或点击“打开压缩包”";
            }
            else
            {
                int checkedCount = list.CheckedArchiveItems.Count;
                int selected = list.SelectedItems.Count;
                statusLeft = "当前 " + list.Items.Count + " 项";
                if (checkedCount > 0) statusLeft += "  ·  已勾选 " + checkedCount + " 项";
                else if (selected > 0) statusLeft += "  ·  已选择 " + selected + " 项";
                statusLeft += "  ·  压缩包内共 " + info.FileCount + " 个文件、" + info.FolderCount + " 个文件夹";
            }
            if (statusBar != null) statusBar.Invalidate();
        }

        private void RefreshEngineStatus()
        {
            string seven = engine.HasSevenZip ? "7-Zip 已就绪" : "7-Zip 缺失";
            statusRight = seven + "  ·  RAR5 原生引擎（librar5.dll）";
            sidebar.SetEngineStatus(engine.HasSevenZip, "RAR5 原生引擎", "librar5.dll · 原生压缩");
            if (statusBar != null) statusBar.Invalidate();
        }

        private void Sidebar_ItemClicked(object sender, string id)
        {
            switch (id)
            {
                case "open": OpenArchiveDialog(); break;
                case "recent": ShowRecentMenu(); break;
                case "new": NewArchive(null); break;
                case "batch-compress": BatchCompress(); break;
                case "batch-extract": BatchExtract(); break;
                case "convert": ConvertArchive(); break;
                case "settings": ShowSettings(); break;
                case "about": ShowAbout(); break;
                case "engine":
                    ShowSettings();
                    break;
            }
        }

        private void ShowRecentMenu()
        {
            if (settings.Recent.Count == 0)
            {
                SetStatus("还没有最近打开的压缩包");
                return;
            }
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Theme.Font(9f, FontStyle.Regular);
            foreach (string path in settings.Recent)
            {
                string p = path;
                ToolStripMenuItem item = new ToolStripMenuItem(Path.GetFileName(p));
                item.ToolTipText = p;
                item.Click += delegate { OpenArchive(p); };
                menu.Items.Add(item);
            }
            menu.Show(sidebar, new Point(sidebar.Width - 4, 120));
        }

        private void OpenArchiveDialog()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "打开压缩包";
            dlg.Filter = "压缩包|*.rar;*.zip;*.zipx;*.7z;*.tar;*.gz;*.tgz;*.bz2;*.xz;*.cab;*.iso;*.arj;*.lzh;*.z;*.zst;*.001|所有文件 (*.*)|*.*";
            if (!string.IsNullOrEmpty(settings.LastOpenDir) && Directory.Exists(settings.LastOpenDir))
                dlg.InitialDirectory = settings.LastOpenDir;
            if (dlg.ShowDialog(this) == DialogResult.OK) OpenArchive(dlg.FileName);
        }

        private bool OpenArchive(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                AppMessageBox.Show(this, "无法打开", "文件不存在：\n" + path, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (!engine.HasSevenZip)
            {
                AppMessageBox.Show(this, "缺少解压引擎", "未检测到 7-Zip 解压引擎，无法打开压缩包。请重新安装本软件。", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            Cursor previous = Cursor;
            Cursor = Cursors.WaitCursor;
            statusLeft = "正在读取压缩包...";
            if (statusBar != null) statusBar.Invalidate();
            try
            {
                ArchiveInfo newInfo = null;
                string pwd = "";
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    try
                    {
                        newInfo = engine.List(path, pwd, null);
                        currentPassword = pwd;
                        break;
                    }
                    catch (ArchiveOperationException ex)
                    {
                        if (ex.NeedsPassword || ex.WrongPassword)
                        {
                            using (PasswordDialog pd = new PasswordDialog(Path.GetFileName(path), attempt > 0 || ex.WrongPassword))
                            {
                                if (pd.ShowDialog(this) != DialogResult.OK) return false;
                                pwd = pd.Password;
                                continue;
                            }
                        }
                        AppMessageBox.Show(this, "无法打开压缩包", ex.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }
                }
                if (newInfo == null) return false;
                info = newInfo;
                currentArchive = Path.GetFullPath(path);
                currentFolder = "";
                backStack.Clear();
                if (pathBar.Search.Text.Length > 0)
                {
                    pathBar.Search.Clear();
                }
                settings.AddRecent(currentArchive);
                settings.LastOpenDir = Path.GetDirectoryName(currentArchive);
                settings.Save();
                LoadFolder();
                UpdateUi();
                return true;
            }
            finally
            {
                Cursor = previous;
                UpdateStatus();
            }
        }

        private void LoadFolder()
        {
            if (info == null)
            {
                list.Items.Clear();
                return;
            }
            string query = pathBar.Search.Text.Trim();
            string prefix = currentFolder.Length == 0 ? "" : currentFolder + "\\";
            List<ArchiveListItem> items = new List<ArchiveListItem>();
            Dictionary<string, ArchiveEntry> seenDirs = new Dictionary<string, ArchiveEntry>(StringComparer.OrdinalIgnoreCase);

            if (query.Length > 0)
            {
                foreach (ArchiveEntry e in info.Entries)
                {
                    if (e.Path.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                    string display = e.Path;
                    if (display.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) display = display.Substring(prefix.Length);
                    ArchiveListItem it = MakeItem(e, display);
                    items.Add(it);
                }
            }
            else
            {
                foreach (ArchiveEntry e in info.Entries)
                {
                    if (!e.Path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                    string rest = e.Path.Substring(prefix.Length);
                    if (rest.Length == 0) continue;
                    int slash = rest.IndexOf('\\');
                    if (slash >= 0)
                    {
                        string dirName = rest.Substring(0, slash);
                        string full = prefix + dirName;
                        if (seenDirs.ContainsKey(full)) continue;
                        ArchiveEntry de = new ArchiveEntry();
                        de.Path = full;
                        de.IsDirectory = true;
                        de.Modified = e.Modified;
                        seenDirs[full] = de;
                        items.Add(MakeItem(de, dirName));
                    }
                    else
                    {
                        if (e.IsDirectory)
                        {
                            if (seenDirs.ContainsKey(e.Path)) continue;
                            seenDirs[e.Path] = e;
                        }
                        items.Add(MakeItem(e, e.Name));
                    }
                }
            }

            list.BeginUpdate();
            list.Items.Clear();
            items.Sort(delegate(ArchiveListItem a, ArchiveListItem b)
            {
                if (a.Entry.IsDirectory != b.Entry.IsDirectory) return a.Entry.IsDirectory ? -1 : 1;
                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.CurrentCultureIgnoreCase);
            });
            foreach (ArchiveListItem it in items) list.Items.Add(it);
            list.EndUpdate();
            list.AdjustColumnWidths();
            UpdateStatus();
        }

        private ArchiveListItem MakeItem(ArchiveEntry e, string display)
        {
            ArchiveListItem it = new ArchiveListItem();
            it.Entry = e;
            it.DisplayName = display;
            it.Text = display;
            it.ToolTipText = e.Path;
            return it;
        }

        private void NavigateTo(string folder)
        {
            backStack.Push(currentFolder);
            currentFolder = folder.Trim('\\');
            if (pathBar.Search.Text.Length > 0)
            {
                pathBar.Search.Clear();
            }
            LoadFolder();
            UpdateUi();
        }

        private void GoBack()
        {
            if (backStack.Count == 0) return;
            currentFolder = backStack.Pop();
            LoadFolder();
            UpdateUi();
        }

        private void GoUp()
        {
            if (currentFolder.Length == 0) return;
            backStack.Push(currentFolder);
            int idx = currentFolder.LastIndexOf('\\');
            currentFolder = idx > 0 ? currentFolder.Substring(0, idx) : "";
            LoadFolder();
            UpdateUi();
        }

        private void OpenSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            ArchiveListItem item = list.SelectedItems[0];
            if (item == null) return;
            if (item.Entry.IsDirectory)
            {
                NavigateTo(item.Entry.Path);
                return;
            }
            OpenEntry(item.Entry);
        }

        private void OpenEntry(ArchiveEntry entry)
        {
            string ext = Path.GetExtension(entry.Path).ToLowerInvariant();
            if (ext == ".exe" || ext == ".msi" || ext == ".bat" || ext == ".cmd" || ext == ".ps1")
            {
                if (AppMessageBox.Show(this, "安全提示", "即将打开压缩包内的可执行文件：\n" + entry.Name + "\n\n请确认该文件来源可信，是否继续？", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
            }
            if (string.IsNullOrEmpty(tempRoot))
            {
                string hash = HashString(currentArchive);
                tempRoot = Path.Combine(Path.GetTempPath(), "T-RAR", hash);
            }
            string dest = tempRoot;
            try { if (!Directory.Exists(dest)) Directory.CreateDirectory(dest); }
            catch (Exception ex)
            {
                AppMessageBox.Show(this, "无法创建临时目录", ex.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            ExtractOptions o = new ExtractOptions();
            o.ArchivePath = currentArchive;
            o.Destination = dest;
            o.Password = currentPassword;
            o.Entries.Add(entry.Path);
            ProgressDialog pd = new ProgressDialog("正在打开文件", "正在解压 " + entry.Name);
            pd.Work = delegate(Action<int> progress, Action<string> status, Func<bool> cancel)
            {
                return engine.Extract(o, progress, status, cancel);
            };
            pd.ShowDialog(this);
            if (pd.Error != null)
            {
                AppMessageBox.Show(this, "无法打开文件", pd.Error.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (pd.Result == null || !pd.Result.Success) return;
            string file = Path.Combine(dest, entry.Path.Replace('/', '\\'));
            if (!File.Exists(file))
            {
                AppMessageBox.Show(this, "无法打开文件", "解压后未找到目标文件：\n" + file, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try { Process.Start(new ProcessStartInfo(file) { UseShellExecute = true }); }
            catch (Exception ex)
            {
                AppMessageBox.Show(this, "无法打开文件", ex.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string HashString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "temp";
            using (System.Security.Cryptography.SHA1 sha = System.Security.Cryptography.SHA1.Create())
            {
                byte[] data = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < 8; i++) sb.Append(data[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private List<string> GetCheckedPaths(bool expandDirectories)
        {
            List<string> result = new List<string>();
            foreach (ArchiveListItem it in list.CheckedArchiveItems)
            {
                result.Add(expandDirectories && it.Entry.IsDirectory ? it.Entry.Path + "\\*" : it.Entry.Path);
            }
            if (result.Count == 0)
            {
                foreach (ArchiveListItem it in list.SelectedItems)
                {
                    result.Add(expandDirectories && it.Entry.IsDirectory ? it.Entry.Path + "\\*" : it.Entry.Path);
                }
            }
            return result;
        }

        private string GetArchiveBaseName(string path)
        {
            string name = Path.GetFileName(path);
            string lower = name.ToLowerInvariant();
            if (lower.EndsWith(".part1.rar")) return name.Substring(0, name.Length - 10);
            if (lower.EndsWith(".001")) return Path.GetFileNameWithoutExtension(name);
            return Path.GetFileNameWithoutExtension(name);
        }

        private void ExtractArchive(bool oneClick)
        {
            if (info == null) return;
            List<string> selected = GetCheckedPaths(true);
            string dest;
            bool openAfter;
            string pwd = currentPassword;
            if (oneClick)
            {
                string dir = Path.GetDirectoryName(currentArchive);
                dest = Path.Combine(dir, GetArchiveBaseName(currentArchive));
                if (Directory.Exists(dest) && Directory.GetFileSystemEntries(dest).Length > 0)
                {
                    if (AppMessageBox.Show(this, "文件夹已存在", "目标文件夹已存在：\n" + dest + "\n\n是否继续并覆盖同名文件？", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        return;
                }
                openAfter = settings.OpenAfterExtract;
            }
            else
            {
                string dir = settings.LastExtractDir;
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) dir = Path.GetDirectoryName(currentArchive);
                string defaultDest = Path.Combine(dir, GetArchiveBaseName(currentArchive));
                int count = selected.Count;
                using (ExtractDialog dlg = new ExtractDialog(currentArchive, selected, count, defaultDest, currentPassword))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    dest = dlg.Options.Destination;
                    pwd = dlg.Options.Password;
                    openAfter = dlg.OpenAfter;
                }
            }

            for (int attempt = 0; attempt < 3; attempt++)
            {
                ExtractOptions o = new ExtractOptions();
                o.ArchivePath = currentArchive;
                o.Destination = dest;
                o.Password = pwd;
                o.Entries.AddRange(selected);
                ProgressDialog pd = new ProgressDialog("正在解压", "正在解压到 " + dest);
                pd.Work = delegate(Action<int> progress, Action<string> status, Func<bool> cancel)
                {
                    return engine.Extract(o, progress, status, cancel);
                };
                pd.ShowDialog(this);
                if (pd.Error != null)
                {
                    ArchiveOperationException ae = pd.Error as ArchiveOperationException;
                    if (ae != null && (ae.NeedsPassword || ae.WrongPassword) && attempt < 2)
                    {
                        using (PasswordDialog dialog = new PasswordDialog(Path.GetFileName(currentArchive), true))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            pwd = dialog.Password;
                            currentPassword = pwd;
                            continue;
                        }
                    }
                    AppMessageBox.Show(this, "解压失败", pd.Error.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (pd.Result == null || pd.Result.Cancelled) return;
                if (!pd.Result.Success)
                {
                    AppMessageBox.Show(this, "解压失败", pd.Result.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (!string.IsNullOrEmpty(pwd)) currentPassword = pwd;
                settings.LastExtractDir = dest;
                settings.Save();
                SetStatus("解压完成：" + dest);
                if (openAfter)
                {
                    try { Process.Start("explorer.exe", dest); } catch { }
                }
                return;
            }
        }

        private void AddToArchive()
        {
            if (info == null) { NewArchive(null); return; }
            if (info.Format == ArchiveFormat.Rar)
            {
                AppMessageBox.Show(this, "RAR5 原生引擎", "T-RAR 原生 RAR5 引擎暂不支持直接向已有 RAR 追加文件。\n\n请先解压，然后重新压缩为新的 RAR；或使用 ZIP / 7Z 格式追加。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Theme.Font(9f, FontStyle.Regular);
            ToolStripMenuItem files = new ToolStripMenuItem("添加文件...");
            files.Click += delegate { AddFilesToArchive(); };
            ToolStripMenuItem folder = new ToolStripMenuItem("添加文件夹...");
            folder.Click += delegate { AddFolderToArchive(); };
            menu.Items.Add(files);
            menu.Items.Add(folder);
            menu.Show(btnAdd, new Point(0, btnAdd.Height));
        }

        private void AddFilesToArchive()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "选择要添加的文件";
            dlg.Multiselect = true;
            dlg.Filter = "所有文件 (*.*)|*.*";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            OpenAddDialog(new List<string>(dlg.FileNames));
        }

        private void AddFolderToArchive()
        {
            FolderBrowserDialog dlg = new FolderBrowserDialog();
            dlg.Description = "选择要添加的文件夹";
            dlg.ShowNewFolderButton = false;
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            List<string> paths = new List<string>();
            paths.Add(dlg.SelectedPath);
            OpenAddDialog(paths);
        }

        private void OpenAddDialog(List<string> paths)
        {
            using (CompressDialog dlg = new CompressDialog(engine, settings, true, currentArchive, paths, currentPassword))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    ReloadArchive();
                    SetStatus("已添加到压缩包");
                }
            }
        }

        private void NewArchive(List<string> initial)
        {
            using (CompressDialog dlg = new CompressDialog(engine, settings, false, "", initial, ""))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(dlg.CreatedArchive))
                {
                    OpenArchive(dlg.CreatedArchive);
                }
            }
        }

        private void QuickAdd(List<string> paths)
        {
            if (paths == null || paths.Count == 0) return;
            ArchiveFormat format = ParseDefaultFormat();
            string first = paths[0];
            if (!File.Exists(first) && !Directory.Exists(first))
            {
                AppMessageBox.Show(this, "无法压缩", "文件或文件夹不存在：\n" + first, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string parent;
            string baseName;
            if (Directory.Exists(first))
            {
                string trimmed = first.TrimEnd('\\');
                parent = Path.GetDirectoryName(trimmed);
                baseName = new DirectoryInfo(trimmed).Name;
            }
            else
            {
                parent = Path.GetDirectoryName(first);
                baseName = Path.GetFileNameWithoutExtension(first);
            }
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(baseName))
            {
                AppMessageBox.Show(this, "无法压缩", "无法确定压缩包保存位置。", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string archive = Path.Combine(parent, baseName + Formats.Extension(format));
            if (File.Exists(archive))
            {
                if (AppMessageBox.Show(this, "压缩包已存在", "目标文件已存在：\n" + archive + "\n\n是否覆盖？", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
            }

            CompressOptions o = new CompressOptions();
            o.ArchivePath = archive;
            o.Format = format;
            o.Level = settings.Level;
            o.Overwrite = true;
            o.Inputs.AddRange(paths);
            ProgressDialog pd = new ProgressDialog("正在压缩", "正在创建 " + archive);
            pd.Work = delegate(Action<int> progress, Action<string> status, Func<bool> cancel)
            {
                return engine.Create(o, progress, status, cancel);
            };
            pd.ShowDialog(this);
            if (pd.Error != null)
            {
                AppMessageBox.Show(this, "压缩失败", pd.Error.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (pd.Result == null || pd.Result.Cancelled) return;
            if (!pd.Result.Success)
            {
                AppMessageBox.Show(this, "压缩失败", pd.Result.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            settings.LastOpenDir = parent;
            settings.Save();
            SetStatus("压缩完成：" + pd.Result.ProducedPath);
            OpenArchive(pd.Result.ProducedPath);
        }

        private void DeleteSelected()
        {
            if (info == null) return;
            if (info.Format == ArchiveFormat.Rar)
            {
                AppMessageBox.Show(this, "RAR5 原生引擎", "T-RAR 原生 RAR5 引擎暂不支持直接删除 RAR 内文件。\n\n请先解压，然后重新压缩为新的 RAR。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            List<ArchiveListItem> targets = list.CheckedArchiveItems;
            if (targets.Count == 0) targets = list.SelectedArchiveItems;
            if (targets.Count == 0)
            {
                AppMessageBox.Show(this, "请选择文件", "请先勾选或选择要从压缩包中删除的文件。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (AppMessageBox.Show(this, "删除文件", "确定要从压缩包中删除选中的 " + targets.Count + " 个项目吗？\n此操作会直接修改压缩包。", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            List<string> entries = new List<string>();
            foreach (ArchiveListItem it in targets) entries.Add(it.Entry.Path);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                string pwd = currentPassword;
                ProgressDialog pd = new ProgressDialog("正在删除", "正在修改压缩包...");
                pd.Work = delegate(Action<int> progress, Action<string> status, Func<bool> cancel)
                {
                    return engine.Delete(currentArchive, entries, pwd, progress, cancel);
                };
                pd.ShowDialog(this);
                if (pd.Error != null)
                {
                    ArchiveOperationException ae = pd.Error as ArchiveOperationException;
                    if (ae != null && (ae.NeedsPassword || ae.WrongPassword) && attempt < 2)
                    {
                        using (PasswordDialog dialog = new PasswordDialog(Path.GetFileName(currentArchive), true))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            currentPassword = dialog.Password;
                            continue;
                        }
                    }
                    AppMessageBox.Show(this, "删除失败", pd.Error.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (pd.Result == null || pd.Result.Cancelled) return;
                if (!pd.Result.Success)
                {
                    AppMessageBox.Show(this, "删除失败", pd.Result.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                ReloadArchive();
                SetStatus("已删除 " + targets.Count + " 个项目");
                return;
            }
        }

        private void TestArchive()
        {
            if (info == null) return;
            string pwd = currentPassword;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                string usePwd = pwd;
                ProgressDialog pd = new ProgressDialog("测试压缩包", "正在校验压缩包完整性...");
                pd.Work = delegate(Action<int> progress, Action<string> status, Func<bool> cancel)
                {
                    return engine.Test(currentArchive, usePwd, progress, cancel);
                };
                pd.ShowDialog(this);
                if (pd.Error != null)
                {
                    ArchiveOperationException ae = pd.Error as ArchiveOperationException;
                    if (ae != null && (ae.NeedsPassword || ae.WrongPassword) && attempt < 2)
                    {
                        using (PasswordDialog dialog = new PasswordDialog(Path.GetFileName(currentArchive), true))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            pwd = dialog.Password;
                            currentPassword = pwd;
                            continue;
                        }
                    }
                    AppMessageBox.Show(this, "测试失败", pd.Error.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (pd.Result == null || pd.Result.Cancelled) return;
                if (pd.Result.Success)
                    AppMessageBox.Show(this, "测试完成", "压缩包完整，未发现错误。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    AppMessageBox.Show(this, "测试失败", pd.Result.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        private void RepairArchive()
        {
            if (info == null || info.Format != ArchiveFormat.Rar) return;
            AppMessageBox.Show(this, "RAR5 原生引擎", "T-RAR 原生 RAR5 引擎暂不支持修复压缩包。\n\n请使用 7-Zip 测试，或从备份恢复。", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ReloadArchive()
        {
            if (string.IsNullOrEmpty(currentArchive)) return;
            if (!File.Exists(currentArchive))
            {
                settings.Recent.RemoveAll(delegate(string x) { return string.Equals(x, currentArchive, StringComparison.OrdinalIgnoreCase); });
                settings.Save();
                info = null;
                currentArchive = "";
                currentFolder = "";
                currentPassword = "";
                backStack.Clear();
                pathBar.Search.Clear();
                UpdateUi();
                SetStatus("压缩包已为空，文件已自动删除");
                return;
            }
            try
            {
                ArchiveInfo newInfo = engine.List(currentArchive, currentPassword, null);
                info = newInfo;
                if (currentFolder.Length > 0)
                {
                    bool exists = false;
                    foreach (ArchiveEntry e in info.Entries)
                    {
                        if (e.Path.Equals(currentFolder, StringComparison.OrdinalIgnoreCase) ||
                            e.Path.StartsWith(currentFolder + "\\", StringComparison.OrdinalIgnoreCase))
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (!exists) currentFolder = "";
                }
                LoadFolder();
                UpdateUi();
            }
            catch (Exception ex)
            {
                AppMessageBox.Show(this, "刷新失败", ex.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowSettings()
        {
            using (SettingsDialog dlg = new SettingsDialog(settings, engine))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                settings = AppSettings.Load();
                engine = new ArchiveEngine(ArchiveEngine.FindSevenZip(settings.SevenZipPath));
                RefreshEngineStatus();
                if (info != null)
                {
                    infoPanel.Visible = settings.ShowInfoPanel;
                    ReloadArchive();
                }
                UpdateUi();
            }
        }

        private void ShowAbout()
        {
            using (AboutDialog dlg = new AboutDialog())
            {
                dlg.ShowDialog(this);
            }
        }

        private void ShowMoreMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Theme.Font(9f, FontStyle.Regular);
            ToolStripMenuItem open = new ToolStripMenuItem("打开压缩包...   Ctrl+O");
            open.Click += delegate { OpenArchiveDialog(); };
            ToolStripMenuItem create = new ToolStripMenuItem("新建压缩包...   Ctrl+N");
            create.Click += delegate { NewArchive(null); };
            ToolStripMenuItem settingsItem = new ToolStripMenuItem("设置");
            settingsItem.Click += delegate { ShowSettings(); };
            ToolStripMenuItem aboutItem = new ToolStripMenuItem("关于与帮助");
            aboutItem.Click += delegate { ShowAbout(); };
            ToolStripMenuItem exit = new ToolStripMenuItem("退出");
            exit.Click += delegate { Close(); };
            menu.Items.Add(open);
            menu.Items.Add(create);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(settingsItem);
            menu.Items.Add(aboutItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exit);
            menu.Show(btnMore, new Point(0, btnMore.Height));
        }

        private void BatchCompress()
        {
            FolderBrowserDialog dlg = new FolderBrowserDialog();
            dlg.Description = "选择包含要批量压缩文件的文件夹（每个子项单独压缩）";
            dlg.ShowNewFolderButton = false;
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            string[] entries = Directory.GetFileSystemEntries(dlg.SelectedPath);
            if (entries.Length == 0)
            {
                AppMessageBox.Show(this, "文件夹为空", "所选文件夹中没有可压缩的项目。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ArchiveFormat format = ParseDefaultFormat();
            if (AppMessageBox.Show(this, "批量压缩", "将为所选文件夹中的 " + entries.Length + " 个项目分别创建压缩包，是否继续？", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            ProgressDialog pd = new ProgressDialog("批量压缩", "正在准备...");
            pd.Work = delegate(Action<int> progress, Action<string> status, Func<bool> cancel)
            {
                List<string> errors = new List<string>();
                for (int i = 0; i < entries.Length; i++)
                {
                    if (cancel()) return new OperationResult { Cancelled = true, Message = "操作已取消" };
                    string p = entries[i];
                    string baseName = Directory.Exists(p) ? new DirectoryInfo(p).Name : Path.GetFileNameWithoutExtension(p);
                    string archive = Path.Combine(dlg.SelectedPath, baseName + Formats.Extension(format));
                    if (File.Exists(archive))
                    {
                        errors.Add(Path.GetFileName(archive) + " 已存在，已跳过");
                        continue;
                    }
                    status("正在压缩 " + Path.GetFileName(p));
                    try
                    {
                        CompressOptions o = new CompressOptions();
                        o.ArchivePath = archive;
                        o.Format = format;
                        o.Level = settings.Level;
                        o.Inputs.Add(p);
                        o.Overwrite = false;
                        engine.Create(o, null, status, cancel);
                    }
                    catch (Exception ex)
                    {
                        errors.Add(Path.GetFileName(p) + "：" + ex.Message);
                    }
                    progress((i + 1) * 100 / entries.Length);
                }
                OperationResult r = new OperationResult();
                r.Success = errors.Count == 0;
                r.Message = errors.Count == 0 ? ("已创建 " + entries.Length + " 个压缩包") : ("完成，但有 " + errors.Count + " 个错误：\r\n" + string.Join("\r\n", errors.ToArray()));
                return r;
            };
            pd.ShowDialog(this);
            if (pd.Error != null) AppMessageBox.Show(this, "批量压缩失败", pd.Error.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
            else if (pd.Result != null && !pd.Result.Cancelled)
                AppMessageBox.Show(this, pd.Result.Success ? "批量压缩完成" : "批量压缩完成", pd.Result.Message, MessageBoxButtons.OK, pd.Result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void BatchExtract()
        {
            FolderBrowserDialog dlg = new FolderBrowserDialog();
            dlg.Description = "选择包含压缩包的文件夹";
            dlg.ShowNewFolderButton = false;
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            List<string> archives = new List<string>();
            foreach (string f in Directory.GetFiles(dlg.SelectedPath))
            {
                if (Formats.FromExtension(f) != ArchiveFormat.Unknown) archives.Add(f);
            }
            if (archives.Count == 0)
            {
                AppMessageBox.Show(this, "未找到压缩包", "所选文件夹中没有支持的压缩包。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (AppMessageBox.Show(this, "批量解压", "将解压 " + archives.Count + " 个压缩包到各自的文件夹，是否继续？", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            ProgressDialog pd = new ProgressDialog("批量解压", "正在准备...");
            pd.Work = delegate(Action<int> progress, Action<string> status, Func<bool> cancel)
            {
                List<string> errors = new List<string>();
                for (int i = 0; i < archives.Count; i++)
                {
                    if (cancel()) return new OperationResult { Cancelled = true, Message = "操作已取消" };
                    string a = archives[i];
                    string dest = Path.Combine(dlg.SelectedPath, GetArchiveBaseName(a));
                    status("正在解压 " + Path.GetFileName(a));
                    try
                    {
                        ExtractOptions o = new ExtractOptions();
                        o.ArchivePath = a;
                        o.Destination = dest;
                        engine.Extract(o, null, status, cancel);
                    }
                    catch (Exception ex)
                    {
                        errors.Add(Path.GetFileName(a) + "：" + ex.Message);
                    }
                    progress((i + 1) * 100 / archives.Count);
                }
                OperationResult r = new OperationResult();
                r.Success = errors.Count == 0;
                r.Message = errors.Count == 0 ? ("已解压 " + archives.Count + " 个压缩包") : ("完成，但有 " + errors.Count + " 个错误：\r\n" + string.Join("\r\n", errors.ToArray()));
                return r;
            };
            pd.ShowDialog(this);
            if (pd.Error != null) AppMessageBox.Show(this, "批量解压失败", pd.Error.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
            else if (pd.Result != null && !pd.Result.Cancelled)
                AppMessageBox.Show(this, "批量解压完成", pd.Result.Message, MessageBoxButtons.OK, pd.Result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void ConvertArchive()
        {
            if (info == null)
            {
                AppMessageBox.Show(this, "压缩包转换", "请先打开需要转换的压缩包，再使用“压缩包转换”。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (info.IsEncrypted && string.IsNullOrEmpty(currentPassword))
            {
                using (PasswordDialog pd = new PasswordDialog(Path.GetFileName(currentArchive), false))
                {
                    if (pd.ShowDialog(this) != DialogResult.OK) return;
                    currentPassword = pd.Password;
                }
            }
            ConvertDialog dlg;
            using (dlg = new ConvertDialog(currentArchive, settings))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
            }
            string output = dlg.OutputPath;
            if (File.Exists(output))
            {
                if (AppMessageBox.Show(this, "文件已存在", "输出文件已存在：\n" + output + "\n\n是否覆盖？", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
            }
            string dir = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                try { Directory.CreateDirectory(dir); }
                catch (Exception ex)
                {
                    AppMessageBox.Show(this, "无法创建目录", ex.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            string temp = Path.Combine(Path.GetTempPath(), "JackyLau-Convert", Guid.NewGuid().ToString("N"));
            ArchiveFormat targetFormat = dlg.TargetFormat;
            string targetPassword = dlg.Password;
            ProgressDialog progress = new ProgressDialog("正在转换", "正在准备转换...");
            progress.Work = delegate(Action<int> report, Action<string> status, Func<bool> cancel)
            {
                try
                {
                    Directory.CreateDirectory(temp);
                    status("正在解压原压缩包...");
                    ExtractOptions eo = new ExtractOptions();
                    eo.ArchivePath = currentArchive;
                    eo.Destination = temp;
                    eo.Password = currentPassword;
                    OperationResult er = engine.Extract(eo, delegate(int p) { report(p / 2); }, status, cancel);
                    if (er == null || !er.Success) return er;
                    if (cancel()) return new OperationResult { Success = false, Cancelled = true, Message = "操作已取消" };
                    status("正在创建 " + Formats.DisplayName(targetFormat) + " 压缩包...");
                    CompressOptions co = new CompressOptions();
                    co.ArchivePath = output;
                    co.Format = targetFormat;
                    co.Level = settings.Level;
                    co.Password = targetPassword;
                    co.Overwrite = true;
                    foreach (string item in Directory.GetFileSystemEntries(temp)) co.Inputs.Add(item);
                    OperationResult cr = engine.Create(co, delegate(int p) { report(50 + p / 2); }, status, cancel);
                    if (cr != null && cr.ProducedPath != null) cr.ProducedPath = output;
                    return cr;
                }
                finally
                {
                    try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }
                }
            };
            progress.ShowDialog(this);
            if (progress.Error != null)
            {
                AppMessageBox.Show(this, "转换失败", progress.Error.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (progress.Result == null || progress.Result.Cancelled) return;
            if (!progress.Result.Success)
            {
                AppMessageBox.Show(this, "转换失败", progress.Result.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            OpenArchive(output);
            AppMessageBox.Show(this, "转换完成", "已生成：" + output, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private ArchiveFormat ParseDefaultFormat()
        {
            switch ((settings.DefaultFormat ?? "rar").ToLowerInvariant())
            {
                case "zip": return ArchiveFormat.Zip;
                case "7z": return ArchiveFormat.SevenZip;
                case "tar": return ArchiveFormat.Tar;
                default: return ArchiveFormat.Rar;
            }
        }

        private void SetStatus(string text)
        {
            statusLeft = text;
            if (statusBar != null) statusBar.Invalidate();
        }

        private void ToggleMaximize()
        {
            if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
            else WindowState = FormWindowState.Maximized;
            btnMax.Icon = WindowState == FormWindowState.Maximized ? "restore" : "maximize";
            btnMax.Invalidate();
        }

        private ContextMenuStrip BuildListMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Theme.Font(9f, FontStyle.Regular);
            ToolStripMenuItem open = new ToolStripMenuItem("打开");
            open.Click += delegate { OpenSelected(); };
            ToolStripMenuItem extract = new ToolStripMenuItem("解压到...");
            extract.Click += delegate { ExtractArchive(false); };
            ToolStripMenuItem extractHere = new ToolStripMenuItem("解压到当前文件夹");
            extractHere.Click += delegate { ExtractToArchiveFolder(); };
            ToolStripMenuItem test = new ToolStripMenuItem("测试压缩包");
            test.Click += delegate { TestArchive(); };
            ToolStripMenuItem delete = new ToolStripMenuItem("删除所选文件");
            delete.Click += delegate { DeleteSelected(); };
            ToolStripMenuItem selectAll = new ToolStripMenuItem("全选");
            selectAll.Click += delegate { list.SelectAllItems(true); UpdateStatus(); };
            menu.Items.Add(open);
            menu.Items.Add(extract);
            menu.Items.Add(extractHere);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(test);
            menu.Items.Add(delete);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(selectAll);
            menu.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                bool has = info != null;
                open.Enabled = has;
                extract.Enabled = has;
                extractHere.Enabled = has;
                test.Enabled = has;
                delete.Enabled = has;
                selectAll.Enabled = has;
            };
            return menu;
        }

        private void ExtractToArchiveFolder()
        {
            if (info == null) return;
            List<string> selected = GetCheckedPaths(true);
            string dest = Path.GetDirectoryName(currentArchive);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                ExtractOptions o = new ExtractOptions();
                o.ArchivePath = currentArchive;
                o.Destination = dest;
                o.Password = currentPassword;
                o.OverwriteMode = 0;
                o.Entries.AddRange(selected);
                ProgressDialog pd = new ProgressDialog("正在解压", "正在解压到 " + dest);
                pd.Work = delegate(Action<int> progress, Action<string> status, Func<bool> cancel)
                {
                    return engine.Extract(o, progress, status, cancel);
                };
                pd.ShowDialog(this);
                if (pd.Error != null)
                {
                    ArchiveOperationException ae = pd.Error as ArchiveOperationException;
                    if (ae != null && (ae.NeedsPassword || ae.WrongPassword) && attempt < 1)
                    {
                        using (PasswordDialog dialog = new PasswordDialog(Path.GetFileName(currentArchive), true))
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) return;
                            currentPassword = dialog.Password;
                            continue;
                        }
                    }
                    AppMessageBox.Show(this, "解压失败", pd.Error.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (pd.Result != null && pd.Result.Success)
                {
                    SetStatus("解压完成：" + dest);
                    try { Process.Start("explorer.exe", dest); } catch { }
                }
                return;
            }
        }

        private void List_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete) { DeleteSelected(); e.Handled = true; }
            else if (e.KeyCode == Keys.Enter) { OpenSelected(); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.A)
            {
                list.SelectAllItems(true);
                UpdateStatus();
                e.Handled = true;
            }
        }

        private void MaybePromptPortableMenu()
        {
            if (!settings.Portable || settings.PortableMenuPrompted) return;
            Version os = Environment.OSVersion.Version;
            if (os.Major < 10 || os.Build < 22000) return;
            settings.PortableMenuPrompted = true;
            settings.Save();
            if (ShellIntegration.IsClassicMenu()) return;
            if (AppMessageBox.Show(this, "启用 T-RAR 子菜单", "Windows 11 的新右键菜单不支持第三方二级/三级菜单。\n\n是否启用经典右键菜单，以显示 T-RAR 的子菜单？\n启用后会改变所有文件的右键菜单样式，可随时在设置中关闭。", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                ShellIntegration.SetClassicMenu(true);
                AppMessageBox.Show(this, "已启用", "请重启资源管理器，或注销后重新登录，右键菜单才会生效。", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ProcessStartupArgs()
        {
            if (startupArgs.Length == 0) return;
            if (startupArgs[0] == "--add" && startupArgs.Length > 1)
            {
                List<string> paths = new List<string>();
                for (int i = 1; i < startupArgs.Length; i++) if (File.Exists(startupArgs[i]) || Directory.Exists(startupArgs[i])) paths.Add(startupArgs[i]);
                if (paths.Count > 0) NewArchive(paths);
                return;
            }
            if (startupArgs[0] == "--quick-add" && startupArgs.Length > 1)
            {
                List<string> paths = new List<string>();
                for (int i = 1; i < startupArgs.Length; i++) if (File.Exists(startupArgs[i]) || Directory.Exists(startupArgs[i])) paths.Add(startupArgs[i]);
                if (paths.Count > 0) QuickAdd(paths);
                return;
            }
            if (startupArgs[0] == "--extract-here" && startupArgs.Length > 1)
            {
                if (OpenArchive(startupArgs[1])) BeginInvoke(new Action(delegate { ExtractToArchiveFolder(); }));
                return;
            }
            if (startupArgs[0] == "--extract-ui" && startupArgs.Length > 1)
            {
                if (OpenArchive(startupArgs[1])) BeginInvoke(new Action(delegate { ExtractArchive(false); }));
                return;
            }
            if (startupArgs[0] == "--test" && startupArgs.Length > 1)
            {
                if (OpenArchive(startupArgs[1])) BeginInvoke(new Action(delegate { TestArchive(); }));
                return;
            }
            if (startupArgs[0] == "--view" && startupArgs.Length > 1)
            {
                OpenArchive(startupArgs[1]);
                return;
            }
            if (startupArgs[0] == "--convert" && startupArgs.Length > 1)
            {
                if (OpenArchive(startupArgs[1]))
                {
                    BeginInvoke(new Action(delegate { ConvertArchive(); }));
                }
                return;
            }
            if (startupArgs[0] == "--about")
            {
                BeginInvoke(new Action(delegate { ShowAbout(); }));
                return;
            }
            if (startupArgs[0] == "--settings")
            {
                BeginInvoke(new Action(delegate { ShowSettings(); }));
                return;
            }
            if (startupArgs[0] == "--extract" && startupArgs.Length > 1)
            {
                if (OpenArchive(startupArgs[1]))
                {
                    BeginInvoke(new Action(delegate { ExtractArchive(true); }));
                }
                return;
            }
            if (File.Exists(startupArgs[0]))
            {
                OpenArchive(startupArgs[0]);
            }
        }

        private void EnableFileDrop(Control c)
        {
            c.AllowDrop = true;
            c.DragEnter += MainForm_DragEnter;
            c.DragOver += MainForm_DragEnter;
            c.DragLeave += MainForm_DragLeave;
            c.DragDrop += MainForm_DragDrop;
        }

        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
                if (emptyView != null && info == null) emptyView.DragActive = true;
            }
            else e.Effect = DragDropEffects.None;
        }

        private void MainForm_DragLeave(object sender, EventArgs e)
        {
            if (emptyView != null) emptyView.DragActive = false;
        }

        private void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            if (emptyView != null) emptyView.DragActive = false;
            if (e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (paths == null || paths.Length == 0) return;
            if (info == null)
            {
                if (paths.Length == 1 && File.Exists(paths[0]) && Formats.FromExtension(paths[0]) != ArchiveFormat.Unknown)
                {
                    OpenArchive(paths[0]);
                    return;
                }
                NewArchive(new List<string>(paths));
                return;
            }
            if (AppMessageBox.Show(this, "添加到压缩包", "要将这 " + paths.Length + " 个项目添加到当前压缩包吗？", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            OpenAddDialog(new List<string>(paths));
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84;
            if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
            {
                base.WndProc(ref m);
                if ((int)m.Result == 1)
                {
                    int screenX = (short)((long)m.LParam & 0xFFFF);
                    int screenY = (short)(((long)m.LParam >> 16) & 0xFFFF);
                    Point p = PointToClient(new Point(screenX, screenY));
                    int g = Theme.S(this, 6);
                    bool left = p.X <= g;
                    bool right = p.X >= Width - g;
                    bool top = p.Y <= g;
                    bool bottom = p.Y >= Height - g;
                    if (top && left) m.Result = (IntPtr)13;
                    else if (top && right) m.Result = (IntPtr)14;
                    else if (bottom && left) m.Result = (IntPtr)16;
                    else if (bottom && right) m.Result = (IntPtr)17;
                    else if (left) m.Result = (IntPtr)10;
                    else if (right) m.Result = (IntPtr)11;
                    else if (top) m.Result = (IntPtr)12;
                    else if (bottom) m.Result = (IntPtr)15;
                }
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                settings.WindowMaximized = WindowState == FormWindowState.Maximized;
                if (WindowState == FormWindowState.Normal)
                {
                    settings.WindowWidth = ClientSize.Width;
                    settings.WindowHeight = ClientSize.Height;
                }
                settings.Save();
            }
            catch { }
            if (!string.IsNullOrEmpty(tempRoot))
            {
                try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true); } catch { }
            }
            base.OnFormClosing(e);
        }
    }
}
