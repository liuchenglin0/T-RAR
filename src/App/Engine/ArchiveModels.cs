using System;
using System.Collections.Generic;
using System.IO;

namespace JackyLau.Compressor
{
    public enum ArchiveFormat
    {
        Unknown = 0,
        Rar,
        Zip,
        SevenZip,
        Tar,
        GZip,
        BZip2,
        Xz,
        Cab,
        Iso,
        Wim,
        Arj,
        Lzh,
        Z,
        Zstd
    }

    public static class Formats
    {
        public static string DisplayName(ArchiveFormat f)
        {
            switch (f)
            {
                case ArchiveFormat.Rar: return "RAR";
                case ArchiveFormat.Zip: return "ZIP";
                case ArchiveFormat.SevenZip: return "7Z";
                case ArchiveFormat.Tar: return "TAR";
                case ArchiveFormat.GZip: return "GZ";
                case ArchiveFormat.BZip2: return "BZ2";
                case ArchiveFormat.Xz: return "XZ";
                case ArchiveFormat.Cab: return "CAB";
                case ArchiveFormat.Iso: return "ISO";
                case ArchiveFormat.Wim: return "WIM";
                case ArchiveFormat.Arj: return "ARJ";
                case ArchiveFormat.Lzh: return "LZH";
                case ArchiveFormat.Z: return "Z";
                case ArchiveFormat.Zstd: return "ZST";
                default: return "未知";
            }
        }

        public static string Extension(ArchiveFormat f)
        {
            switch (f)
            {
                case ArchiveFormat.Rar: return ".rar";
                case ArchiveFormat.Zip: return ".zip";
                case ArchiveFormat.SevenZip: return ".7z";
                case ArchiveFormat.Tar: return ".tar";
                case ArchiveFormat.GZip: return ".gz";
                case ArchiveFormat.BZip2: return ".bz2";
                case ArchiveFormat.Xz: return ".xz";
                case ArchiveFormat.Cab: return ".cab";
                case ArchiveFormat.Iso: return ".iso";
                case ArchiveFormat.Wim: return ".wim";
                case ArchiveFormat.Arj: return ".arj";
                case ArchiveFormat.Lzh: return ".lzh";
                case ArchiveFormat.Z: return ".z";
                case ArchiveFormat.Zstd: return ".zst";
                default: return "";
            }
        }

        public static ArchiveFormat FromExtension(string path)
        {
            if (string.IsNullOrEmpty(path)) return ArchiveFormat.Unknown;
            string p = path.ToLowerInvariant();
            if (p.EndsWith(".tar.gz") || p.EndsWith(".tgz")) return ArchiveFormat.GZip;
            if (p.EndsWith(".tar.bz2") || p.EndsWith(".tbz2") || p.EndsWith(".tbz")) return ArchiveFormat.BZip2;
            if (p.EndsWith(".tar.xz") || p.EndsWith(".txz")) return ArchiveFormat.Xz;
            string ext = Path.GetExtension(p);
            switch (ext)
            {
                case ".rar": return ArchiveFormat.Rar;
                case ".zip": return ArchiveFormat.Zip;
                case ".zipx": return ArchiveFormat.Zip;
                case ".7z": return ArchiveFormat.SevenZip;
                case ".tar": return ArchiveFormat.Tar;
                case ".gz": return ArchiveFormat.GZip;
                case ".bz2": return ArchiveFormat.BZip2;
                case ".xz": return ArchiveFormat.Xz;
                case ".cab": return ArchiveFormat.Cab;
                case ".iso": return ArchiveFormat.Iso;
                case ".wim": return ArchiveFormat.Wim;
                case ".arj": return ArchiveFormat.Arj;
                case ".lzh": return ArchiveFormat.Lzh;
                case ".z": return ArchiveFormat.Z;
                case ".zst": return ArchiveFormat.Zstd;
                default:
                    // split volumes: name.rar.001, name.7z.001, name.zip.001, name.part1.rar
                    if (p.EndsWith(".001"))
                    {
                        string inner = p.Substring(0, p.Length - 4);
                        if (inner.EndsWith(".rar")) return ArchiveFormat.Rar;
                        if (inner.EndsWith(".zip")) return ArchiveFormat.Zip;
                        if (inner.EndsWith(".7z")) return ArchiveFormat.SevenZip;
                    }
                    return ArchiveFormat.Unknown;
            }
        }

