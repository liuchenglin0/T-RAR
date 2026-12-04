using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace JackyLau.Compressor
{
    public static class Md5Util
    {
        public static string Compute(string path, Action<int> progress, Action<string> status, Func<bool> cancel)
        {
            long total = new FileInfo(path).Length;
            long readTotal = 0;
            using (MD5 md5 = MD5.Create())
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024))
            {
                byte[] buffer = new byte[1024 * 1024];
                int n;
                while ((n = fs.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (cancel != null && cancel()) return null;
                    md5.TransformBlock(buffer, 0, n, buffer, 0);
                    readTotal += n;
                    if (status != null && total > 0) status("正在计算：" + readTotal + " / " + total + " 字节");
                    if (progress != null && total > 0) progress((int)(readTotal * 100 / total));
                }
                md5.TransformFinalBlock(new byte[0], 0, 0);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in md5.Hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
