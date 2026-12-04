using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using JackyLau.Compressor;

namespace JackyLau.Setup
{
    public class InstallOptions
    {
        public string InstallDir;
        public bool DesktopShortcut = true;
        public bool ContextMenu = true;
        public bool Associate = true;
    }

    public static class Installer
    {
        public const string ProductName = "T-RAR";
        public const string Version = "1.0.0";
        public const string Publisher = "JackyLau";
        public const string UninstallKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\TRAR";
        public const string AppKey = "SOFTWARE\\JackyLau\\T-RAR";
        private const int ContextFlag = 1;

        public static string DefaultInstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "JackyLau", "T-RAR"); }
        }

        public static string ReadInstallDir()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(AppKey))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("InstallDir");
                        if (v != null) return Convert.ToString(v);
                    }
                }
            }
            catch { }
            return null;
        }

        public static bool IsInstalled()
        {
            string dir = ReadInstallDir();
            return !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "T-RAR.exe"));
        }

        public static bool Install(InstallOptions o, Action<int, string> progress, out string error)
        {
            error = "";
            try
            {
                string dir = string.IsNullOrEmpty(o.InstallDir) ? DefaultInstallDir : o.InstallDir;
                dir = Path.GetFullPath(dir);
                if (progress != null) progress(0, "正在准备安装...");
                KillRunningApp();
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                ExtractPayload(dir, progress);
                if (progress != null) progress(92, "正在写入系统集成...");

                string exe = Path.Combine(dir, "T-RAR.exe");
                string uninstaller = Path.Combine(dir, "Uninstall.exe");
                string self = Application.ExecutablePath;
                if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(uninstaller), StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(self, uninstaller, true);
                }

                if (o.DesktopShortcut) CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), ProductName + ".lnk"), exe, "", exe, dir, ProductName);
                string startDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), ProductName);
                if (!Directory.Exists(startDir)) Directory.CreateDirectory(startDir);
                CreateShortcut(Path.Combine(startDir, ProductName + ".lnk"), exe, "", exe, dir, ProductName);
                CreateShortcut(Path.Combine(startDir, "卸载 " + ProductName + ".lnk"), uninstaller, "", uninstaller, dir, "卸载 " + ProductName);

                WriteRegistry(o, dir, exe, uninstaller);
                if (progress != null) progress(100, "安装完成");
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool Uninstall(bool keepSettings, out string error)
        {
            error = "";
            try
            {
                string dir = ReadInstallDir();
                if (string.IsNullOrEmpty(dir)) dir = Path.GetDirectoryName(Application.ExecutablePath);
                KillRunningApp();
                RemoveRegistry();
                RemoveShortcuts();
                if (!keepSettings)
                {
                    try
                    {
                        string cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JackyLau", "T-RAR");
                        if (Directory.Exists(cfg)) Directory.Delete(cfg, true);
                    }
                    catch { }
                }
                ScheduleDirectoryDelete(dir);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void ExtractPayload(string dir, Action<int, string> progress)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream("Payload.zip"))
            {
                if (stream == null) throw new Exception("安装包资源损坏（Payload.zip 未找到）。");
                using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    int total = zip.Entries.Count;
                    int done = 0;
                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        string target = Path.GetFullPath(Path.Combine(dir, entry.FullName.Replace('/', '\\')));
                        if (!target.StartsWith(Path.GetFullPath(dir), StringComparison.OrdinalIgnoreCase))
                            throw new Exception("安装包包含非法路径。");
                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            Directory.CreateDirectory(target);
                        }
                        else
                        {
                            string parent = Path.GetDirectoryName(target);
                            if (!Directory.Exists(parent)) Directory.CreateDirectory(parent);
                            entry.ExtractToFile(target, true);
                        }
                        done++;
                        if (progress != null) progress(5 + done * 85 / Math.Max(1, total), "正在安装：" + entry.FullName);
                    }
                }
            }
        }

        private static void WriteRegistry(InstallOptions o, string dir, string exe, string uninstaller)
        {
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey(AppKey))
            {
                k.SetValue("InstallDir", dir);
                k.SetValue("Version", Version);
                k.SetValue("Installed", 1, RegistryValueKind.DWord);
            }
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", ProductName);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", Publisher);
                k.SetValue("DisplayIcon", exe + ",0");
                k.SetValue("InstallLocation", dir);
                k.SetValue("UninstallString", "\"" + uninstaller + "\"");
                k.SetValue("QuietUninstallString", "\"" + uninstaller + "\" /S");
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("Comments", "JackyLau 桌面压缩工具");
                k.SetValue("EstimatedSize", EstimateSize(dir) / 1024, RegistryValueKind.DWord);
            }

            if (o.ContextMenu) WriteContextMenu(exe, dir);
            else RemoveContextMenu();

            if (o.Associate) WriteAssociations(exe, dir);
            else RemoveAssociations();
            NotifyShell();
        }

        private static void WriteContextMenu(string exe, string dir)
        {
            string appIcon = exe + ",0";
            WriteCompressMenu("SOFTWARE\\Classes\\*\\shell\\TRARCompress", "%1", exe, appIcon);
            WriteCompressMenu("SOFTWARE\\Classes\\Directory\\shell\\TRARCompress", "%1", exe, appIcon);
            WriteCompressMenu("SOFTWARE\\Classes\\Directory\\Background\\shell\\TRARCompress", "%V", exe, appIcon);
            string[] exts = new string[] { ".rar", ".zip", ".7z", ".tar", ".gz", ".bz2", ".xz", ".iso" };
            foreach (string ext in exts)
                WriteArchiveMenu("SOFTWARE\\Classes\\SystemFileAssociations\\" + ext + "\\shell\\TRARExtractMenu", ext, exe, dir);
        }

        private static void WriteCompressMenu(string keyPath, string token, string exe, string icon)
        {
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey(keyPath))
            {
                k.SetValue("", "T-RAR 压缩");
                k.SetValue("MUIVerb", "T-RAR 压缩");
                k.SetValue("ExtendedSubCommandsKey", "T-RAR\\Compress");
                k.SetValue("Icon", icon);
                try { k.DeleteValue("SubCommands", false); } catch { }
                try { k.DeleteSubKeyTree("shell", false); } catch { }
            }
            WriteSubItem("SOFTWARE\\Classes\\T-RAR\\Compress\\shell\\add", "添加到压缩文件...", icon,
                "\"" + exe + "\" --add \"" + token + "\"");
            WriteSubItem("SOFTWARE\\Classes\\T-RAR\\Compress\\shell\\quick", "添加到同名压缩包", icon,
                "\"" + exe + "\" --quick-add \"" + token + "\"");
        }

        private static void WriteArchiveMenu(string keyPath, string ext, string exe, string dir)
        {
            string icon = ArchiveIcon(ext, exe, dir);
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey(keyPath))
            {
                k.SetValue("", "T-RAR 解压");
                k.SetValue("MUIVerb", "T-RAR 解压");
                k.SetValue("ExtendedSubCommandsKey", "T-RAR\\Extract");
                k.SetValue("Icon", icon);
                try { k.DeleteValue("SubCommands", false); } catch { }
                try { k.DeleteSubKeyTree("shell", false); } catch { }
            }
            WriteSubItem("SOFTWARE\\Classes\\T-RAR\\Extract\\shell\\extractui", "解压文件...", icon,
                "\"" + exe + "\" --extract-ui \"%1\"");
            WriteSubItem("SOFTWARE\\Classes\\T-RAR\\Extract\\shell\\extracthere", "解压到当前文件夹", icon,
                "\"" + exe + "\" --extract-here \"%1\"");
            WriteSubItem("SOFTWARE\\Classes\\T-RAR\\Extract\\shell\\extract", "解压到同名文件夹", icon,
                "\"" + exe + "\" --extract \"%1\"");
            WriteSubItem("SOFTWARE\\Classes\\T-RAR\\Extract\\shell\\test", "测试压缩文件", icon,
                "\"" + exe + "\" --test \"%1\"");
        }

        private static void WriteSubItem(string keyPath, string text, string icon, string command)
        {
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey(keyPath))
            {
                k.SetValue("", text);
                k.SetValue("MUIVerb", text);
                k.SetValue("Icon", icon);
            }
            using (RegistryKey c = Registry.LocalMachine.CreateSubKey(keyPath + "\\command"))
            {
                c.SetValue("", command);
            }
        }

        private static string ArchiveIcon(string ext, string exe, string dir)
        {
            string name = "archive-tar.ico";
            if (ext == ".rar") name = "archive-rar.ico";
            else if (ext == ".zip") name = "archive-zip.ico";
            else if (ext == ".7z") name = "archive-7z.ico";
            else if (ext == ".gz") name = "archive-gz.ico";
            else if (ext == ".bz2") name = "archive-bz2.ico";
            else if (ext == ".xz") name = "archive-xz.ico";
            else if (ext == ".iso") name = "archive-iso.ico";
            try
            {
                string p = Path.Combine(dir, "icons", name);
                if (File.Exists(p)) return p;
            }
            catch { }
            return exe + ",0";
        }

        private static void RemoveContextMenu()
        {
            string[] keys = new string[]
            {
                "SOFTWARE\\Classes\\*\\shell\\TRARCompress",
                "SOFTWARE\\Classes\\Directory\\shell\\TRARCompress",
                "SOFTWARE\\Classes\\Directory\\Background\\shell\\TRARCompress",
                "SOFTWARE\\Classes\\*\\shell\\TRARCompress",
                "SOFTWARE\\Classes\\Directory\\shell\\TRARCompress",
                "SOFTWARE\\Classes\\Directory\\Background\\shell\\TRARCompress"
            };
            foreach (string k in keys) DeleteTree(Registry.LocalMachine, k);
            string[] exts = new string[] { ".rar", ".zip", ".7z", ".tar", ".gz", ".bz2", ".xz", ".iso" };
            foreach (string ext in exts)
            {
                DeleteTree(Registry.LocalMachine, "SOFTWARE\\Classes\\SystemFileAssociations\\" + ext + "\\shell\\TRARExtractMenu");
                DeleteTree(Registry.LocalMachine, "SOFTWARE\\Classes\\SystemFileAssociations\\" + ext + "\\shell\\TRARExtract");
                DeleteTree(Registry.LocalMachine, "SOFTWARE\\Classes\\SystemFileAssociations\\" + ext + "\\shell\\TRARExtract");
                DeleteTree(Registry.LocalMachine, "SOFTWARE\\Classes\\SystemFileAssociations\\" + ext + "\\shell\\TRARExtractMenu");
            }
        }

        private static void WriteAssociations(string exe, string dir)
        {
            string[] exts = new string[] { ".rar", ".zip", ".7z", ".tar", ".gz", ".bz2", ".xz", ".iso" };
            using (RegistryKey backup = Registry.LocalMachine.CreateSubKey(AppKey + "\\Backup"))
            {
                string[] names = backup.GetValueNames();
                foreach (string ext in exts)
                {
                    if (Array.IndexOf(names, ext) < 0)
                    {
                        string current = ReadDefault("SOFTWARE\\Classes\\" + ext);
                        backup.SetValue(ext, current ?? "");
                    }
                    string iconKey = ext + ".icon";
                    if (Array.IndexOf(names, iconKey) < 0)
                    {
                        string oldIcon = ReadDefault("SOFTWARE\\Classes\\" + ext + "\\DefaultIcon");
                        backup.SetValue(iconKey, oldIcon ?? "");
                    }
                }
                if (Array.IndexOf(names, "ZipCompressedFolderIcon") < 0)
                {
                    backup.SetValue("ZipCompressedFolderIcon", ReadUserDefault("Software\\Classes\\CompressedFolder\\DefaultIcon") ?? "");
                }
            }
            Association(".rar", "TRAR.Rar", "RAR 压缩包", exe, ArchiveIcon(".rar", exe, dir));
            Association(".zip", "TRAR.Zip", "ZIP 压缩包", exe, ArchiveIcon(".zip", exe, dir));
            Association(".7z", "TRAR.SevenZip", "7Z 压缩包", exe, ArchiveIcon(".7z", exe, dir));
            Association(".tar", "TRAR.Tar", "TAR 归档", exe, ArchiveIcon(".tar", exe, dir));
            Association(".gz", "TRAR.GZip", "GZ 压缩文件", exe, ArchiveIcon(".gz", exe, dir));
            Association(".bz2", "TRAR.BZip2", "BZ2 压缩文件", exe, ArchiveIcon(".bz2", exe, dir));
            Association(".xz", "TRAR.Xz", "XZ 压缩文件", exe, ArchiveIcon(".xz", exe, dir));
            Association(".iso", "TRAR.Iso", "ISO 光盘映像", exe, ArchiveIcon(".iso", exe, dir));
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey("Software\\Classes\\CompressedFolder\\DefaultIcon"))
            {
                k.SetValue("", ArchiveIcon(".zip", exe, dir));
            }
        }

        private static string ReadUserDefault(string keyPath)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(keyPath))
                {
                    return k == null ? null : Convert.ToString(k.GetValue(""));
                }
            }
            catch { return null; }
        }

        private static void Association(string ext, string progId, string label, string exe, string icon)
        {
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey("SOFTWARE\\Classes\\" + progId))
            {
                k.SetValue("", label);
                try { k.DeleteValue("DefaultIcon", false); } catch { }
                using (RegistryKey di = k.CreateSubKey("DefaultIcon"))
                {
                    di.SetValue("", icon);
                }
            }
            using (RegistryKey c = Registry.LocalMachine.CreateSubKey("SOFTWARE\\Classes\\" + progId + "\\shell\\open\\command"))
            {
                c.SetValue("", "\"" + exe + "\" \"%1\"");
            }
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey("SOFTWARE\\Classes\\" + ext))
            {
                k.SetValue("", progId);
                using (RegistryKey di = k.CreateSubKey("DefaultIcon"))
                {
                    di.SetValue("", icon);
                }
            }
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey("SOFTWARE\\Classes\\" + ext + "\\OpenWithProgids"))
            {
                k.SetValue(progId, new byte[0], RegistryValueKind.Binary);
            }
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey("SOFTWARE\\Classes\\SystemFileAssociations\\" + ext + "\\DefaultIcon"))
            {
                k.SetValue("", icon);
            }
        }

        private static string ReadDefault(string keyPath)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(keyPath))
                {
                    return k == null ? null : Convert.ToString(k.GetValue(""));
                }
            }
            catch { return null; }
        }

        private static void RemoveAssociations()
        {
            try
            {
                using (RegistryKey backup = Registry.LocalMachine.OpenSubKey(AppKey + "\\Backup"))
                {
                    if (backup != null)
                    {
                        foreach (string ext in new string[] { ".rar", ".zip", ".7z", ".tar", ".gz", ".bz2", ".xz", ".iso" })
                        {
                            object old = backup.GetValue(ext);
                            object oldIcon = backup.GetValue(ext + ".icon");
                            using (RegistryKey k = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Classes\\" + ext, true))
                            {
                                if (k != null)
                                {
                                    string cur = Convert.ToString(k.GetValue(""));
                                    if (cur != null && cur.StartsWith("TRAR.", StringComparison.OrdinalIgnoreCase))
                                    {
                                        if (old == null || Convert.ToString(old).Length == 0) k.DeleteValue("", false);
                                        else k.SetValue("", Convert.ToString(old));
                                    }
                                    using (RegistryKey di = k.OpenSubKey("DefaultIcon", true))
                                    {
                                        if (di != null)
                                        {
                                            if (oldIcon == null || Convert.ToString(oldIcon).Length == 0) di.DeleteValue("", false);
                                            else di.SetValue("", Convert.ToString(oldIcon));
                                        }
                                    }
                                }
                            }
                            DeleteTree(Registry.LocalMachine, "SOFTWARE\\Classes\\SystemFileAssociations\\" + ext + "\\DefaultIcon");
                        }
                        try
                        {
                            object oldZipIcon = backup.GetValue("ZipCompressedFolderIcon");
                            using (RegistryKey zk = Registry.CurrentUser.OpenSubKey("Software\\Classes\\CompressedFolder\\DefaultIcon", true))
                            {
                                if (zk != null)
                                {
                                    if (oldZipIcon == null || Convert.ToString(oldZipIcon).Length == 0) zk.DeleteValue("", false);
                                    else zk.SetValue("", Convert.ToString(oldZipIcon));
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            DeleteTree(Registry.LocalMachine, "SOFTWARE\\Classes\\T-RAR\\Compress");
            DeleteTree(Registry.LocalMachine, "SOFTWARE\\Classes\\T-RAR\\Extract");
            foreach (string prog in new string[] { "TRAR.Rar", "TRAR.Zip", "TRAR.SevenZip", "TRAR.Tar", "TRAR.GZip", "TRAR.BZip2", "TRAR.Xz", "TRAR.Iso" })
                DeleteTree(Registry.LocalMachine, "SOFTWARE\\Classes\\" + prog);
            DeleteTree(Registry.LocalMachine, AppKey + "\\Backup");
        }

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

        private static void NotifyShell()
        {
            try { SHChangeNotify(0x08000000, 0x1000, IntPtr.Zero, IntPtr.Zero); } catch { }
        }

        private static void RemoveRegistry()
        {
            RemoveContextMenu();
            RemoveAssociations();
            DeleteTree(Registry.LocalMachine, UninstallKey);
            DeleteTree(Registry.LocalMachine, AppKey);
            NotifyShell();
        }

        private static void RemoveShortcuts()
        {
            TryDelete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), ProductName + ".lnk"));
            string startDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), ProductName);
            TryDelete(Path.Combine(startDir, ProductName + ".lnk"));
            TryDelete(Path.Combine(startDir, "卸载 " + ProductName + ".lnk"));
            try { if (Directory.Exists(startDir) && Directory.GetFileSystemEntries(startDir).Length == 0) Directory.Delete(startDir); } catch { }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        private static void DeleteTree(RegistryKey root, string path)
        {
            try { root.DeleteSubKeyTree(path, false); } catch { }
        }

        private static void KillRunningApp()
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName("T-RAR"))
                {
                    try { p.CloseMainWindow(); } catch { }
                }
                Thread.Sleep(400);
                foreach (Process p in Process.GetProcessesByName("T-RAR"))
                {
                    try { if (!p.HasExited) p.Kill(); } catch { }
                }
            }
            catch { }
        }

        private static long EstimateSize(string dir)
        {
            long total = 0;
            try
            {
                foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                {
                    try { total += new FileInfo(f).Length; } catch { }
                }
            }
            catch { }
            return total;
        }

        public static void CreateShortcut(string linkPath, string target, string arguments, string icon, string workingDir, string description)
        {
            try
            {
                string parent = Path.GetDirectoryName(linkPath);
                if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(shellType);
                object link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { linkPath });
                Type linkType = link.GetType();
                linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { target });
                linkType.InvokeMember("Arguments", BindingFlags.SetProperty, null, link, new object[] { arguments ?? "" });
                linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { workingDir ?? "" });
                linkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { icon ?? "" });
                linkType.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { description ?? "" });
                linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            catch { }
        }

        private static void ScheduleDirectoryDelete(string dir)
        {
            try
            {
                if (string.IsNullOrEmpty(dir)) return;
                string temp = Path.GetTempFileName() + ".cmd";
                string script = "@echo off\r\ntimeout /t 2 /nobreak >nul\r\nrmdir /s /q \"" + dir + "\"\r\ndel /f /q \"" + temp + "\"\r\n";
                File.WriteAllText(temp, script, Encoding.Default);
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + temp + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch { }
        }
    }

    public class SetupProgress : Control
    {
        private int value;
        public int Value { get { return value; } set { this.value = Math.Max(0, Math.Min(100, value)); Invalidate(); } }
        public SetupProgress()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 10;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            Rectangle r = new Rectangle(0, 0, Width, Height);
            Theme.FillRound(g, Color.FromArgb(233, 237, 242), r, Height / 2);
            if (value > 0)
            {
                int w = Math.Max(Height, Width * value / 100);
                using (GraphicsPath p = Theme.RoundRect(new Rectangle(0, 0, w, Height), Height / 2))
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, w, Height), Theme.PrimaryHover, Theme.PrimaryDark, 0f))
                    g.FillPath(b, p);
            }
        }
    }

    public class SetupForm : Form
    {
        private Panel left;
        private Panel right;
        private Panel pageWelcome;
        private Panel pageOptions;
        private Panel pageProgress;
        private Panel pageFinish;
        private Panel nav;
        private InputBox pathBox;
        private CheckBox acceptBox;
        private CheckBox desktopBox;
        private CheckBox contextBox;
        private CheckBox assocBox;
        private CheckBox startBox;
        private AppButton nextButton;
        private AppButton backButton;
        private AppButton cancelButton;
        private Label progressStatus;
        private SetupProgress progressBar;
        private Label progressPercent;
        private bool installing;
        private bool installed;
        private string installedDir;

        public SetupForm()
        {
            Text = "T-RAR 安装程序";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(760, 520);
            BackColor = Color.White;
            Font = Theme.UIFont;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildLeft();
            BuildRight();
            BuildPages();
            BuildNav();
            ShowPage(pageWelcome);
            Paint += SetupForm_Paint;
            MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && e.Y < 42) WindowDrag();
            };
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private void WindowDrag()
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int v = 2;
                DwmSetWindowAttribute(Handle, 33, ref v, sizeof(int));
            }
            catch { }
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

        private void SetupForm_Paint(object sender, PaintEventArgs e)
        {
            using (Pen p = new Pen(Theme.Border, 1)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            using (Font f = Theme.Font(9.5f, FontStyle.Bold))
            {
                TextRenderer.DrawText(e.Graphics, "T-RAR  ·  安装程序", f, new Rectangle(24, 0, 400, 42), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private void BuildLeft()
        {
            left = new Panel();
            left.SetBounds(0, 0, 230, 520);
            left.Paint += Left_Paint;
            Controls.Add(left);

            WindowButton close = new WindowButton();
            close.Icon = "close";
            close.CloseButton = true;
            close.Size = new Size(40, 38);
            close.Location = new Point(ClientSize.Width - 40, 2);
            close.Click += delegate { if (!installing) Close(); };
            Controls.Add(close);
            close.BringToFront();
        }

        private void Left_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.SetHighQuality(g);
            Rectangle r = left.ClientRectangle;
            using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(34, 180, 95), Color.FromArgb(10, 120, 55), 90f))
                g.FillRectangle(b, r);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(14, 255, 255, 255)))
                g.FillEllipse(b, -60, 340, 300, 300);
            Rectangle logo = new Rectangle(28, 38, 54, 54);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, logo);
            VectorIcons.Draw(g, "archive", new Rectangle(41, 51, 28, 28), Theme.PrimaryDark, 1.7f);
            using (Font f = Theme.Font(13.5f, FontStyle.Bold))
                TextRenderer.DrawText(g, "T-RAR", f, new Rectangle(28, 108, 195, 32), Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            using (Font f = Theme.Font(9f, FontStyle.Regular))
                TextRenderer.DrawText(g, "JackyLau · 桌面压缩工具", f, new Rectangle(28, 142, 190, 22), Color.FromArgb(220, 255, 235), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            using (Font f = Theme.Font(8.5f, FontStyle.Regular))
                TextRenderer.DrawText(g, "版本 " + Installer.Version, f, new Rectangle(28, 174, 190, 20), Color.FromArgb(205, 245, 220), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            string[] lines = new string[] { "RAR / ZIP / 7Z", "TAR / GZ / BZ2 / XZ", "安全、纯净、无广告" };
            int y = 235;
            using (Font f = Theme.Font(9f, FontStyle.Regular))
            {
                foreach (string line in lines)
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(160, 255, 210))) g.FillEllipse(b, 28, y + 8, 5, 5);
                    TextRenderer.DrawText(g, line, f, new Rectangle(40, y, 180, 22), Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    y += 28;
                }
            }
            using (Font f = Theme.Font(7.8f, FontStyle.Regular))
            {
                TextRenderer.DrawText(g, "© 2026 JackyLau", f, new Rectangle(20, 478, 200, 20), Color.FromArgb(200, 240, 215),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, "版权所有", f, new Rectangle(20, 494, 200, 18), Color.FromArgb(190, 235, 205),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private void BuildRight()
        {
            right = new Panel();
            right.SetBounds(230, 42, 530, 416);
            right.BackColor = Color.White;
            Controls.Add(right);
        }

        private void BuildPages()
        {
            pageWelcome = MakePage();
            pageOptions = MakePage();
            pageProgress = MakePage();
            pageFinish = MakePage();
            BuildWelcome();
            BuildOptions();
            BuildProgress();
            BuildFinish();
        }

        private Panel MakePage()
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;
            p.BackColor = Color.White;
            p.Visible = false;
            right.Controls.Add(p);
            return p;
        }

        private Label Heading(string text, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.Font(16f, FontStyle.Bold);
            l.ForeColor = Theme.Text;
            l.BackColor = Color.White;
            l.SetBounds(36, y, 450, 36);
            l.TextAlign = ContentAlignment.TopLeft;
            return l;
        }

        private Label BodyText(string text, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.Font(9f, FontStyle.Regular);
            l.ForeColor = Theme.SubText;
            l.BackColor = Color.White;
            l.SetBounds(x, y, w, h);
            return l;
        }

        private void BuildWelcome()
        {
            pageWelcome.Controls.Add(Heading("安装 T-RAR", 28));
            pageWelcome.Controls.Add(BodyText("一款由 JackyLau 出品的桌面压缩工具，支持 RAR、ZIP、7Z、TAR、GZ、BZ2、XZ 等格式。", 36, 70, 450, 44));

            Label features = BodyText("· 默认 RAR5 原生压缩（librar5.dll）\r\n· 支持密码、分卷、恢复记录、固实压缩\r\n· 兼容 ZIP / 7Z / TAR，无需 WinRAR", 36, 116, 450, 66);
            features.ForeColor = Theme.Text;
            pageWelcome.Controls.Add(features);

            Label licLabel = new Label();
            licLabel.Text = "许可协议";
            licLabel.Font = Theme.Font(8.5f, FontStyle.Bold);
            licLabel.ForeColor = Theme.SubText;
            licLabel.SetBounds(36, 190, 200, 20);
            pageWelcome.Controls.Add(licLabel);

            TextBox license = new TextBox();
            license.Multiline = true;
            license.ReadOnly = true;
            license.ScrollBars = ScrollBars.Vertical;
            license.BorderStyle = BorderStyle.FixedSingle;
            license.Font = Theme.Font(8.3f, FontStyle.Regular);
            license.BackColor = Color.FromArgb(249, 250, 251);
            license.ForeColor = Theme.SubText;
            license.Text = "T-RAR 最终用户许可协议\r\n\r\n1. 本软件版权归 JackyLau 所有。\r\n2. 未经版权所有者书面许可，不得对外分发、销售或用于商业用途。\r\n\r\n安装即表示您已阅读并同意上述条款。";
            license.SetBounds(36, 212, 458, 120);
            pageWelcome.Controls.Add(license);

            acceptBox = new CheckBox();
            acceptBox.Text = "我已阅读并接受上述许可协议";
            acceptBox.Font = Theme.Font(8.8f, FontStyle.Regular);
            acceptBox.ForeColor = Theme.Text;
            acceptBox.SetBounds(36, 344, 300, 22);
            acceptBox.CheckedChanged += delegate { UpdateNav(); };
            pageWelcome.Controls.Add(acceptBox);
        }

        private void BuildOptions()
        {
            pageOptions.Controls.Add(Heading("选择安装位置", 28));
            pageOptions.Controls.Add(BodyText("安装程序将把程序文件、7-Zip 解压引擎和卸载程序安装到以下目录。", 36, 68, 458, 40));

            Label lp = new Label();
            lp.Text = "安装目录";
            lp.Font = Theme.Font(8.5f, FontStyle.Regular);
            lp.ForeColor = Theme.SubText;
            lp.SetBounds(36, 112, 100, 20);
            pageOptions.Controls.Add(lp);

            pathBox = new InputBox();
            pathBox.Text = Installer.IsInstalled() ? Installer.ReadInstallDir() : Installer.DefaultInstallDir;
            pathBox.SetBounds(36, 134, 372, 34);
            pageOptions.Controls.Add(pathBox);

            AppButton browse = new AppButton();
            browse.Text = "浏览...";
            browse.SetBounds(416, 134, 78, 34);
            browse.Click += delegate
            {
                FolderBrowserDialog dlg = new FolderBrowserDialog();
                dlg.Description = "选择安装目录";
                dlg.SelectedPath = pathBox.Text;
                if (dlg.ShowDialog(this) == DialogResult.OK) pathBox.Text = dlg.SelectedPath;
            };
            pageOptions.Controls.Add(browse);

            desktopBox = MakeCheck("创建桌面快捷方式", 36, 186, 220, true);
            contextBox = MakeCheck("添加资源管理器右键菜单", 36, 214, 260, true);
            assocBox = MakeCheck("关联压缩包并使用 T-RAR 图标", 36, 242, 330, true);
            pageOptions.Controls.Add(desktopBox);
            pageOptions.Controls.Add(contextBox);
            pageOptions.Controls.Add(assocBox);

            Label note = BodyText("提示：RAR 使用 T-RAR 原生 RAR5 压缩引擎（librar5.dll），无需安装 WinRAR；支持压缩级别、密码、分卷和恢复记录。", 36, 286, 450, 44);
            note.ForeColor = Theme.Muted;
            pageOptions.Controls.Add(note);

            Label space = new Label();
            space.Text = "安装大小约 3 MB  ·  安装需要管理员权限";
            space.Font = Theme.Font(8f, FontStyle.Regular);
            space.ForeColor = Theme.Muted;
            space.SetBounds(36, 342, 450, 20);
            pageOptions.Controls.Add(space);
        }

        private CheckBox MakeCheck(string text, int x, int y, int w, bool check)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.Font = Theme.Font(8.8f, FontStyle.Regular);
            c.ForeColor = Theme.Text;
            c.Checked = check;
            c.SetBounds(x, y, w, 22);
            return c;
        }

        private void BuildProgress()
        {
            pageProgress.Controls.Add(Heading("正在安装", 28));
            progressStatus = BodyText("正在准备安装...", 36, 84, 450, 24);
            progressStatus.ForeColor = Theme.Text;
            pageProgress.Controls.Add(progressStatus);

            progressBar = new SetupProgress();
            progressBar.SetBounds(36, 120, 458, 10);
            pageProgress.Controls.Add(progressBar);

            progressPercent = new Label();
            progressPercent.Text = "0%";
            progressPercent.Font = Theme.Font(8.5f, FontStyle.Regular);
            progressPercent.ForeColor = Theme.SubText;
            progressPercent.TextAlign = ContentAlignment.MiddleRight;
            progressPercent.SetBounds(404, 136, 90, 18);
            pageProgress.Controls.Add(progressPercent);

            Label hint = BodyText("安装过程中请勿关闭窗口。", 36, 180, 450, 20);
            hint.ForeColor = Theme.Muted;
            pageProgress.Controls.Add(hint);
        }

        private void BuildFinish()
        {
            Panel check = new Panel();
            check.SetBounds(36, 30, 56, 56);
            check.Paint += delegate(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.SetHighQuality(g);
                using (SolidBrush b = new SolidBrush(Theme.PrimarySoft)) g.FillEllipse(b, 0, 0, 56, 56);
                using (Pen p = new Pen(Theme.Primary, 3f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLine(p, 15, 29, 24, 38);
                    g.DrawLine(p, 24, 38, 41, 19);
                }
            };
            pageFinish.Controls.Add(check);
            Label title = Heading("安装完成", 96);
            pageFinish.Controls.Add(title);
            Label msg = BodyText("T-RAR 已成功安装到您的电脑。\r\n您可以通过桌面快捷方式、开始菜单或右键菜单启动。", 36, 140, 458, 50);
            pageFinish.Controls.Add(msg);

            startBox = MakeCheck("立即启动 T-RAR", 36, 210, 300, true);
            pageFinish.Controls.Add(startBox);

            Label note = BodyText("提示：T-RAR 原生 RAR5 引擎已支持压缩，不需要 WinRAR。", 36, 252, 450, 44);
            note.ForeColor = Theme.Muted;
            pageFinish.Controls.Add(note);
        }

        private void BuildNav()
        {
            nav = new Panel();
            nav.SetBounds(230, 458, 530, 62);
            nav.BackColor = Color.FromArgb(250, 251, 252);
            nav.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border, 1)) e.Graphics.DrawLine(p, 0, 0, nav.Width, 0);
            };
            Controls.Add(nav);

            cancelButton = new AppButton();
            cancelButton.Text = "取消";
            cancelButton.SetBounds(430, 14, 80, 34);
            cancelButton.Click += delegate { if (!installing) Close(); };
            nav.Controls.Add(cancelButton);

            backButton = new AppButton();
            backButton.Text = "上一步";
            backButton.SetBounds(338, 14, 80, 34);
            backButton.Click += delegate { if (!installing) ShowPage(pageWelcome); };
            nav.Controls.Add(backButton);

            nextButton = new AppButton();
            nextButton.Text = "下一步";
            nextButton.Primary = true;
            nextButton.SetBounds(246, 14, 84, 34);
            nextButton.Click += delegate { OnNext(); };
            nav.Controls.Add(nextButton);
        }

        private void ShowPage(Panel page)
        {
            pageWelcome.Visible = page == pageWelcome;
            pageOptions.Visible = page == pageOptions;
            pageProgress.Visible = page == pageProgress;
            pageFinish.Visible = page == pageFinish;
            if (page == pageWelcome)
            {
                backButton.Visible = false;
                cancelButton.Visible = true;
                nextButton.Visible = true;
                nextButton.Text = "下一步";
                nextButton.Enabled = acceptBox.Checked;
            }
            else if (page == pageOptions)
            {
                backButton.Visible = true;
                cancelButton.Visible = true;
                nextButton.Visible = true;
                nextButton.Text = "安装";
                nextButton.Enabled = true;
            }
            else if (page == pageProgress)
            {
                backButton.Visible = false;
                cancelButton.Visible = false;
                nextButton.Visible = false;
            }
            else if (page == pageFinish)
            {
                backButton.Visible = false;
                cancelButton.Visible = false;
                nextButton.Visible = true;
                nextButton.Text = "完成";
                nextButton.Enabled = true;
            }
        }

        private void UpdateNav()
        {
            if (pageWelcome.Visible) nextButton.Enabled = acceptBox.Checked;
        }

        private void OnNext()
        {
            if (pageWelcome.Visible)
            {
                if (!acceptBox.Checked) return;
                ShowPage(pageOptions);
                return;
            }
            if (pageOptions.Visible)
            {
                StartInstall();
                return;
            }
            if (pageFinish.Visible)
            {
                if (startBox.Checked)
                {
                    try { Process.Start(new ProcessStartInfo(Path.Combine(installedDir, "T-RAR.exe")) { UseShellExecute = true }); } catch { }
                }
                Close();
            }
        }

        private void StartInstall()
        {
            string dir = pathBox.Text.Trim();
            if (string.IsNullOrEmpty(dir))
            {
                MessageBox.Show(this, "请选择安装目录。", "T-RAR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            InstallOptions o = new InstallOptions();
            o.InstallDir = dir;
            o.DesktopShortcut = desktopBox.Checked;
            o.ContextMenu = contextBox.Checked;
            o.Associate = assocBox.Checked;

            installing = true;
            ShowPage(pageProgress);
            progressBar.Value = 0;
            progressPercent.Text = "0%";
            progressStatus.Text = "正在准备安装...";
            Thread t = new Thread(delegate()
            {
                string error;
                bool ok = Installer.Install(o, delegate(int p, string s)
                {
                    SafeInvoke(delegate
                    {
                        progressBar.Value = p;
                        progressPercent.Text = p + "%";
                        progressStatus.Text = s;
                    });
                }, out error);
                SafeInvoke(delegate
                {
                    installing = false;
                    if (ok)
                    {
                        installed = true;
                        installedDir = dir;
                        progressBar.Value = 100;
                        progressPercent.Text = "100%";
                        ShowPage(pageFinish);
                    }
                    else
                    {
                        MessageBox.Show(this, "安装失败：\r\n" + error, "T-RAR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        ShowPage(pageOptions);
                    }
                });
            });
            t.IsBackground = true;
            t.Start();
        }

        private void SafeInvoke(Action a)
        {
            try
            {
                if (IsDisposed) return;
                if (InvokeRequired) BeginInvoke(a);
                else a();
            }
            catch { }
        }
    }

    public class UninstallForm : Form
    {
        private CheckBox keepBox;
        private bool uninstalling;
        public UninstallForm()
        {
            Text = "卸载 T-RAR";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(520, 320);
            BackColor = Color.White;
            Font = Theme.UIFont;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;

            Label title = new Label();
            title.Text = "卸载 T-RAR";
            title.Font = Theme.Font(15f, FontStyle.Bold);
            title.ForeColor = Theme.Text;
            title.SetBounds(26, 24, 460, 30);
            Controls.Add(title);

            Label msg = new Label();
            msg.Text = "将从本机移除 T-RAR 及其右键菜单、快捷方式。\r\n\r\n" + (Installer.IsInstalled() ? ("安装目录：" + Installer.ReadInstallDir()) : "未检测到已安装的 T-RAR。");
            msg.Font = Theme.Font(9f, FontStyle.Regular);
            msg.ForeColor = Theme.SubText;
            msg.SetBounds(26, 70, 460, 70);
            Controls.Add(msg);

            keepBox = new CheckBox();
            keepBox.Text = "保留我的设置和最近打开记录";
            keepBox.Font = Theme.Font(8.8f, FontStyle.Regular);
            keepBox.Checked = true;
            keepBox.SetBounds(26, 150, 300, 22);
            Controls.Add(keepBox);

            AppButton cancel = new AppButton();
            cancel.Text = "取消";
            cancel.SetBounds(390, 250, 92, 36);
            cancel.Click += delegate { Close(); };
            Controls.Add(cancel);

            AppButton uninstall = new AppButton();
            uninstall.Text = "卸载";
            uninstall.Primary = true;
            uninstall.SetBounds(288, 250, 92, 36);
            uninstall.Click += delegate { DoUninstall(); };
            Controls.Add(uninstall);
        }

        private void DoUninstall()
        {
            if (uninstalling) return;
            uninstalling = true;
            string error;
            bool ok = Installer.Uninstall(keepBox.Checked, out error);
            uninstalling = false;
            if (ok)
            {
                MessageBox.Show(this, "T-RAR 已卸载。\r\n\r\n感谢您的使用。", "T-RAR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            else
            {
                MessageBox.Show(this, "卸载失败：\r\n" + error, "T-RAR", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool silent = false;
            bool uninstall = false;
            string dir = null;
            foreach (string a in args)
            {
                string x = a.ToLowerInvariant();
                if (x == "/s" || x == "-s") silent = true;
                else if (x == "/uninstall" || x == "-uninstall") uninstall = true;
                else if (x.StartsWith("/dir=")) dir = a.Substring(5).Trim('"');
                else if (x.StartsWith("/d=")) dir = a.Substring(3).Trim('"');
            }
            string exeName = Path.GetFileNameWithoutExtension(Application.ExecutablePath);
            if (string.Equals(exeName, "Uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;

            if (uninstall)
            {
                if (silent)
                {
                    string error;
                    bool ok = Installer.Uninstall(true, out error);
                    return ok ? 0 : 1;
                }
                Application.Run(new UninstallForm());
                return 0;
            }

            if (silent)
            {
                InstallOptions o = new InstallOptions();
                o.InstallDir = dir;
                string error;
                bool ok = Installer.Install(o, null, out error);
                try
                {
                    File.AppendAllText(Path.Combine(Path.GetTempPath(), "T-RAR-Setup.log"),
                        DateTime.Now + " silent install dir=" + (dir ?? Installer.DefaultInstallDir) + " ok=" + ok + " error=" + error + "\r\n");
                }
                catch { }
                return ok ? 0 : 1;
            }

            Application.Run(new SetupForm());
            return 0;
        }
    }
}
