using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;

internal static class UpdateAgent {
 const string Api = "https://api.github.com/repos/jiaqiaogh/ChatGPT-InputHelper/releases/latest";
 const string AllowedAsset = "https://github.com/jiaqiaogh/ChatGPT-InputHelper/releases/download/";
 static int running;
 static Action manual;
 public static void RequestUpdate(){if(manual!=null)manual();}
 static System.Windows.Forms.Timer poll;
 public static void Begin(Form form, Func<bool> idle, Action<string> status, Action<bool> indicator) {
   poll = new System.Windows.Forms.Timer { Interval = 60000 };
   Action<bool> check = install => {
     if (install&&!idle()){status("请先发送或清空草稿，再更新");return;}
     if (Interlocked.Exchange(ref running, 1) != 0){if(install)status("正在检测更新，请稍候");return;}
     ThreadPool.QueueUserWorkItem(_ => {
       try {
         ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
         Dictionary<string,object> release;
         using (var web = new WebClient()) {
           web.Headers.Add("User-Agent", "ABCInput-x86-updater");
           web.Headers.Add("Accept", "application/vnd.github+json");
           release = new JavaScriptSerializer().DeserializeObject(web.DownloadString(Api)) as Dictionary<string,object>;
         }
         if (release == null) return;
         string tag = Convert.ToString(release["tag_name"]);
         if (!Regex.IsMatch(tag, @"^v\d+\.\d+\.\d+$")) return;
         Version latest = new Version(tag.Substring(1));
         Version current = typeof(UpdateAgent).Assembly.GetName().Version;
         if (latest <= current) {if(!form.IsDisposed&&form.IsHandleCreated)form.BeginInvoke(new Action(()=>{indicator(false);if(install)status("当前已是最新版本");}));return;}
         if(!form.IsDisposed&&form.IsHandleCreated)form.BeginInvoke(new Action(()=>{indicator(true);status("发现新版本 "+tag+"，点击检查更新安装");}));
         if(!install)return;
         object[] assets = release["assets"] as object[];
         if (assets == null) return;
         string downloadUrl = null, hashUrl = null;
         foreach (object a in assets) {
           var asset = a as Dictionary<string,object>;
           if (asset == null) continue;
           string name = Convert.ToString(asset["name"]);
           string url = Convert.ToString(asset["browser_download_url"]);
           if (!url.StartsWith(AllowedAsset, StringComparison.OrdinalIgnoreCase)) continue;
           if (name == "ABCInput.exe") downloadUrl = url;
           if (name == "SHA256.txt") hashUrl = url;
         }
         if (downloadUrl == null || hashUrl == null) {if(!form.IsDisposed&&form.IsHandleCreated)form.BeginInvoke(new Action(()=>status("新版文件尚未发布完整")));return;}
         string expected;
         using (var web = new WebClient()) {
           web.Headers.Add("User-Agent", "ABCInput-x86-updater");
           string hashList = web.DownloadString(hashUrl);
           Match hit = Regex.Match(hashList, @"(?im)^([0-9a-f]{64})\s+\*?ABCInput\.exe\s*$");
           if (!hit.Success) return;
           expected = hit.Groups[1].Value.ToLowerInvariant();
         }
         string target = Application.ExecutablePath;
         string file = Path.Combine(Path.GetDirectoryName(target), "ABCInput.pending.exe");
         using (var web = new WebClient()) {
           web.Headers.Add("User-Agent", "ABCInput-x86-updater");
           web.DownloadFile(downloadUrl, file);
         }
         string actual;
         using (var stream = File.OpenRead(file))
         using (var sha = SHA256.Create()) {
           actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
         }
         if (actual != expected) { File.Delete(file); return; }
         if (!form.IsDisposed && form.IsHandleCreated) form.BeginInvoke(new Action(() => {
           if (!idle()) return;
           string helper = Path.Combine(Path.GetDirectoryName(target), "ABCUpdater.exe");
           if (!File.Exists(helper)) { status("缺少更新器 ABCUpdater.exe"); return; }
           try {
             var psi = new ProcessStartInfo(helper,
                 Process.GetCurrentProcess().Id + " " + Quote(target) + " " + Quote(file) + " " + expected);
             psi.UseShellExecute = false;
             if (Process.Start(psi) == null) return;
             status("新版本 " + tag + " 已下载，正在切换并重启");
             form.Close();
           } catch (Exception e) { status("无法启动更新器：" + e.Message); }
         }));
       } catch (WebException) { if(install&&!form.IsDisposed&&form.IsHandleCreated)form.BeginInvoke(new Action(()=>status("更新连接失败，请重试"))); }
         catch (Exception) { /* No destructive action on errors. */ }
       finally { Interlocked.Exchange(ref running, 0); }
     });
   };
   manual=()=>check(true);
   form.Shown += (s,e) => check(false);
   poll.Tick += (s,e) => check(false);
   form.FormClosed += (s,e) => poll.Dispose();
   poll.Start();
 }
 static string Quote(string s) { return "\"" + s.Replace("\"", "") + "\""; }
}
