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
 public static string VersionInfo="当前版本 "+typeof(UpdateAgent).Assembly.GetName().Version.ToString(3);
 static Action manual;
 public static void RequestUpdate(){if(manual!=null)manual();}
 static System.Windows.Forms.Timer poll;
 public static void Begin(Form form, Func<bool> idle, Action<string> status, Action<bool> indicator, Action<string,int> feedback) {
   poll = new System.Windows.Forms.Timer { Interval = 60000 };
   Action<bool> check = install => {
     if (install&&!idle()){status("请先发送或清空草稿，再更新");return;}
     if (Interlocked.Exchange(ref running, 1) != 0){if(install)status("正在检测更新，请稍候");return;}
     if(install)feedback("检测中",-1);
     Action<string,int> show=(state,percent)=>{if(!form.IsDisposed&&form.IsHandleCreated)form.BeginInvoke(new Action(()=>feedback(state,percent)));};
     ThreadPool.QueueUserWorkItem(_ => {
       try {
         ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
         Dictionary<string,object> release;
         using (var web = new WebClient()) {
           web.Headers.Add("User-Agent", "ABCInput-x86-updater");
           web.Headers.Add("Accept", "application/vnd.github+json");
           release = new JavaScriptSerializer().DeserializeObject(web.DownloadString(Api)) as Dictionary<string,object>;
         }
         if (release == null) throw new InvalidDataException();
         string tag = Convert.ToString(release["tag_name"]);
         if (!Regex.IsMatch(tag, @"^v\d+\.\d+\.\d+$")) throw new InvalidDataException();
         Version latest = new Version(tag.Substring(1));
         Version current = typeof(UpdateAgent).Assembly.GetName().Version;
         VersionInfo="当前 "+current.ToString(3)+" | 最新 "+latest.ToString(3);
         if (latest <= current) {show("检查更新",-1);if(!form.IsDisposed&&form.IsHandleCreated)form.BeginInvoke(new Action(()=>{indicator(false);if(install)status("当前已是最新版本");}));return;}
         if(!form.IsDisposed&&form.IsHandleCreated)form.BeginInvoke(new Action(()=>{indicator(true);status("发现新版本 "+tag+"，点击检查更新安装");}));
         if(!install){show("立即更新",-1);return;}
         object[] assets = release["assets"] as object[];
         if (assets == null) throw new InvalidDataException();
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
         if (downloadUrl == null || hashUrl == null) {show("重试更新",-1);if(!form.IsDisposed&&form.IsHandleCreated)form.BeginInvoke(new Action(()=>status("新版文件尚未发布完整")));return;}
         string expected;
         using (var web = new WebClient()) {
           web.Headers.Add("User-Agent", "ABCInput-x86-updater");
           string hashList = web.DownloadString(hashUrl);
           Match hit = Regex.Match(hashList, @"(?im)^([0-9a-f]{64})\s+\*?ABCInput\.exe\s*$");
           if (!hit.Success) throw new InvalidDataException();
           expected = hit.Groups[1].Value.ToLowerInvariant();
         }
         string target = Application.ExecutablePath;
         string file = Path.Combine(Path.GetDirectoryName(target), "ABCInput.pending.exe");
         using (var web = new WebClient()) {
           web.Headers.Add("User-Agent", "ABCInput-x86-updater");
           show("下载中",0);
           using(var done=new ManualResetEvent(false)){
             Exception error=null;bool cancelled=false;
             web.DownloadProgressChanged+=(s,e)=>show("下载中",e.ProgressPercentage);
             web.DownloadFileCompleted+=(s,e)=>{error=e.Error;cancelled=e.Cancelled;done.Set();};
             web.DownloadFileAsync(new Uri(downloadUrl),file);done.WaitOne();
             if(error!=null)throw error;if(cancelled)throw new IOException("Download cancelled");
           }
         }
         show("校验中",100);
         string actual;
         using (var stream = File.OpenRead(file))
         using (var sha = SHA256.Create()) {
           actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
         }
         if (actual != expected) { File.Delete(file); throw new InvalidDataException("SHA256 mismatch"); }
         if (!form.IsDisposed && form.IsHandleCreated) form.BeginInvoke(new Action(() => {
           if (!idle()) {feedback("立即更新",-1);status("请先发送或清空草稿，再更新");return;}
           string helper = Path.Combine(Path.GetDirectoryName(target), "ABCUpdater.exe");
           if (!File.Exists(helper)) { status("缺少更新器 ABCUpdater.exe");feedback("重试更新",-1); return; }
           try {
             var psi = new ProcessStartInfo(helper,
                 Process.GetCurrentProcess().Id + " " + Quote(target) + " " + Quote(file) + " " + expected);
             psi.UseShellExecute = false;
             if (Process.Start(psi) == null) {feedback("重试更新",-1);return;}
             feedback("正在重启",100);
             status("新版本 " + tag + " 已下载，正在切换并重启");
             form.Close();
           } catch (Exception e) { status("无法启动更新器：" + e.Message);feedback("重试更新",-1); }
         }));
       } catch (WebException) { if(install)show("重试更新",-1); if(install&&!form.IsDisposed&&form.IsHandleCreated)form.BeginInvoke(new Action(()=>status("更新连接失败，请重试"))); }
         catch (Exception) { if(install)show("重试更新",-1); }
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
