using System;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace JackyLau.Compressor
{
    public class ProcessResult
    {
        public int ExitCode;
        public string Output = "";
        public string ErrorOutput = "";
        public bool TimedOut;
        public bool Cancelled;
    }

    public static class ProcessRunner
    {
        private static readonly Regex PercentRegex = new Regex(@"(?<!\d)(\d{1,3})%", RegexOptions.Compiled);

        public static ProcessResult Run(string fileName, string arguments, string workingDirectory,
            int timeoutMs, Action<int> progress, Action<string> outputLine, Func<bool> cancel)
        {
            ProcessResult result = new ProcessResult();
            Process process = new Process();
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = fileName;
            psi.Arguments = arguments;
            psi.WorkingDirectory = string.IsNullOrEmpty(workingDirectory) ? Environment.CurrentDirectory : workingDirectory;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardInput = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;

            StringBuilder stdout = new StringBuilder();
            StringBuilder stderr = new StringBuilder();

            DataReceivedEventHandler outHandler = delegate(object sender, DataReceivedEventArgs e)
            {
                if (e.Data == null) return;
                lock (stdout) { stdout.AppendLine(e.Data); }
                if (outputLine != null) { try { outputLine(e.Data); } catch { } }
                if (progress != null)
                {
                    Match m = PercentRegex.Match(e.Data);
                    if (m.Success)
                    {
                        int pct;
                        if (int.TryParse(m.Groups[1].Value, out pct))
                        {
                            if (pct < 0) pct = 0;
                            if (pct > 100) pct = 100;
                            try { progress(pct); } catch { }
                        }
                    }
                }
            };
            DataReceivedEventHandler errHandler = delegate(object sender, DataReceivedEventArgs e)
            {
                if (e.Data == null) return;
                lock (stderr) { stderr.AppendLine(e.Data); }
                if (outputLine != null) { try { outputLine(e.Data); } catch { } }
                if (progress != null)
                {
                    Match m = PercentRegex.Match(e.Data);
                    if (m.Success)
                    {
                        int pct;
                        if (int.TryParse(m.Groups[1].Value, out pct))
                        {
                            try { progress(pct); } catch { }
                        }
                    }
                }
            };

            process.StartInfo = psi;
            process.OutputDataReceived += outHandler;
            process.ErrorDataReceived += errHandler;

            try
            {
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                try { process.StandardInput.Close(); } catch { }

                Stopwatch sw = Stopwatch.StartNew();
                while (!process.WaitForExit(150))
                {
                    if (cancel != null && cancel())
                    {
                        result.Cancelled = true;
                        try { process.Kill(); } catch { }
                        break;
                    }
                    if (timeoutMs > 0 && sw.ElapsedMilliseconds > timeoutMs)
                    {
                        result.TimedOut = true;
                        try { process.Kill(); } catch { }
                        break;
                    }
                }
                if (result.Cancelled || result.TimedOut)
                {
                    try { process.WaitForExit(3000); } catch { }
                }
                else
                {
                    process.WaitForExit();
                }
                result.ExitCode = result.Cancelled || result.TimedOut ? -1 : process.ExitCode;
            }
            catch (Exception ex)
            {
                result.ExitCode = -1;
                lock (stderr) { stderr.AppendLine(ex.Message); }
            }
            finally
            {
                try { process.Dispose(); } catch { }
            }

            lock (stdout) { result.Output = stdout.ToString(); }
            lock (stderr) { result.ErrorOutput = stderr.ToString(); }
            return result;
        }
    }
}