        public static bool IsCreatable(ArchiveFormat f)
        {
            return f == ArchiveFormat.Rar || f == ArchiveFormat.Zip || f == ArchiveFormat.SevenZip ||
                   f == ArchiveFormat.Tar || f == ArchiveFormat.GZip || f == ArchiveFormat.BZip2 || f == ArchiveFormat.Xz;
        }

        public static bool IsSingleStream(ArchiveFormat f)
        {
            return f == ArchiveFormat.GZip || f == ArchiveFormat.BZip2 || f == ArchiveFormat.Xz;
        }

        public static string[] OpenableExtensions()
        {
            return new string[] { "*.rar", "*.zip", "*.zipx", "*.7z", "*.tar", "*.gz", "*.tgz", "*.bz2", "*.xz",
                "*.cab", "*.iso", "*.wim", "*.arj", "*.lzh", "*.z", "*.zst", "*.001" };
        }
    }

    public class ArchiveEntry
    {
        public string Path;
        public long Size;
        public long PackedSize;
        public DateTime Modified;
        public bool IsDirectory;
        public string Crc;
        public bool Encrypted;
        public string Method;
        public string Attributes;

        public string Name
        {
            get
            {
                string p = (Path ?? "").TrimEnd('\\', '/');
                int i = p.LastIndexOfAny(new char[] { '\\', '/' });
                return i >= 0 ? p.Substring(i + 1) : p;
            }
        }

        public string ParentPath
        {
            get
            {
                string p = (Path ?? "").TrimEnd('\\', '/');
                int i = p.LastIndexOfAny(new char[] { '\\', '/' });
                return i > 0 ? p.Substring(0, i) : "";
            }
        }

        public string TypeText
        {
            get
            {
                if (IsDirectory) return "文件夹";
                string ext = Path == null ? "" : System.IO.Path.GetExtension(Path);
                if (string.IsNullOrEmpty(ext)) return "文件";
                return ext.TrimStart('.').ToUpperInvariant() + " 文件";
            }
        }
    }

    public class ArchiveInfo
    {
        public string ArchivePath;
        public ArchiveFormat Format;
        public List<ArchiveEntry> Entries = new List<ArchiveEntry>();
        public long TotalSize;
        public long PackedSize;
        public int FileCount;
        public int FolderCount;
        public bool IsEncrypted;
        public bool HasEncryptedNames;
        public string EngineName;
        public int VolumeCount = 1;

        public double Ratio
        {
            get
            {
                if (TotalSize <= 0) return 0;
                double r = (1.0 - ((double)PackedSize / (double)TotalSize)) * 100.0;
                if (r < 0) r = 0;
                return r;
            }
        }
    }

    public class CompressOptions
    {
        public string ArchivePath;
        public ArchiveFormat Format = ArchiveFormat.Rar;
        public int Level = 3;               // 0..5 (store..best)
        public string Password;
        public bool EncryptNames;
        public long VolumeSize;             // bytes, 0 = single volume
        public int RecoveryPercent;         // RAR only, 0 = off
        public bool Solid;
        public string Comment;
        public List<string> Inputs = new List<string>();
        public bool Overwrite;
        public bool AddMode;                // update an existing archive
        public bool TestAfter;
    }

    public class ExtractOptions
    {
        public string ArchivePath;
        public string Destination;
        public List<string> Entries = new List<string>();
        public string Password;
        public int OverwriteMode;           // 0 overwrite, 1 skip, 2 rename new
    }

    public class OperationResult
    {
        public bool Success;
        public int ExitCode;
        public string Message;
        public string Output;
        public string ErrorOutput;
        public string ProducedPath;
        public bool Cancelled;
    }

    public class EngineMissingException : Exception
    {
        public string EngineName;
        public EngineMissingException(string engineName, string message) : base(message)
        {
            EngineName = engineName;
        }
    }

    public class ArchiveOperationException : Exception
    {
        public bool NeedsPassword;
        public bool WrongPassword;
        public int ExitCode;
        public string Details;

        public ArchiveOperationException(string message, bool needsPassword, bool wrongPassword, int exitCode, string details)
            : base(message)
        {
            NeedsPassword = needsPassword;
            WrongPassword = wrongPassword;
            ExitCode = exitCode;
            Details = details;
        }
    }
}
