using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace JackyLau.Compressor
{
    /// <summary>
    /// 原生 RAR5 引擎（librar5.dll）。DLL 使用 rars 的 RAR5 编码器，
    /// 支持压缩级别、密码、分卷、恢复记录、固实压缩与注释。
    /// </summary>
    public static class Rar5Native
    {
        private const string DllName = "librar5.dll";
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public delegate int ProgressCallback(int percent, string status, IntPtr user);

        [DllImport(DllName, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.StdCall)]
        private static extern int CreateArchive(string manifestPath, ProgressCallback callback, IntPtr user);

        [DllImport(DllName, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.StdCall)]
        private static extern uint TRarGetLastError(StringBuilder buffer, uint capacity);

        private sealed class SourceEntry
        {
            public string FullPath;
            public string Name;
            public bool IsDirectory;
            public DateTime ModifiedUtc;
        }

        public static bool Available
        {
            get
            {
                try { return File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DllName)); }
                catch { return false; }
            }
        }

        public static OperationResult Create(CompressOptions options, Action<int> progress, Action<string> status, Func<bool> cancel)
        {
            if (options == null) throw new ArgumentNullException("options");
            if (options.AddMode)
                throw new ArgumentException("RAR 暂不支持直接向已有压缩包追加文件，请先解压后重新压缩。");
            if (options.VolumeSize > 0 && !string.IsNullOrEmpty(options.Comment))
                throw new ArgumentException("RAR5 分卷压缩暂不支持注释，请清空注释或取消分卷。");

            string archive = Path.GetFullPath(options.ArchivePath);
            string dir = Path.GetDirectoryName(archive);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(archive))
            {
                if (!options.Overwrite) throw new IOException("压缩包已存在：" + archive);
                File.Delete(archive);
            }
            DeleteVolumes(archive);

            List<SourceEntry> entries = Collect(options.Inputs, archive);
            if (entries.Count == 0) throw new ArgumentException("请先选择要压缩的文件或文件夹。");

            string manifest = Path.Combine(Path.GetTempPath(), "trar5_" + Guid.NewGuid().ToString("N") + ".bin");
            try
            {
                WriteManifest(manifest, archive, options, entries);

                ProgressCallback callback = delegate(int pct, string name, IntPtr user)
                {
                    try
                    {
                        if (progress != null && pct >= 0) progress(pct);
                        if (status != null && !string.IsNullOrEmpty(name)) status("正在压缩：" + name);
                        if (cancel != null && cancel()) return 1;
                    }
                    catch { }
                    return 0;
                };

                int rc;
                try
                {
                    rc = CreateArchive(manifest, callback, IntPtr.Zero);
                }
                catch (DllNotFoundException)
                {
                    DeleteOutput(archive);
                    throw new ArgumentException("librar5.dll 加载失败，请确认安装目录中存在该文件及其运行库。");
                }
                catch (BadImageFormatException)
                {
                    DeleteOutput(archive);
                    throw new ArgumentException("librar5.dll 位数不匹配，请使用 64 位 T-RAR 安装包。");
                }
                catch (EntryPointNotFoundException)
                {
                    DeleteOutput(archive);
                    throw new ArgumentException("librar5.dll 缺少 CreateArchive 导出函数，请重新安装。");
                }
                if (rc == 0)
                {
                    if (progress != null) progress(100);
                    string produced = archive;
                    if (options.VolumeSize > 0)
                    {
                        try
                        {
                            string vdir = Path.GetDirectoryName(archive);
                            string stem = Path.GetFileNameWithoutExtension(archive);
                            string[] parts = Directory.GetFiles(vdir, stem + ".part*.rar");
                            if (parts.Length > 0)
                            {
                                Array.Sort(parts, StringComparer.OrdinalIgnoreCase);
                                produced = parts[0];
                            }
                        }
                        catch { }
                    }
                    OperationResult ok = new OperationResult();
                    ok.Success = true;
                    ok.ProducedPath = produced;
                    ok.Message = "RAR5 压缩包已创建（原生压缩）";
                    return ok;
                }
                if (rc == 3)
                {
                    DeleteOutput(archive);
                    return new OperationResult { Success = false, Cancelled = true, Message = "操作已取消" };
                }

                string detail = LastError();
                DeleteOutput(archive);
                throw new ArgumentException(string.IsNullOrEmpty(detail) ? "RAR5 压缩失败。" : "RAR5 压缩失败：" + detail);
            }
            finally
            {
                TryDelete(manifest);
            }
        }

        private static string LastError()
        {
            try
            {
                StringBuilder sb = new StringBuilder(4096);
                uint n = TRarGetLastError(sb, (uint)sb.Capacity);
                if (n == 0) return "";
                int len = sb.ToString().IndexOf('\0');
                return len >= 0 ? sb.ToString(0, len) : sb.ToString();
            }
            catch { return ""; }
        }

        private static void WriteManifest(string path, string archive, CompressOptions o, List<SourceEntry> entries)
        {
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            using (BinaryWriter bw = new BinaryWriter(fs, new UTF8Encoding(false)))
            {
                bw.Write(Encoding.ASCII.GetBytes("TRAR5N01"));
                bw.Write((uint)Math.Max(0, Math.Min(5, o.Level)));
                uint flags = 0;
                if (o.Solid) flags |= 1;
                if (o.EncryptNames) flags |= 2;
                bw.Write(flags);
                bw.Write((ulong)Math.Max(0, o.VolumeSize));
                bw.Write((uint)Math.Max(0, o.RecoveryPercent));
                bw.Write((uint)entries.Count);
                WriteString(bw, archive);
                WriteString(bw, o.Password ?? "");
                WriteString(bw, o.Comment ?? "");
                foreach (SourceEntry e in entries)
                {
                    bw.Write((byte)(e.IsDirectory ? 1 : 0));
                    long seconds = 0;
                    uint nanos = 0;
                    if (e.ModifiedUtc >= Epoch)
                    {
                        TimeSpan ts = e.ModifiedUtc - Epoch;
                        seconds = (long)ts.TotalSeconds;
                        nanos = (uint)((ts.Ticks % TimeSpan.TicksPerSecond) * 100);
                    }
                    bw.Write(seconds);
                    bw.Write(nanos);
                    WriteString(bw, e.Name);
                    WriteString(bw, e.FullPath);
                }
            }
        }

        private static void WriteString(BinaryWriter bw, string value)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(value ?? "");
            bw.Write((uint)bytes.Length);
            bw.Write(bytes);
        }

        private static List<SourceEntry> Collect(List<string> inputs, string archive)
        {
            List<string> fulls = new List<string>();
            foreach (string input in inputs)
            {
                if (string.IsNullOrEmpty(input)) continue;
                string full = Path.GetFullPath(input).TrimEnd('\\');
                if (!File.Exists(full) && !Directory.Exists(full)) throw new FileNotFoundException("文件或文件夹不存在", input);
                if (!fulls.Contains(full)) fulls.Add(full);
            }
            if (fulls.Count == 0) throw new ArgumentException("请先选择要压缩的文件或文件夹。");

            List<string> filtered = new List<string>();
            foreach (string f in fulls)
            {
                bool covered = false;
                foreach (string other in fulls)
                {
                    if (string.Equals(f, other, StringComparison.OrdinalIgnoreCase)) continue;
                    if (Directory.Exists(other) && f.StartsWith(other + "\\", StringComparison.OrdinalIgnoreCase)) { covered = true; break; }
                }
                if (!covered) filtered.Add(f);
            }
            fulls = filtered;

            List<string> parents = new List<string>();
            foreach (string f in fulls)
            {
                string parent = Path.GetDirectoryName(f);
                if (string.IsNullOrEmpty(parent)) throw new ArgumentException("无法确定压缩基准目录。");
                parents.Add(parent.TrimEnd('\\'));
            }
            string common = parents[0];
            for (int i = 1; i < parents.Count; i++)
            {
                while (!IsSameOrInside(parents[i], common))
                {
                    string up = Path.GetDirectoryName(common);
                    if (string.IsNullOrEmpty(up) || up == common) throw new ArgumentException("请选择同一磁盘内的项目。");
                    common = up.TrimEnd('\\');
                }
            }

            List<SourceEntry> entries = new List<SourceEntry>();
            foreach (string f in fulls)
            {
                string rel = f.Substring(common.Length).TrimStart('\\');
                AddEntry(entries, f, rel, archive);
            }
            entries.Sort(delegate(SourceEntry a, SourceEntry b)
            {
                if (a.IsDirectory != b.IsDirectory) return a.IsDirectory ? -1 : 1;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return entries;
        }

        private static void AddEntry(List<SourceEntry> entries, string full, string rel, string archive)
        {
            if (string.Equals(full, archive, StringComparison.OrdinalIgnoreCase)) return;
            FileAttributes attr = File.GetAttributes(full);
            bool isDir = (attr & FileAttributes.Directory) != 0;
            SourceEntry e = new SourceEntry();
            e.FullPath = full;
            e.Name = rel.Replace('\\', '/');
            e.IsDirectory = isDir;
            e.ModifiedUtc = File.GetLastWriteTimeUtc(full);
            if (isDir)
            {
                entries.Add(e);
                foreach (string child in Directory.GetFileSystemEntries(full))
                {
                    AddEntry(entries, child, rel + "\\" + Path.GetFileName(child), archive);
                }
            }
            else
            {
                entries.Add(e);
            }
        }

        private static bool IsSameOrInside(string path, string parent)
        {
            if (string.Equals(path, parent, StringComparison.OrdinalIgnoreCase)) return true;
            return path.StartsWith(parent + "\\", StringComparison.OrdinalIgnoreCase);
        }

        private static void DeleteVolumes(string archive)
        {
            try
            {
                string dir = Path.GetDirectoryName(archive);
                string name = Path.GetFileNameWithoutExtension(archive);
                if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(name)) return;
                foreach (string f in Directory.GetFiles(dir, name + ".part*.rar")) TryDelete(f);
                foreach (string f in Directory.GetFiles(dir, name + ".r*")) TryDelete(f);
            }
            catch { }
        }

        private static void DeleteOutput(string archive)
        {
            TryDelete(archive);
            DeleteVolumes(archive);
        }

        private static void TryDelete(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}
