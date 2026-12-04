using System;
using System.IO;
using JackyLau.Compressor;

class Rar5NativeTest {
  static ArchiveEngine engine;
  static string root = "D:\\harness\\T-RAR\\build";

  static int Main() {
    string src = Path.Combine(root, "rar-test-input.txt");
    File.WriteAllText(src, new string('A', 300000));
    engine = new ArchiveEngine(Path.Combine(root, "engine\\7z.exe"));

    Run("password", src, "rar-test-password.rar", delegate(CompressOptions o) {
      o.Level = 5; o.Password = "test123"; o.EncryptNames = true; o.Solid = true;
      o.RecoveryPercent = 5; o.Comment = "hello native rar5";
    });
    Run("volume", src, "rar-test-volume.rar", delegate(CompressOptions o) {
      o.Level = 3; o.VolumeSize = 100000;
    });
    return 0;
  }

  static void Run(string name, string src, string file, Action<CompressOptions> setup) {
    string arc = Path.Combine(root, file);
    foreach (string f in Directory.GetFiles(root, Path.GetFileNameWithoutExtension(file) + "*")) try { File.Delete(f); } catch {}
    CompressOptions o = new CompressOptions();
    o.ArchivePath = arc; o.Format = ArchiveFormat.Rar; o.Inputs.Add(src); o.Overwrite = true;
    setup(o);
    try {
      OperationResult r = engine.Create(o, delegate(int p){}, delegate(string s){}, null);
      Console.WriteLine(name + ": success=" + r.Success + " msg=" + r.Message + " path=" + r.ProducedPath);
    } catch (Exception ex) { Console.WriteLine(name + ": ERROR " + ex.Message); }
    foreach (string f in Directory.GetFiles(root, Path.GetFileNameWithoutExtension(file) + "*")) Console.WriteLine("  " + Path.GetFileName(f) + " " + new FileInfo(f).Length);
  }
}
