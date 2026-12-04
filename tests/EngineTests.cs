using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using JackyLau.Compressor;

namespace JackyLau.Tests
{
    public static class EngineTests
    {
        private static int passed = 0;
        private static int failed = 0;
        private static ArchiveEngine engine;
        private static string root;

        public static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            root = Path.Combine(Path.GetDirectoryName(typeof(EngineTests).Assembly.Location), "testtmp");
            if (Directory.Exists(root)) Directory.Delete(root, true);
            Directory.CreateDirectory(root);

            string seven = ArchiveEngine.FindSevenZip("");
            Console.WriteLine("7-Zip: " + (seven ?? "NOT FOUND"));
            if (seven == null) { Console.WriteLine("FATAL: 7z not found"); return 2; }
            engine = new ArchiveEngine(seven);

            string src = Path.Combine(root, "资料 目录");
            Directory.CreateDirectory(Path.Combine(src, "子目录"));
            Directory.CreateDirectory(Path.Combine(src, "空文件夹"));
            File.WriteAllText(Path.Combine(src, "中文 文件.txt"), "JackyLau\n原生 RAR5 测试 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(src, "子目录", "data.bin"), MakeText(200000), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(src, "empty.txt"), "", new UTF8Encoding(false));

            RunNativeRarTests(src);
            RunOpenFormatTests(src);

            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine("PASSED: " + passed + "   FAILED: " + failed);
            Console.WriteLine("========================================");
            return failed == 0 ? 0 : 1;
        }

        private static string MakeText(int length)
        {
            StringBuilder sb = new StringBuilder(length);
            string line = "The quick brown fox jumps over the lazy dog. 0123456789 JackyLau.\n";
            while (sb.Length < length) sb.Append(line);
            return sb.ToString(0, length);
        }

