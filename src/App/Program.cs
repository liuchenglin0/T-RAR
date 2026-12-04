using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace JackyLau.Compressor
{
    public static class ShellIntegration
    {
        private const string CompressKey = "TRARCompress";
        private const string ExtractMenuKey = "TRARExtractMenu";
        private static readonly string[] Exts = new string[] { ".rar", ".zip", ".7z", ".tar", ".gz", ".bz2", ".xz", ".iso" };

        public static bool IsInstalled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Classes\\*\\shell\\" + CompressKey))
                    return k != null;
            }
            catch { return false; }
        }

        private const string ClassicMenuKey = "Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32";

        public static bool IsClassicMenu()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(ClassicMenuKey)) return k != null;
            }
            catch { return false; }
        }

        public static void SetClassicMenu(bool enabled)
        {
            try
            {
                if (enabled)
                {
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(ClassicMenuKey))
                    {
                        k.SetValue("", "");
                    }
                }
                else
                {
                    try { Registry.CurrentUser.DeleteSubKeyTree("Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}", false); } catch { }
                }
                NotifyShell();
            }
            catch { }
        }

        public static bool Install(out string error)
        {
            error = "";
            try
            {
                string exe = Application.ExecutablePath;
                string appIcon = exe + ",0";
                WriteCompressMenu("Software\\Classes\\*\\shell\\" + CompressKey, "%1", exe, appIcon);
                WriteCompressMenu("Software\\Classes\\Directory\\shell\\" + CompressKey, "%1", exe, appIcon);
                WriteCompressMenu("Software\\Classes\\Directory\\Background\\shell\\" + CompressKey, "%V", exe, appIcon);
                foreach (string ext in Exts)
                {
                    WriteArchiveMenu(ext, IconFor(ext, exe), exe);
                }
                WriteAssociations(exe);
                NotifyShell();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void WriteCompressMenu(string keyPath, string token, string exe, string icon)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath))
            {
                key.SetValue("", "T-RAR 压缩");
                key.SetValue("MUIVerb", "T-RAR 压缩");
                key.SetValue("ExtendedSubCommandsKey", "T-RAR\\Compress");
                key.SetValue("Icon", icon);
                try { key.DeleteValue("SubCommands", false); } catch { }
                try { key.DeleteSubKeyTree("shell", false); } catch { }
            }
            WriteChild("Software\\Classes\\T-RAR\\Compress\\shell\\add", "添加到压缩文件...", icon,
                "\"" + exe + "\" --add \"" + token + "\"");
            WriteChild("Software\\Classes\\T-RAR\\Compress\\shell\\quick", "添加到同名压缩包", icon,
                "\"" + exe + "\" --quick-add \"" + token + "\"");
        }

        private static void WriteArchiveMenu(string ext, string icon, string exe)
        {
            string keyPath = "Software\\Classes\\SystemFileAssociations\\" + ext + "\\shell\\" + ExtractMenuKey;
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath))
            {
                key.SetValue("", "T-RAR 解压");
                key.SetValue("MUIVerb", "T-RAR 解压");
                key.SetValue("ExtendedSubCommandsKey", "T-RAR\\Extract");
                key.SetValue("Icon", icon);
                try { key.DeleteValue("SubCommands", false); } catch { }
                try { key.DeleteSubKeyTree("shell", false); } catch { }
            }
            WriteChild("Software\\Classes\\T-RAR\\Extract\\shell\\extractui", "解压文件...", icon,
                "\"" + exe + "\" --extract-ui \"%1\"");
            WriteChild("Software\\Classes\\T-RAR\\Extract\\shell\\extracthere", "解压到当前文件夹", icon,
                "\"" + exe + "\" --extract-here \"%1\"");
            WriteChild("Software\\Classes\\T-RAR\\Extract\\shell\\extract", "解压到同名文件夹", icon,
                "\"" + exe + "\" --extract \"%1\"");
            WriteChild("Software\\Classes\\T-RAR\\Extract\\shell\\test", "测试压缩文件", icon,
                "\"" + exe + "\" --test \"%1\"");
        }

        private static void WriteChild(string keyPath, string text, string icon, string command)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath))
            {
                key.SetValue("", text);
                key.SetValue("MUIVerb", text);
                key.SetValue("Icon", icon);
            }
            using (RegistryKey cmd = Registry.CurrentUser.CreateSubKey(keyPath + "\\command"))
            {
                cmd.SetValue("", command);
            }
        }

        private static string IconFor(string ext, string exe)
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
                string p = Path.Combine(Application.StartupPath, "icons", name);
                if (File.Exists(p)) return p;
            }
            catch { }
            return exe + ",0";
        }

        private static void WriteAssociations(string exe)
        {
            string[] exts = new string[] { ".rar", ".zip", ".7z", ".tar", ".gz", ".bz2", ".xz", ".iso" };
            try
            {
                using (RegistryKey backup = Registry.CurrentUser.CreateSubKey("Software\\JackyLau\\T-RAR\\Backup"))
                {
                    string[] names = backup.GetValueNames();
                    foreach (string ext in exts)
                    {
                        if (Array.IndexOf(names, ext) < 0)
                        {
                            string current = ReadDefault("Software\\Classes\\" + ext);
                            backup.SetValue(ext, current ?? "");
                        }
                        string iconKey = ext + ".icon";
                        if (Array.IndexOf(names, iconKey) < 0)
                        {
                            string oldIcon = ReadDefault("Software\\Classes\\" + ext + "\\DefaultIcon");
                            backup.SetValue(iconKey, oldIcon ?? "");
                        }
                    }
                    if (Array.IndexOf(names, "ZipCompressedFolderIcon") < 0)
                    {
                        string oldZipIcon = ReadDefault("Software\\Classes\\CompressedFolder\\DefaultIcon");
                        backup.SetValue("ZipCompressedFolderIcon", oldZipIcon ?? "");
                    }
                }
            }
            catch { }
            Association(".rar", "TRAR.Rar", "RAR 压缩包", exe, IconFor(".rar", exe));
            Association(".zip", "TRAR.Zip", "ZIP 压缩包", exe, IconFor(".zip", exe));
            Association(".7z", "TRAR.SevenZip", "7Z 压缩包", exe, IconFor(".7z", exe));
            Association(".tar", "TRAR.Tar", "TAR 归档", exe, IconFor(".tar", exe));
            Association(".gz", "TRAR.GZip", "GZ 压缩文件", exe, IconFor(".gz", exe));
            Association(".bz2", "TRAR.BZip2", "BZ2 压缩文件", exe, IconFor(".bz2", exe));
            Association(".xz", "TRAR.Xz", "XZ 压缩文件", exe, IconFor(".xz", exe));
            Association(".iso", "TRAR.Iso", "ISO 光盘映像", exe, IconFor(".iso", exe));
            WriteZipIconOverride(IconFor(".zip", exe));
        }

        private static void WriteZipIconOverride(string icon)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey("Software\\Classes\\CompressedFolder\\DefaultIcon"))
            {
                k.SetValue("", icon);
            }
        }

        private static void Association(string ext, string progId, string label, string exe, string icon)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey("Software\\Classes\\" + progId))
            {
                k.SetValue("", label);
                try { k.DeleteValue("DefaultIcon", false); } catch { }
                using (RegistryKey di = k.CreateSubKey("DefaultIcon"))
                {
                    di.SetValue("", icon);
                }
            }
            using (RegistryKey c = Registry.CurrentUser.CreateSubKey("Software\\Classes\\" + progId + "\\shell\\open\\command"))
            {
                c.SetValue("", "\"" + exe + "\" \"%1\"");
            }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey("Software\\Classes\\" + ext))
            {
                k.SetValue("", progId);
                using (RegistryKey di = k.CreateSubKey("DefaultIcon"))
                {
                    di.SetValue("", icon);
                }
            }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey("Software\\Classes\\" + ext + "\\OpenWithProgids"))
            {
                k.SetValue(progId, new byte[0], RegistryValueKind.Binary);
            }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey("Software\\Classes\\SystemFileAssociations\\" + ext + "\\DefaultIcon"))
            {
                k.SetValue("", icon);
            }
        }

        private static string ReadDefault(string keyPath)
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

        private static void RestoreAssociations()
        {
            try
            {
                using (RegistryKey backup = Registry.CurrentUser.OpenSubKey("Software\\JackyLau\\T-RAR\\Backup"))
                {
                    if (backup != null)
                    {
                        foreach (string ext in Exts)
                        {
                            object old = backup.GetValue(ext);
                            object oldIcon = backup.GetValue(ext + ".icon");
                            using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Classes\\" + ext, true))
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
                            TryDeleteTree(Registry.CurrentUser, "Software\\Classes\\SystemFileAssociations\\" + ext + "\\DefaultIcon");
                        }
                    }
                }
            }
            catch { }
            try
            {
                using (RegistryKey backup = Registry.CurrentUser.OpenSubKey("Software\\JackyLau\\T-RAR\\Backup"))
                {
                    object oldZipIcon = backup == null ? null : backup.GetValue("ZipCompressedFolderIcon");
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Classes\\CompressedFolder\\DefaultIcon", true))
                    {
                        if (k != null)
                        {
                            if (oldZipIcon == null || Convert.ToString(oldZipIcon).Length == 0) k.DeleteValue("", false);
                            else k.SetValue("", Convert.ToString(oldZipIcon));
                        }
                    }
                }
            }
            catch { }
            TryDeleteTree(Registry.CurrentUser, "Software\\Classes\\T-RAR\\Compress");
            TryDeleteTree(Registry.CurrentUser, "Software\\Classes\\T-RAR\\Extract");
            foreach (string prog in new string[] { "TRAR.Rar", "TRAR.Zip", "TRAR.SevenZip", "TRAR.Tar", "TRAR.GZip", "TRAR.BZip2", "TRAR.Xz", "TRAR.Iso" })
                TryDeleteTree(Registry.CurrentUser, "Software\\Classes\\" + prog);
            TryDeleteTree(Registry.CurrentUser, "Software\\JackyLau\\T-RAR\\Backup");
        }

        public static bool Uninstall(out string error)
        {
            error = "";
            try
            {
                string[] keys = new string[]
                {
                    "Software\\Classes\\*\\shell\\" + CompressKey,
                    "Software\\Classes\\Directory\\shell\\" + CompressKey,
                    "Software\\Classes\\Directory\\Background\\shell\\" + CompressKey
                };
                foreach (string k in keys) TryDeleteTree(Registry.CurrentUser, k);
                foreach (string ext in Exts)
                {
                    TryDeleteTree(Registry.CurrentUser, "Software\\Classes\\SystemFileAssociations\\" + ext + "\\shell\\" + ExtractMenuKey);
                    TryDeleteTree(Registry.CurrentUser, "Software\\Classes\\SystemFileAssociations\\" + ext + "\\shell\\TRARExtract");
                    TryDeleteTree(Registry.CurrentUser, "Software\\Classes\\SystemFileAssociations\\" + ext + "\\shell\\TRARExtract");
                    TryDeleteTree(Registry.CurrentUser, "Software\\Classes\\SystemFileAssociations\\" + ext + "\\shell\\TRARExtractMenu");
                }
                RestoreAssociations();
                NotifyShell();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void TryDeleteTree(RegistryKey root, string path)
        {
            try { root.DeleteSubKeyTree(path, false); } catch { }
        }

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

        private static void NotifyShell()
        {
            try { SHChangeNotify(0x08000000, 0x1000, IntPtr.Zero, IntPtr.Zero); } catch { }
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                try
                {
                    string log = Path.Combine(Path.GetTempPath(), "T-RAR-error.log");
                    File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + e.Exception.ToString() + "\r\n\r\n");
                    MessageBox.Show(e.Exception.Message + "\n\n错误日志：" + log, "T-RAR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                try
                {
                    Exception ex = e.ExceptionObject as Exception;
                    string log = Path.Combine(Path.GetTempPath(), "T-RAR-error.log");
                    File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + (ex == null ? "unknown" : ex.ToString()) + "\r\n\r\n");
                    MessageBox.Show(ex == null ? "发生未知错误" : ex.Message, "T-RAR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            };

            if (args.Length > 0 && args[0] == "--register-shell")
            {
                string error;
                bool ok = ShellIntegration.Install(out error);
                MessageBox.Show(ok ? "已注册 JackyLau 右键菜单和压缩包图标（当前用户）。" : ("注册失败：" + error),
                    "T-RAR", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);
                return ok ? 0 : 1;
            }
            if (args.Length > 0 && args[0] == "--unregister-shell")
            {
                string error;
                bool ok = ShellIntegration.Uninstall(out error);
                MessageBox.Show(ok ? "已移除 JackyLau 右键菜单和压缩包图标。" : ("移除失败：" + error),
                    "T-RAR", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);
                return ok ? 0 : 1;
            }
            if (args.Length > 0 && args[0] == "--version")
            {
                MessageBox.Show("T-RAR 1.0.0\n© 2026 JackyLau", "T-RAR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            AppSettings settings = AppSettings.Load();
            if (!Directory.Exists(settings.ConfigDir))
            {
                try { Directory.CreateDirectory(settings.ConfigDir); } catch { }
            }
            string seven = ArchiveEngine.FindSevenZip(settings.SevenZipPath);
            ArchiveEngine engine = new ArchiveEngine(seven);
            Application.Run(new MainForm(settings, engine, args));
            return 0;
        }
    }
}
