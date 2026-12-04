using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace JackyLau.Compressor
{
    public class ArchiveEngine
    {
        public string SevenZipPath;

        public ArchiveEngine(string sevenZipPath)
        {
            SevenZipPath = sevenZipPath;
        }

        public bool HasSevenZip { get { return !string.IsNullOrEmpty(SevenZipPath) && File.Exists(SevenZipPath); } }
        public bool HasRarNative { get { return Rar5Native.Available; } }

        public static string FindSevenZip(string overridePath)
        {
            if (!string.IsNullOrEmpty(overridePath) && File.Exists(overridePath)) return overridePath;
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new string[]
            {
                Path.Combine(baseDir, "engine\\7z.exe"),
                Path.Combine(baseDir, "7z.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "7-Zip\\7z.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "7-Zip\\7z.exe")
            };
            foreach (string c in candidates)
            {
                try { if (File.Exists(c)) return c; } catch { }
            }
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey("SOFTWARE\\7-Zip"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("Path");
                        if (v != null)
                        {
                            string p = Path.Combine(Convert.ToString(v), "7z.exe");
                            if (File.Exists(p)) return p;
                        }
                    }
                }
            }
            catch { }
            return FindOnPath("7z.exe");
        }

        private static string FindOnPath(string fileName)
        {
            try
            {
                string path = Environment.GetEnvironmentVariable("PATH");
                if (string.IsNullOrEmpty(path)) return null;
                foreach (string dir in path.Split(';'))
                {
                    if (string.IsNullOrEmpty(dir)) continue;
                    try
                    {
                        string p = Path.Combine(dir.Trim(), fileName);
                        if (File.Exists(p)) return p;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        public static string Quote(string value)
        {
            if (value == null) return "\"\"";
            if (value.Length > 0 && value.IndexOfAny(new char[] { ' ', '\t', '"', '\n', '\v' }) < 0) return value;
            StringBuilder sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            foreach (char c in value)
            {
                if (c == '\\')
                {
                    backslashes++;
                }
                else if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                    backslashes = 0;
                }
                else
                {
                    if (backslashes > 0) sb.Append('\\', backslashes);
                    backslashes = 0;
                    sb.Append(c);
                }
            }
            if (backslashes > 0) sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }

        private static string PasswordSwitch(string password, bool encryptNames, bool rar)
        {
            if (string.IsNullOrEmpty(password)) return "";
            if (rar) return (encryptNames ? "-hp" : "-p") + Quote(password);
            return "-p" + Quote(password);
        }

        private static int MapLevelTo7z(int level)
        {
            switch (level)
            {
                case 0: return 0;
                case 1: return 1;
                case 2: return 3;
                case 3: return 5;
                case 4: return 7;
                default: return 9;
            }
        }

        private static int ClampLevel(int level)
        {
            if (level < 0) return 0;
            if (level > 5) return 5;
            return level;
        }

        private static string LastLines(string text, int count)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            List<string> good = new List<string>();
            foreach (string line in lines)
            {
                string t = line.Trim();
                if (t.Length == 0) continue;
                if (t.EndsWith("%")) continue;
                if (t.StartsWith("7-Zip ") || t.StartsWith("Scanning the drive")) continue;
                good.Add(t);
            }
            int start = Math.Max(0, good.Count - count);
            StringBuilder sb = new StringBuilder();
            for (int i = start; i < good.Count; i++)
            {
                if (sb.Length > 0) sb.AppendLine();
                sb.Append(good[i]);
            }
            return sb.ToString();
        }

        private static string Combined(ProcessResult r)
        {
            return (r.Output ?? "") + "\n" + (r.ErrorOutput ?? "");
        }

        private ArchiveOperationException MakeOperationError(string action, ProcessResult r, bool allowPassword)
        {
            string text = Combined(r);
            string lower = text.ToLowerInvariant();
            bool wrong = lower.Contains("wrong password") || lower.Contains("password is incorrect") ||
                         lower.Contains("incorrect password") || lower.Contains("password error");
            bool needs = allowPassword && !wrong && (lower.Contains("password") || lower.Contains("encrypted"));
            string message = action + "失败";
            if (wrong) message = "密码错误，请重新输入";
            else if (needs) message = "该压缩包已加密，请输入密码";
            else
            {
                string detail = LastLines(text, 4);
                if (!string.IsNullOrEmpty(detail)) message = action + "失败：" + detail;
            }
            return new ArchiveOperationException(message, needs, wrong, r.ExitCode, text);
        }

        public ArchiveInfo List(string archivePath, string password, Func<bool> cancel)
        {
            if (!HasSevenZip) throw new EngineMissingException("7-Zip", "缺少 7-Zip 解压引擎，无法读取压缩包。请重新安装本软件。");
            if (!File.Exists(archivePath)) throw new FileNotFoundException("压缩包不存在", archivePath);

            StringBuilder args = new StringBuilder();
            args.Append("l -slt -ba -bd -sccUTF-8 ");
            if (!string.IsNullOrEmpty(password)) args.Append("-p").Append(Quote(password)).Append(' ');
            args.Append(Quote(archivePath));

            ProcessResult r = ProcessRunner.Run(SevenZipPath, args.ToString(),
                Path.GetDirectoryName(archivePath), 0, null, null, cancel);
            if (r.Cancelled)
            {
                ArchiveOperationException ex = new ArchiveOperationException("操作已取消", false, false, r.ExitCode, Combined(r));
                throw ex;
            }
            if (r.ExitCode != 0)
            {
                throw MakeOperationError("打开压缩包", r, true);
            }

            ArchiveInfo info = new ArchiveInfo();
            info.ArchivePath = archivePath;
            info.Format = Formats.FromExtension(archivePath);
            info.EngineName = "7-Zip";
            ParseListing(r.Output, info);

            long packed = 0;
            try
            {
                FileInfo fi = new FileInfo(archivePath);
                if (fi.Exists) packed = fi.Length;
            }
            catch { }
            foreach (ArchiveEntry e in info.Entries)
            {
                if (!e.IsDirectory)
                {
                    info.TotalSize += e.Size;
                    info.FileCount++;
                    if (e.Encrypted) info.IsEncrypted = true;
                }
                else info.FolderCount++;
            }
            info.PackedSize = packed;
            info.VolumeCount = CountVolumes(archivePath);
            return info;
        }

        private void ParseListing(string text, ArchiveInfo info)
        {
            if (string.IsNullOrEmpty(text)) return;
            string normalized = text.Replace("\r\n", "\n");
            string[] blocks = normalized.Split(new string[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string block in blocks)
            {
                Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                string[] lines = block.Split('\n');
                foreach (string line in lines)
                {
                    int idx = line.IndexOf(" = ", StringComparison.Ordinal);
                    if (idx <= 0) continue;
                    string key = line.Substring(0, idx).Trim();
                    string val = line.Substring(idx + 3);
                    if (!map.ContainsKey(key)) map[key] = val;
                }
                string path;
                if (!map.TryGetValue("Path", out path) || string.IsNullOrEmpty(path)) continue;
                path = path.Trim();
                if (path == "[0]" || path.StartsWith("[")) continue;
                bool isDir = false;
                string folderVal;
                if (map.TryGetValue("Folder", out folderVal)) isDir = folderVal.Trim() == "+";
                string attr;
                if (!isDir && map.TryGetValue("Attributes", out attr))
                {
                    if (attr.IndexOf('D') >= 0) isDir = true;
                }
                path = path.Replace('/', '\\').TrimEnd('\\');
                if (path.Length == 0) continue;

                ArchiveEntry e = new ArchiveEntry();
                e.Path = path;
                e.IsDirectory = isDir;
                e.Size = ParseLong(map, "Size");
                e.PackedSize = ParseLong(map, "Packed Size");
                e.Crc = map.ContainsKey("CRC") ? map["CRC"] : "";
                e.Method = map.ContainsKey("Method") ? map["Method"] : "";
                e.Attributes = map.ContainsKey("Attributes") ? map["Attributes"] : "";
                string enc;
                if (map.TryGetValue("Encrypted", out enc)) e.Encrypted = enc.Trim() == "+";
                string mod;
                if (map.TryGetValue("Modified", out mod))
                {
                    DateTime dt;
                    if (DateTime.TryParse(mod.Trim(), out dt)) e.Modified = dt;
                }
                info.Entries.Add(e);
            }
        }

        private static long ParseLong(Dictionary<string, string> map, string key)
        {
            string v;
            if (!map.TryGetValue(key, out v)) return 0;
            long n;
            if (long.TryParse(v.Trim(), out n)) return n;
            return 0;
        }

        private static int CountVolumes(string archivePath)
        {
            try
            {
                string dir = Path.GetDirectoryName(archivePath);
                string name = Path.GetFileName(archivePath);
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return 1;
                int count = 0;
                string stem = Path.GetFileNameWithoutExtension(name);
                string ext = Path.GetExtension(name).ToLowerInvariant();
                foreach (string f in Directory.GetFiles(dir))
                {
                    string fn = Path.GetFileName(f).ToLowerInvariant();
                    if (ext == ".rar" && fn.StartsWith(stem.ToLowerInvariant() + ".part") && fn.EndsWith(".rar")) count++;
                    else if (fn.StartsWith(name.ToLowerInvariant() + ".") && fn.Length == name.Length + 4)
                    {
                        string suffix = fn.Substring(name.Length + 1);
                        int n;
                        if (int.TryParse(suffix, out n)) count++;
                    }
                }
                return count > 1 ? count : 1;
            }
            catch { return 1; }
        }

        public OperationResult Create(CompressOptions options, Action<int> progress, Action<string> status, Func<bool> cancel)
        {
            if (options == null) throw new ArgumentNullException("options");
            if (options.Inputs == null || options.Inputs.Count == 0) throw new ArgumentException("请先选择要压缩的文件或文件夹。");
            if (string.IsNullOrEmpty(options.ArchivePath)) throw new ArgumentException("请指定压缩包保存路径。");

            ArchiveFormat format = options.Format;
            if (!Formats.IsCreatable(format)) throw new ArgumentException("暂不支持创建 " + Formats.DisplayName(format) + " 格式。");
            options.Level = ClampLevel(options.Level);
            string archive = Path.GetFullPath(options.ArchivePath);
            string dir = Path.GetDirectoryName(archive);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            List<string> relative;
            string baseDir;
            string error;
            if (!PrepareInputs(options.Inputs, archive, out relative, out baseDir, out error))
            {
                throw new ArgumentException(error);
            }

            if (Formats.IsSingleStream(format))
            {
                if (relative.Count != 1)
                    throw new ArgumentException(Formats.DisplayName(format) + " 是单文件压缩格式，只能选择一个文件。");
                string fullInput = Path.GetFullPath(options.Inputs[0]);
                if (Directory.Exists(fullInput))
                    throw new ArgumentException(Formats.DisplayName(format) + " 不能直接压缩文件夹，请改用 ZIP、7Z 或 TAR 格式。");
            }

            string ext = Formats.Extension(format);
            if (string.IsNullOrEmpty(Path.GetExtension(archive)))
            {
                archive += ext;
            }
            else if (format == ArchiveFormat.GZip && !archive.ToLowerInvariant().EndsWith(".gz"))
            {
                archive += ".gz";
            }
            else if (format == ArchiveFormat.BZip2 && !archive.ToLowerInvariant().EndsWith(".bz2"))
            {
                archive += ".bz2";
            }
            else if (format == ArchiveFormat.Xz && !archive.ToLowerInvariant().EndsWith(".xz"))
            {
                archive += ".xz";
            }
            else if (format == ArchiveFormat.Rar && !archive.ToLowerInvariant().EndsWith(".rar"))
            {
                archive += ".rar";
            }
            else if (format == ArchiveFormat.SevenZip && !archive.ToLowerInvariant().EndsWith(".7z"))
            {
                archive += ".7z";
            }
            else if (format == ArchiveFormat.Zip && !archive.ToLowerInvariant().EndsWith(".zip"))
            {
                archive += ".zip";
            }
            else if (format == ArchiveFormat.Tar && !archive.ToLowerInvariant().EndsWith(".tar"))
            {
                archive += ".tar";
            }
            options.ArchivePath = archive;

            bool exists = File.Exists(archive) || CountVolumes(archive) > 1;
            if (exists && !options.AddMode)
            {
                if (!options.Overwrite)
                    throw new IOException("压缩包已存在：" + archive);
                DeleteArchiveFiles(archive);
                exists = false;
            }


            if (format == ArchiveFormat.Rar)
            {
                if (options.AddMode)
                    throw new ArgumentException("RAR 暂不支持直接向已有压缩包追加文件，请先解压后重新压缩。");

                if (Rar5Native.Available)
                {
                    if (status != null) status("正在写入 RAR5 压缩包（原生压缩）...");
                    OperationResult rr = Rar5Native.Create(options, progress, status, cancel);
                    if (options.TestAfter && rr.Success)
                    {
                        OperationResult tr = Test(rr.ProducedPath, options.Password, null, cancel);
                        if (!tr.Success)
                        {
                            rr.Success = false;
                            rr.Message = "压缩完成，但完整性测试失败：" + tr.Message;
                        }
                    }
                    return rr;
                }

                throw new ArgumentException("未找到 librar5.dll，无法创建压缩 RAR。请重新安装 T-RAR 完整版，或改用 ZIP / 7Z 格式。");
            }

            string tempList = null;
            string tempComment = null;
            try
            {
                StringBuilder args = new StringBuilder();
                {
                    string typeSwitch;
                    switch (format)
                    {
                        case ArchiveFormat.Zip: typeSwitch = "-tzip"; break;
                        case ArchiveFormat.SevenZip: typeSwitch = "-t7z"; break;
                        case ArchiveFormat.Tar: typeSwitch = "-ttar"; break;
                        case ArchiveFormat.GZip: typeSwitch = "-tgzip"; break;
                        case ArchiveFormat.BZip2: typeSwitch = "-tbzip2"; break;
                        case ArchiveFormat.Xz: typeSwitch = "-txz"; break;
                        default: typeSwitch = "-t7z"; break;
                    }
                    args.Append("a ").Append(typeSwitch).Append(" -mx=").Append(MapLevelTo7z(options.Level));
                    args.Append(" -y -bsp1 -sccUTF-8 -scsUTF-8");
                    if (options.VolumeSize > 0 && format != ArchiveFormat.Tar) args.Append(" -v").Append(options.VolumeSize).Append('b');
                    if (options.Solid && format == ArchiveFormat.SevenZip) args.Append(" -ms=on");
                    if (!string.IsNullOrEmpty(options.Password))
                    {
                        if (format == ArchiveFormat.Tar) throw new ArgumentException("TAR 格式不支持密码加密。");
                        args.Append(' ').Append(PasswordSwitch(options.Password, options.EncryptNames, false));
                        if (format == ArchiveFormat.SevenZip && options.EncryptNames) args.Append(" -mhe=on");
                        if (format == ArchiveFormat.Zip) args.Append(" -mem=AES256");
                    }
                    args.Append(' ').Append(Quote(archive));
                }

                string archiveRelative;
                bool archiveInside = IsInside(archive, baseDir, out archiveRelative);
                if (archiveInside)
                {
                    if (format == ArchiveFormat.Rar) args.Append(" -x").Append(Quote(archiveRelative));
                    else args.Append(" -x!").Append(Quote(archiveRelative));
                }

                string inputArgs = BuildInputArguments(relative, ref tempList, format == ArchiveFormat.Rar);
                args.Append(' ').Append(inputArgs);

                if (status != null) status("正在压缩 " + relative.Count + " 个项目...");
                ProcessResult r = ProcessRunner.Run(SevenZipPath,
                    args.ToString(), baseDir, 0, progress, null, cancel);

                if (r.Cancelled)
                {
                    CleanupPartial(archive);
                    return new OperationResult { Success = false, Cancelled = true, Message = "操作已取消", ExitCode = r.ExitCode };
                }
                if (r.ExitCode != 0 && r.ExitCode != 1)
                {
                    CleanupPartial(archive);
                    throw MakeOperationError("压缩", r, false);
                }

                bool produced = File.Exists(archive) || CountVolumes(archive) > 1;
                if (!produced)
                {
                    string detail = LastLines(Combined(r), 4);
                    throw new ArchiveOperationException("压缩失败，未生成压缩包。" + (string.IsNullOrEmpty(detail) ? "" : "\n" + detail), false, false, r.ExitCode, Combined(r));
                }

                OperationResult result = new OperationResult();
                result.Success = true;
                result.ExitCode = r.ExitCode;
                result.ProducedPath = archive;
                result.Output = r.Output;
                result.ErrorOutput = r.ErrorOutput;
                result.Message = r.ExitCode == 1 ? "压缩完成（部分文件被跳过）" : "压缩完成";
                if (options.TestAfter)
                {
                    OperationResult tr = Test(archive, options.Password, null, cancel);
                    if (!tr.Success)
                    {
                        result.Success = false;
                        result.Message = "压缩完成，但完整性测试失败：" + tr.Message;
                    }
                }
                return result;
            }
            finally
            {
                TryDelete(tempList);
                TryDelete(tempComment);
            }
        }

        private static void TryDelete(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        private static bool IsInside(string path, string baseDir, out string relative)
        {
            relative = "";
            try
            {
                string full = Path.GetFullPath(path);
                string b = Path.GetFullPath(baseDir).TrimEnd('\\');
                if (full.StartsWith(b + "\\", StringComparison.OrdinalIgnoreCase))
                {
                    relative = full.Substring(b.Length + 1);
                    return true;
                }
            }
            catch { }
            return false;
        }

        private bool PrepareInputs(List<string> inputs, string archive, out List<string> relative, out string baseDir, out string error)
        {
            relative = new List<string>();
            baseDir = "";
            error = "";
            List<string> fulls = new List<string>();
            foreach (string input in inputs)
            {
                if (string.IsNullOrEmpty(input)) continue;
                string full;
                try { full = Path.GetFullPath(input).TrimEnd('\\'); }
                catch { error = "无效的路径：" + input; return false; }
                if (!File.Exists(full) && !Directory.Exists(full))
                {
                    error = "文件或文件夹不存在：" + input;
                    return false;
                }
                if (Directory.Exists(full) && Path.GetPathRoot(full).TrimEnd('\\').Equals(full, StringComparison.OrdinalIgnoreCase))
                {
                    error = "不能直接压缩整个磁盘根目录，请选择其中的文件夹。";
                    return false;
                }
                if (!fulls.Contains(full)) fulls.Add(full);
            }
            if (fulls.Count == 0) { error = "请先选择要压缩的文件或文件夹。"; return false; }

            // Remove selected children whose parent is also selected.
            List<string> filtered = new List<string>();
            foreach (string f in fulls)
            {
                bool covered = false;
                foreach (string other in fulls)
                {
                    if (string.Equals(f, other, StringComparison.OrdinalIgnoreCase)) continue;
                    if (Directory.Exists(other) && f.StartsWith(other + "\\", StringComparison.OrdinalIgnoreCase))
                    {
                        covered = true;
                        break;
                    }
                }
                if (!covered) filtered.Add(f);
            }
            fulls = filtered;

            List<string> parents = new List<string>();
            foreach (string f in fulls)
            {
                string parent;
                if (Directory.Exists(f)) parent = Path.GetDirectoryName(f);
                else parent = Path.GetDirectoryName(f);
                if (string.IsNullOrEmpty(parent)) { error = "无法确定压缩基准目录。"; return false; }
                parents.Add(parent.TrimEnd('\\'));
            }

            string common = parents[0];
            for (int i = 1; i < parents.Count; i++)
            {
                while (!IsSameOrInside(parents[i], common))
                {
                    string up = Path.GetDirectoryName(common);
                    if (string.IsNullOrEmpty(up) || up == common)
                    {
                        error = "请选择同一磁盘内的文件或文件夹。";
                        return false;
                    }
                    common = up.TrimEnd('\\');
                }
            }
            if (string.IsNullOrEmpty(common)) { error = "无法确定压缩基准目录。"; return false; }
            baseDir = common;

            foreach (string f in fulls)
            {
                string rel = f.Substring(common.Length).TrimStart('\\');
                if (string.IsNullOrEmpty(rel)) { error = "无法处理该路径：" + f; return false; }
                relative.Add(rel);
            }
            return true;
        }

        private static bool IsSameOrInside(string path, string parent)
        {
            if (string.Equals(path, parent, StringComparison.OrdinalIgnoreCase)) return true;
            return path.StartsWith(parent + "\\", StringComparison.OrdinalIgnoreCase);
        }

        private string BuildInputArguments(List<string> relative, ref string tempList, bool rar)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string r in relative)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(Quote(r));
            }
            if (sb.Length > 20000)
            {
                tempList = Path.Combine(Path.GetTempPath(), "trar_list_" + Guid.NewGuid().ToString("N") + ".txt");
                File.WriteAllLines(tempList, relative.ToArray(), new UTF8Encoding(false));
                string charset = rar ? " -scfl" : " -scsUTF-8";
                return "@" + Quote(tempList) + charset;
            }
            return sb.ToString();
        }

        private void DeleteArchiveFiles(string archive)
        {
            try { if (File.Exists(archive)) File.Delete(archive); } catch { }
            try
            {
                string dir = Path.GetDirectoryName(archive);
                string stem = Path.GetFileNameWithoutExtension(archive);
                string ext = Path.GetExtension(archive).ToLowerInvariant();
                foreach (string f in Directory.GetFiles(dir))
                {
                    string fn = Path.GetFileName(f).ToLowerInvariant();
                    if (ext == ".rar" && fn.StartsWith(stem.ToLowerInvariant() + ".part") && fn.EndsWith(".rar")) File.Delete(f);
                    else if (fn.StartsWith(Path.GetFileName(archive).ToLowerInvariant() + ".") && fn.Length == Path.GetFileName(archive).Length + 4)
                    {
                        string suffix = fn.Substring(Path.GetFileName(archive).Length + 1);
                        int n;
                        if (int.TryParse(suffix, out n)) File.Delete(f);
                    }
                }
            }
            catch { }
        }

        private void CleanupPartial(string archive)
        {
            try { DeleteArchiveFiles(archive); } catch { }
        }

        public OperationResult Extract(ExtractOptions options, Action<int> progress, Action<string> status, Func<bool> cancel)
        {
            if (!HasSevenZip) throw new EngineMissingException("7-Zip", "缺少 7-Zip 解压引擎，无法解压。请重新安装本软件。");
            if (!File.Exists(options.ArchivePath)) throw new FileNotFoundException("压缩包不存在", options.ArchivePath);
            if (string.IsNullOrEmpty(options.Destination)) throw new ArgumentException("请选择解压目标文件夹。");
            if (!Directory.Exists(options.Destination)) Directory.CreateDirectory(options.Destination);

            string tempList = null;
            try
            {
                StringBuilder args = new StringBuilder();
                args.Append("x ").Append(Quote(options.ArchivePath));
                args.Append(" -o").Append(Quote(options.Destination));
                args.Append(" -y -bsp1 -sccUTF-8 -scsUTF-8");
                if (!string.IsNullOrEmpty(options.Password)) args.Append(' ').Append("-p").Append(Quote(options.Password));
                if (options.OverwriteMode == 1) args.Append(" -aos");
                else if (options.OverwriteMode == 2) args.Append(" -aou");
                else args.Append(" -aoa");

                if (options.Entries != null && options.Entries.Count > 0)
                {
                    tempList = Path.Combine(Path.GetTempPath(), "trar_inc_" + Guid.NewGuid().ToString("N") + ".txt");
                    File.WriteAllLines(tempList, options.Entries.ToArray(), new UTF8Encoding(false));
                    args.Append(" -i@").Append(Quote(tempList));
                }

                if (status != null) status("正在解压...");
                ProcessResult r = ProcessRunner.Run(SevenZipPath, args.ToString(),
                    Path.GetDirectoryName(options.ArchivePath), 0, progress, null, cancel);
                if (r.Cancelled) return new OperationResult { Success = false, Cancelled = true, Message = "操作已取消", ExitCode = r.ExitCode };
                if (r.ExitCode != 0)
                {
                    throw MakeOperationError("解压", r, true);
                }
                OperationResult result = new OperationResult();
                result.Success = true;
                result.ExitCode = r.ExitCode;
                result.ProducedPath = options.Destination;
                result.Message = r.ExitCode == 1 ? "解压完成（部分文件被跳过）" : "解压完成";
                result.Output = r.Output;
                result.ErrorOutput = r.ErrorOutput;
                return result;
            }
            finally { TryDelete(tempList); }
        }

        public OperationResult Test(string archive, string password, Action<int> progress, Func<bool> cancel)
        {
            if (!HasSevenZip) throw new EngineMissingException("7-Zip", "缺少 7-Zip 解压引擎。");
            StringBuilder args = new StringBuilder();
            args.Append("t ").Append(Quote(archive)).Append(" -y -bsp1 -sccUTF-8");
            if (!string.IsNullOrEmpty(password)) args.Append(' ').Append("-p").Append(Quote(password));
            ProcessResult r = ProcessRunner.Run(SevenZipPath, args.ToString(), Path.GetDirectoryName(archive), 0, progress, null, cancel);
            if (r.Cancelled) return new OperationResult { Success = false, Cancelled = true, Message = "操作已取消", ExitCode = r.ExitCode };
            if (r.ExitCode != 0)
            {
                throw MakeOperationError("测试", r, true);
            }
            OperationResult result = new OperationResult();
            result.Success = true;
            result.ExitCode = r.ExitCode;
            result.Message = "压缩包完整，未发现错误";
            result.Output = r.Output;
            result.ErrorOutput = r.ErrorOutput;
            return result;
        }

        public OperationResult Delete(string archive, List<string> entries, string password, Action<int> progress, Func<bool> cancel)
        {
            if (entries == null || entries.Count == 0) throw new ArgumentException("请选择要删除的文件。");
            if (Formats.FromExtension(archive) == ArchiveFormat.Rar)
                throw new ArgumentException("T-RAR 原生 RAR5 引擎暂不支持删除 RAR 内文件。请先解压后重新压缩。");

            string tempList = null;
            try
            {
                StringBuilder args = new StringBuilder();
                args.Append("d ").Append(Quote(archive));
                args.Append(" -y -sccUTF-8 -scsUTF-8");
                if (!string.IsNullOrEmpty(password)) args.Append(' ').Append("-p").Append(Quote(password));

                StringBuilder entryArgs = new StringBuilder();
                foreach (string e in entries)
                {
                    if (entryArgs.Length > 0) entryArgs.Append(' ');
                    entryArgs.Append(Quote(e));
                }
                if (entryArgs.Length > 15000)
                {
                    tempList = Path.Combine(Path.GetTempPath(), "trar_del_" + Guid.NewGuid().ToString("N") + ".txt");
                    File.WriteAllLines(tempList, entries.ToArray(), new UTF8Encoding(false));
                    args.Append(" @").Append(Quote(tempList)).Append(" -scsUTF-8");
                }
                else
                {
                    args.Append(' ').Append(entryArgs);
                }

                if (progress != null) progress(5);
                ProcessResult r = ProcessRunner.Run(SevenZipPath, args.ToString(),
                    Path.GetDirectoryName(archive), 0, progress, null, cancel);
                if (r.Cancelled) return new OperationResult { Success = false, Cancelled = true, Message = "操作已取消", ExitCode = r.ExitCode };
                if (r.ExitCode != 0 && r.ExitCode != 1) throw MakeOperationError("删除", r, true);
                if (progress != null) progress(100);
                OperationResult result = new OperationResult();
                result.Success = true;
                result.Message = "已删除所选项目";
                result.Output = r.Output;
                result.ErrorOutput = r.ErrorOutput;
                return result;
            }
            finally { TryDelete(tempList); }
        }

        public OperationResult Repair(string archive, string password, Action<int> progress, Func<bool> cancel)
        {
            throw new ArgumentException("T-RAR 原生 RAR5 引擎暂不支持修复 RAR 压缩包。");
        }

        public static string GetEngineVersion(string exePath)
        {
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) return "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exePath);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
                using (Process p = Process.Start(psi))
                {
                    string text = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                    p.WaitForExit(3000);
                    string first = "";
                    foreach (string line in text.Replace("\r\n", "\n").Split('\n'))
                    {
                        if (line.Trim().Length > 0) { first = line.Trim(); break; }
                    }
                    return first;
                }
            }
            catch { return ""; }
        }
    }
}