        private static void Check(string name, Action action)
        {
            try { action(); passed++; Console.WriteLine("[PASS] " + name); }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("[FAIL] " + name);
                Console.WriteLine("       " + ex.GetType().Name + ": " + ex.Message.Replace("\n", "\n       "));
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static CompressOptions Options(string archive, ArchiveFormat format, string input)
        {
            CompressOptions o = new CompressOptions();
            o.ArchivePath = archive;
            o.Format = format;
            o.Inputs.Add(input);
            o.Overwrite = true;
            return o;
        }

        private static void RunNativeRarTests(string src)
        {
            Console.WriteLine("\n--- 原生 RAR5 ---");
            string rarFile = Path.Combine(root, "原生 测试.rar");

            Check("创建原生 RAR5（中文路径/空文件夹）", delegate
            {
                CompressOptions o = Options(rarFile, ArchiveFormat.Rar, src);
                int last = 0;
                OperationResult r = engine.Create(o, delegate(int p) { last = p; }, null, null);
                Assert(r.Success, r.Message);
                Assert(File.Exists(rarFile), "rar missing");
                byte[] sig = new byte[8];
                using (FileStream fs = File.OpenRead(rarFile)) fs.Read(sig, 0, 8);
                byte[] expected = new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07, 0x01, 0x00 };
                for (int i = 0; i < 8; i++) Assert(sig[i] == expected[i], "bad RAR5 signature");
                Assert(last == 100, "progress=" + last);
                long size = new FileInfo(rarFile).Length;
                Console.WriteLine("       size=" + size);
                Assert(size < 100000, "RAR5 did not compress: " + size);
            });

            Check("列出原生 RAR5 并校验中文名/空目录", delegate
            {
                ArchiveInfo info = engine.List(rarFile, null, null);
                Assert(info.Format == ArchiveFormat.Rar, "format");
                Assert(info.FileCount == 3, "files=" + info.FileCount);
                Assert(info.FolderCount == 3, "dirs=" + info.FolderCount);
                bool found = false, emptyDir = false;
                foreach (ArchiveEntry e in info.Entries)
                {
                    if (e.Path == "资料 目录\\子目录\\data.bin") found = true;
                    if (e.Path == "资料 目录\\空文件夹") emptyDir = true;
                }
                Assert(found, "entry not found");
                Assert(emptyDir, "empty dir not found");
            });

            Check("解压原生 RAR5 并比对 SHA-256", delegate
            {
                string dest = Path.Combine(root, "out_native_rar");
                ExtractOptions e = new ExtractOptions();
                e.ArchivePath = rarFile;
                e.Destination = dest;
                OperationResult r = engine.Extract(e, null, null, null);
                Assert(r.Success, r.Message);
                Assert(Sha(Path.Combine(src, "子目录", "data.bin")) == Sha(Path.Combine(dest, "资料 目录", "子目录", "data.bin")), "hash mismatch");
                Assert(Directory.Exists(Path.Combine(dest, "资料 目录", "空文件夹")), "empty dir missing");
            });

            Check("测试原生 RAR5 完整性", delegate
            {
                OperationResult r = engine.Test(rarFile, null, null, null);
                Assert(r.Success, r.Message);
            });

            Check("仅解压勾选的单个文件", delegate
            {
                string dest = Path.Combine(root, "out_native_file");
                ExtractOptions e = new ExtractOptions();
                e.ArchivePath = rarFile;
                e.Destination = dest;
                e.Entries.Add("资料 目录\\中文 文件.txt");
                OperationResult r = engine.Extract(e, null, null, null);
                Assert(r.Success, r.Message);
                Assert(File.Exists(Path.Combine(dest, "资料 目录", "中文 文件.txt")), "selected file missing");
                Assert(!File.Exists(Path.Combine(dest, "资料 目录", "子目录", "data.bin")), "unselected extracted");
            });

            Check("仅解压勾选的文件夹", delegate
            {
                string dest = Path.Combine(root, "out_native_dir");
                ExtractOptions e = new ExtractOptions();
                e.ArchivePath = rarFile;
                e.Destination = dest;
                e.Entries.Add("资料 目录\\子目录\\*");
                OperationResult r = engine.Extract(e, null, null, null);
                Assert(r.Success, r.Message);
                Assert(File.Exists(Path.Combine(dest, "资料 目录", "子目录", "data.bin")), "folder content missing");
                Assert(!File.Exists(Path.Combine(dest, "资料 目录", "中文 文件.txt")), "root file extracted");
            });

            Check("原生 RAR5 加密（密码 + 加密文件名）", delegate
            {
                string p = Path.Combine(root, "加密 测试.rar");
                CompressOptions o = Options(p, ArchiveFormat.Rar, src);
                o.Password = "secret123";
                o.EncryptNames = true;
                o.Level = 5;
                OperationResult r = engine.Create(o, null, null, null);
                Assert(r.Success, r.Message);
                ArchiveInfo info = engine.List(p, "secret123", null);
                Assert(info.FileCount == 3, "encrypted count=" + info.FileCount);
                OperationResult t = engine.Test(p, "secret123", null, null);
                Assert(t.Success, t.Message);
                string dest = Path.Combine(root, "out_encrypted");
                ExtractOptions e = new ExtractOptions();
                e.ArchivePath = p;
                e.Destination = dest;
                e.Password = "secret123";
                OperationResult er = engine.Extract(e, null, null, null);
                Assert(er.Success, er.Message);
                Assert(File.Exists(Path.Combine(dest, "资料 目录", "子目录", "data.bin")), "encrypted output missing");
            });

            Check("原生 RAR5 分卷", delegate
            {
                string p = Path.Combine(root, "分卷 测试.rar");
                CompressOptions o = Options(p, ArchiveFormat.Rar, Path.Combine(src, "子目录", "data.bin"));
                o.VolumeSize = 60000;
                o.Level = 1;
                OperationResult r = engine.Create(o, null, null, null);
                Assert(r.Success, r.Message);
                Assert(File.Exists(Path.Combine(root, "分卷 测试.part01.rar")), "part01 missing");
                OperationResult t = engine.Test(r.ProducedPath, null, null, null);
                Assert(t.Success, t.Message);
            });

            Check("原生 RAR5 拒绝追加模式", delegate
            {
                CompressOptions o = Options(rarFile, ArchiveFormat.Rar, src);
                o.AddMode = true;
                try { engine.Create(o, null, null, null); throw new Exception("expected error"); }
                catch (ArgumentException) { }
            });
        }

