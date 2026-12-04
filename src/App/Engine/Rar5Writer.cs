using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace JackyLau.Compressor
{
    public class Rar5Writer
    {
        private class Entry
        {
            public string FullPath;
            public string Name;
            public bool IsDirectory;
            public long Size;
            public DateTime Modified;
            public int Attributes;
            public uint Crc;
        }

        private static readonly byte[] Signature = new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07, 0x01, 0x00 };
        private static uint[] crcTable;

        public static OperationResult Create(string archivePath, List<string> inputs, Action<int> progress, Action<string> status, Func<bool> cancel)
        {
            string archive = Path.GetFullPath(archivePath);
            string dir = Path.GetDirectoryName(archive);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            List<Entry> entries = CollectEntries(inputs, archive);
            long total = 0;
            foreach (Entry e in entries) if (!e.IsDirectory) total += e.Size;
            long written = 0;

            string temp = archive + ".tmp";
            try
            {
                using (FileStream fs = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 1024))
                {
                    fs.Write(Signature, 0, Signature.Length);
                    WriteBlock(fs, 1, 0, MainBody(), null);

                    int lastPct = -1;
                    foreach (Entry e in entries)
                    {
                        if (cancel != null && cancel())
                        {
                            fs.Close();
                            TryDelete(temp);
                            return new OperationResult { Success = false, Cancelled = true, Message = "操作已取消" };
                        }
                        if (status != null) status("正在写入：" + e.Name);
                        if (e.IsDirectory)
                        {
                            WriteBlock(fs, 2, 0, FileBody(e), null);
                        }
                        else
                        {
                            e.Crc = ComputeFileCrc(e.FullPath);
                            WriteBlock(fs, 2, 0x0002, FileBody(e), e.Size);
                            using (FileStream input = new FileStream(e.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024))
                            {
                                byte[] buffer = new byte[1024 * 1024];
                                int read;
                                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                                {
                                    if (cancel != null && cancel())
                                    {
                                        fs.Close();
                                        TryDelete(temp);
                                        return new OperationResult { Success = false, Cancelled = true, Message = "操作已取消" };
                                    }
                                    fs.Write(buffer, 0, read);
                                    written += read;
                                    if (progress != null && total > 0)
                                    {
                                        int pct = (int)(written * 100 / total);
                                        if (pct != lastPct) { lastPct = pct; progress(pct); }
                                    }
                                }
                            }
                        }
                    }
                    WriteBlock(fs, 5, 0, EndBody(), null);
                }
                TryDelete(archive);
                File.Move(temp, archive);
                if (progress != null) progress(100);
                OperationResult result = new OperationResult();
                result.Success = true;
                result.ProducedPath = archive;
                result.Message = "RAR5 压缩包已创建（存储模式，未压缩）";
                return result;
            }
            catch
            {
                TryDelete(temp);
                throw;
            }
        }

        private static List<Entry> CollectEntries(List<string> inputs, string archive)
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

            List<Entry> entries = new List<Entry>();
            foreach (string f in fulls)
            {
                string rel = f.Substring(common.Length).TrimStart('\\');
                AddEntry(entries, f, rel, archive);
            }
            entries.Sort(delegate(Entry a, Entry b)
            {
                if (a.IsDirectory != b.IsDirectory) return a.IsDirectory ? -1 : 1;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return entries;
        }

        private static void AddEntry(List<Entry> entries, string full, string rel, string archive)
        {
            if (string.Equals(full, archive, StringComparison.OrdinalIgnoreCase)) return;
            FileAttributes attr = File.GetAttributes(full);
            bool isDir = (attr & FileAttributes.Directory) != 0;
            Entry e = new Entry();
            e.FullPath = full;
            e.Name = rel.Replace('\\', '/');
            e.IsDirectory = isDir;
            e.Modified = File.GetLastWriteTime(full);
            e.Attributes = (int)attr;
            if (isDir)
            {
                e.Attributes |= (int)FileAttributes.Directory;
                if (!e.Name.EndsWith("/")) e.Name += "/";
                entries.Add(e);
                foreach (string child in Directory.GetFileSystemEntries(full))
                {
                    AddEntry(entries, child, rel + "\\" + Path.GetFileName(child), archive);
                }
            }
            else
            {
                e.Size = new FileInfo(full).Length;
                e.Attributes |= (int)FileAttributes.Archive;
                entries.Add(e);
            }
        }

        private static bool IsSameOrInside(string path, string parent)
        {
            if (string.Equals(path, parent, StringComparison.OrdinalIgnoreCase)) return true;
            return path.StartsWith(parent + "\\", StringComparison.OrdinalIgnoreCase);
        }

        private static byte[] MainBody()
        {
            MemoryStream ms = new MemoryStream();
            WriteVint(ms, 0); // archive flags
            return ms.ToArray();
        }

        private static byte[] EndBody()
        {
            MemoryStream ms = new MemoryStream();
            WriteVint(ms, 0); // end flags
            return ms.ToArray();
        }

        private static byte[] FileBody(Entry e)
        {
            MemoryStream ms = new MemoryStream();
            int fileFlags = 0x0002 | 0x0004;
            if (e.IsDirectory) fileFlags |= 0x0001;
            WriteVint(ms, fileFlags);
            WriteVint(ms, e.Size);
            WriteVint(ms, e.Attributes);
            WriteUInt32(ms, ToUnixTime(e.Modified));
            WriteUInt32(ms, e.Crc);
            WriteVint(ms, 0); // compression info: version 0, store, 128K
            WriteVint(ms, 0); // host OS: Windows
            byte[] name = Encoding.UTF8.GetBytes(e.Name);
            WriteVint(ms, name.Length);
            ms.Write(name, 0, name.Length);
            return ms.ToArray();
        }

        private static void WriteBlock(Stream output, int type, int flags, byte[] body, long? dataSize)
        {
            MemoryStream data = new MemoryStream();
            WriteVint(data, type);
            WriteVint(data, flags);
            if ((flags & 0x0002) != 0) WriteVint(data, dataSize.HasValue ? dataSize.Value : 0);
            if (body != null && body.Length > 0) data.Write(body, 0, body.Length);
            byte[] dataBytes = data.ToArray();

            MemoryStream sizeStream = new MemoryStream();
            WriteVint(sizeStream, dataBytes.Length);
            byte[] sizeBytes = sizeStream.ToArray();

            MemoryStream crcData = new MemoryStream();
            crcData.Write(sizeBytes, 0, sizeBytes.Length);
            crcData.Write(dataBytes, 0, dataBytes.Length);
            uint crc = ComputeCrc(crcData.ToArray(), 0, (int)crcData.Length);

            byte[] crcBytes = new byte[4];
            crcBytes[0] = (byte)(crc & 0xFF);
            crcBytes[1] = (byte)((crc >> 8) & 0xFF);
            crcBytes[2] = (byte)((crc >> 16) & 0xFF);
            crcBytes[3] = (byte)((crc >> 24) & 0xFF);

            output.Write(crcBytes, 0, 4);
            output.Write(sizeBytes, 0, sizeBytes.Length);
            output.Write(dataBytes, 0, dataBytes.Length);
        }

        private static void WriteVint(Stream s, long value)
        {
            ulong v = (ulong)value;
            while (v >= 0x80)
            {
                s.WriteByte((byte)((v & 0x7F) | 0x80));
                v >>= 7;
            }
            s.WriteByte((byte)v);
        }

        private static void WriteUInt32(Stream s, uint value)
        {
            s.WriteByte((byte)(value & 0xFF));
            s.WriteByte((byte)((value >> 8) & 0xFF));
            s.WriteByte((byte)((value >> 16) & 0xFF));
            s.WriteByte((byte)((value >> 24) & 0xFF));
        }

        private static uint ToUnixTime(DateTime time)
        {
            DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            long seconds = (long)(time.ToUniversalTime() - epoch).TotalSeconds;
            if (seconds < 0) seconds = 0;
            if (seconds > uint.MaxValue) seconds = uint.MaxValue;
            return (uint)seconds;
        }

        private static uint ComputeFileCrc(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024))
            {
                byte[] buffer = new byte[1024 * 1024];
                uint crc = 0xFFFFFFFF;
                int read;
                while ((read = fs.Read(buffer, 0, buffer.Length)) > 0)
                {
                    for (int i = 0; i < read; i++)
                        crc = (crc >> 8) ^ CrcTable[(crc ^ buffer[i]) & 0xFF];
                }
                return crc ^ 0xFFFFFFFF;
            }
        }

        private static uint ComputeCrc(byte[] data, int offset, int count)
        {
            uint crc = 0xFFFFFFFF;
            for (int i = 0; i < count; i++)
                crc = (crc >> 8) ^ CrcTable[(crc ^ data[offset + i]) & 0xFF];
            return crc ^ 0xFFFFFFFF;
        }

        private static uint[] CrcTable
        {
            get
            {
                if (crcTable == null)
                {
                    uint[] table = new uint[256];
                    for (uint i = 0; i < 256; i++)
                    {
                        uint c = i;
                        for (int j = 0; j < 8; j++)
                            c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
                        table[i] = c;
                    }
                    crcTable = table;
                }
                return crcTable;
            }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}
