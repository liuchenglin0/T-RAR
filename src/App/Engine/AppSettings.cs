using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace JackyLau.Compressor
{
    public class AppSettings
    {
        public string DefaultFormat = "rar";
        public int Level = 3;
        public int SettingsVersion = 0;
        public string LastOpenDir = "";
        public string LastExtractDir = "";
        public int OverwriteMode = 0;
        public bool OpenAfterExtract = true;
        public bool AddToRecent = true;
        public string SevenZipPath = "";
        public int WindowWidth = 1180;
        public int WindowHeight = 740;
        public bool WindowMaximized = false;
        public bool ShowInfoPanel = true;
        public bool PortableMenuPrompted = false;
        public List<string> Recent = new List<string>();

        public string ConfigDir;
        public bool Portable;

        public static string PortableFlagPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "portable.flag"); }
        }

        public static bool IsPortable
        {
            get
            {
                try
                {
                    if (File.Exists(PortableFlagPath)) return true;
                    string ini = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "portable.ini");
                    return File.Exists(ini);
                }
                catch { return false; }
            }
        }

        public static string ResolveConfigDir()
        {
            if (IsPortable) return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "JackyLau", "T-RAR");
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            s.Portable = IsPortable;
            s.ConfigDir = ResolveConfigDir();
            string path = Path.Combine(s.ConfigDir, "settings.ini");
            bool hasVersion = false;
            try
            {
                if (!Directory.Exists(s.ConfigDir)) Directory.CreateDirectory(s.ConfigDir);
                if (!File.Exists(path))
                {
                    s.SettingsVersion = 1;
                    s.Save();
                    return s;
                }
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("[")) continue;
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string key = line.Substring(0, idx).Trim();
                    string val = line.Substring(idx + 1).Trim();
                    switch (key)
                    {
                        case "DefaultFormat": s.DefaultFormat = val; break;
                        case "Level": s.Level = ParseInt(val, 3); break;
                        case "SettingsVersion": s.SettingsVersion = ParseInt(val, 0); hasVersion = true; break;
                        case "LastOpenDir": s.LastOpenDir = val; break;
                        case "LastExtractDir": s.LastExtractDir = val; break;
                        case "OverwriteMode": s.OverwriteMode = ParseInt(val, 0); break;
                        case "OpenAfterExtract": s.OpenAfterExtract = val == "1"; break;
                        case "AddToRecent": s.AddToRecent = val == "1"; break;
                        case "SevenZipPath": s.SevenZipPath = val; break;
                        case "WindowWidth": s.WindowWidth = ParseInt(val, 1180); break;
                        case "WindowHeight": s.WindowHeight = ParseInt(val, 740); break;
                        case "WindowMaximized": s.WindowMaximized = val == "1"; break;
                        case "ShowInfoPanel": s.ShowInfoPanel = val == "1"; break;
                        case "PortableMenuPrompted": s.PortableMenuPrompted = val == "1"; break;
                        case "Recent":
                            s.Recent.Clear();
                            if (!string.IsNullOrEmpty(val))
                            {
                                foreach (string r in val.Split('|'))
                                {
                                    if (r.Length > 0) s.Recent.Add(r);
                                }
                            }
                            break;
                    }
                }
            }
            catch { }
            if (s.WindowWidth < 980) s.WindowWidth = 1180;
            if (s.WindowHeight < 640) s.WindowHeight = 740;
            // 旧版存储模式会保存 Level=0；升级到 librar5 压缩后自动恢复默认级别。
            if (!hasVersion)
            {
                if (s.Level == 0) s.Level = 3;
                s.SettingsVersion = 1;
                s.Save();
            }
            return s;
        }

        private static int ParseInt(string s, int def)
        {
            int n;
            return int.TryParse(s, out n) ? n : def;
        }

        public void Save()
        {
            try
            {
                if (string.IsNullOrEmpty(ConfigDir)) ConfigDir = ResolveConfigDir();
                if (!Directory.Exists(ConfigDir)) Directory.CreateDirectory(ConfigDir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; T-RAR - 配置文件");
                sb.AppendLine("; Copyright (c) 2026 JackyLau. All rights reserved.");
                sb.AppendLine("[General]");
                sb.AppendLine("DefaultFormat=" + DefaultFormat);
                sb.AppendLine("Level=" + Level);
                sb.AppendLine("SettingsVersion=" + SettingsVersion);
                sb.AppendLine("LastOpenDir=" + LastOpenDir);
                sb.AppendLine("LastExtractDir=" + LastExtractDir);
                sb.AppendLine("OverwriteMode=" + OverwriteMode);
                sb.AppendLine("OpenAfterExtract=" + (OpenAfterExtract ? "1" : "0"));
                sb.AppendLine("AddToRecent=" + (AddToRecent ? "1" : "0"));
                sb.AppendLine("SevenZipPath=" + SevenZipPath);
                sb.AppendLine("WindowWidth=" + WindowWidth);
                sb.AppendLine("WindowHeight=" + WindowHeight);
                sb.AppendLine("WindowMaximized=" + (WindowMaximized ? "1" : "0"));
                sb.AppendLine("ShowInfoPanel=" + (ShowInfoPanel ? "1" : "0"));
                sb.AppendLine("PortableMenuPrompted=" + (PortableMenuPrompted ? "1" : "0"));
                List<string> rec = new List<string>();
                foreach (string r in Recent)
                {
                    if (!string.IsNullOrEmpty(r)) rec.Add(r.Replace("|", ""));
                }
                sb.AppendLine("Recent=" + string.Join("|", rec.ToArray()));
                File.WriteAllText(Path.Combine(ConfigDir, "settings.ini"), sb.ToString(), new UTF8Encoding(true));
            }
            catch { }
        }

        public void AddRecent(string archive)
        {
            if (!AddToRecent || string.IsNullOrEmpty(archive)) return;
            Recent.RemoveAll(delegate(string x) { return string.Equals(x, archive, StringComparison.OrdinalIgnoreCase); });
            Recent.Insert(0, archive);
            while (Recent.Count > 8) Recent.RemoveAt(Recent.Count - 1);
        }
    }
}