        private static void RunOpenFormatTests(string src)
        {
            Console.WriteLine("\n--- ZIP / 7Z / TAR / GZ ---");
            TestFormat("ZIP", ArchiveFormat.Zip, Path.Combine(root, "测试.zip"), src);
            TestFormat("7Z", ArchiveFormat.SevenZip, Path.Combine(root, "测试.7z"), src);
            TestFormat("TAR", ArchiveFormat.Tar, Path.Combine(root, "测试.tar"), src);

            Check("创建 GZ 单文件", delegate
            {
                CompressOptions o = Options(Path.Combine(root, "single.txt.gz"), ArchiveFormat.GZip, Path.Combine(src, "中文 文件.txt"));
                OperationResult r = engine.Create(o, null, null, null);
                Assert(r.Success, r.Message);
                ArchiveInfo info = engine.List(o.ArchivePath, null, null);
                Assert(info.FileCount == 1, "count=" + info.FileCount);
                string dest = Path.Combine(root, "out_gz");
                ExtractOptions e = new ExtractOptions();
                e.ArchivePath = o.ArchivePath;
                e.Destination = dest;
                OperationResult er = engine.Extract(e, null, null, null);
                Assert(er.Success, er.Message);
                Assert(Directory.GetFiles(dest, "*.txt").Length == 1, "gz output missing");
            });

            string zip = Path.Combine(root, "编辑.zip");
            Check("创建 ZIP 后追加文件", delegate
            {
                CompressOptions o = Options(zip, ArchiveFormat.Zip, src);
                Assert(engine.Create(o, null, null, null).Success, "create");
                string extra = Path.Combine(root, "追加.txt");
                File.WriteAllText(extra, "added");
                CompressOptions a = Options(zip, ArchiveFormat.Zip, extra);
                a.AddMode = true;
                OperationResult r = engine.Create(a, null, null, null);
                Assert(r.Success, r.Message);
                ArchiveInfo info = engine.List(zip, null, null);
                Assert(info.Entries.Exists(delegate(ArchiveEntry e) { return e.Path == "追加.txt"; }), "added missing");
            });

            Check("删除 ZIP 中的条目", delegate
            {
                List<string> entries = new List<string>();
                entries.Add("追加.txt");
                OperationResult r = engine.Delete(zip, entries, null, null, null);
                Assert(r.Success, r.Message);
                ArchiveInfo info = engine.List(zip, null, null);
                Assert(!info.Entries.Exists(delegate(ArchiveEntry e) { return e.Path == "追加.txt"; }), "still present");
            });
        }

        private static void TestFormat(string label, ArchiveFormat format, string archive, string src)
        {
            Check("创建/列出/解压 " + label, delegate
            {
                CompressOptions o = Options(archive, format, src);
                OperationResult r = engine.Create(o, null, null, null);
                Assert(r.Success, r.Message);
                ArchiveInfo info = engine.List(archive, null, null);
                Assert(info.FileCount == 3, "count=" + info.FileCount);
                string dest = Path.Combine(root, "out_" + label.ToLowerInvariant());
                ExtractOptions e = new ExtractOptions();
                e.ArchivePath = archive;
                e.Destination = dest;
                OperationResult er = engine.Extract(e, null, null, null);
                Assert(er.Success, er.Message);
                Assert(File.Exists(Path.Combine(dest, "资料 目录", "中文 文件.txt")), "missing txt");
                Assert(Sha(Path.Combine(src, "子目录", "data.bin")) == Sha(Path.Combine(dest, "资料 目录", "子目录", "data.bin")), "hash");
                OperationResult tr = engine.Test(archive, null, null, null);
                Assert(tr.Success, tr.Message);
            });
        }

        private static string Sha(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
