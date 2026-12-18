using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
class Updater {
 static int Main(string[] args) {
   if (args.Length != 4) return 2;
   int pid;
   if (!int.TryParse(args[0], out pid)) return 2;
   string target = Path.GetFullPath(args[1]), pending = Path.GetFullPath(args[2]);
   string expected = args[3].ToLowerInvariant();
   if (Path.GetDirectoryName(target) != Path.GetDirectoryName(pending)) return 3;
   if (Path.GetFileName(target) != "ABCInput.exe" ||
       Path.GetFileName(pending) != "ABCInput.pending.exe" ||
       expected.Length != 64 || !File.Exists(target) || !File.Exists(pending)) return 3;
   try {
     using (var p = Process.GetProcessById(pid)) p.WaitForExit(30000);
   } catch (ArgumentException) { }
     catch (InvalidOperationException) { }
   try {
     using (var input = File.OpenRead(pending))
     using (var sha = SHA256.Create()) {
       string actual = BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
       if (actual != expected) return 4;
     }
     string backup = target + ".old";
     if (File.Exists(backup)) File.Delete(backup);
     bool installed = false;
     for (int attempt = 0; attempt < 40; attempt++) {
       try { File.Replace(pending, target, backup); installed = true; break; }
       catch (IOException) { Thread.Sleep(250); }
     }
     if (!installed) return 5;
     try {
       Process.Start(new ProcessStartInfo(target) { UseShellExecute = true,
         WorkingDirectory = Path.GetDirectoryName(target) });
       try { File.Delete(backup); } catch { /* Cleanup on next update. */ }
       return 0;
     } catch {
       try { File.Replace(backup, target, null); } catch { }
       return 6;
     }
   } catch { return 7; }
 }
}
