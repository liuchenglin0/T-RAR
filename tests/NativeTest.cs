using System;
using System.IO;
using JackyLau.Compressor;

class NativeTest {
  static int Main() {
    string root = "D:\\harness\\T-RAR\\build";
    string src = Path.Combine(root, "testtmp\\资料 目录");
    string arc = Path.Combine(root, "native-folder.rar");
    if (File.Exists(arc)) File.Delete(arc);
    ArchiveEngine engine = new ArchiveEngine(ArchiveEngine.FindSevenZip(""));
    CompressOptions o = new CompressOptions();
    o.ArchivePath = arc;
    o.Format = ArchiveFormat.Rar;
    o.Inputs.Add(src);
    o.Overwrite = true;
    try {
      OperationResult r = engine.Create(o, delegate(int p){ Console.WriteLine("p="+p); }, delegate(string s){ Console.WriteLine(s); }, null);
      Console.WriteLine("success=" + r.Success + " msg=" + r.Message + " path=" + r.ProducedPath);
      if (File.Exists(arc)) {
        ArchiveInfo info = engine.List(arc, null, null);
        Console.WriteLine("files=" + info.FileCount + " dirs=" + info.FolderCount);
        foreach (ArchiveEntry e in info.Entries) Console.WriteLine(e.Path + " | " + e.Size + " | dir=" + e.IsDirectory);
      }
    } catch (Exception ex) { Console.WriteLine(ex.ToString()); return 1; }
    return 0;
  }
}
