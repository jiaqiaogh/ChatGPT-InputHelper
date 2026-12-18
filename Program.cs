using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.Specialized;
[assembly: AssemblyVersion("0.0.24.0")]
[assembly: AssemblyFileVersion("0.0.24.0")]
class App : Form {
 NativeInput input; Label status; Timer timer; Timer dockTimer; Timer sendTimer; AutomationElement editor,cachedSend; int pasteAttempts; IntPtr target; bool busy; bool awaitingSend; int sendChecks; string sentDraft; string ownedDraft; bool awaitingWrite; int writeChecks; string pendingDraft;
 [STAThread] static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new App());}
 App(){Text="ABC Input x86 v0.0.24";Width=340;Height=640;MaximizeBox=false;MinimizeBox=false;TopMost=false;StartPosition=FormStartPosition.CenterScreen;Font=new Font("Microsoft YaHei UI",10);BackColor=Color.White;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 input=new NativeInput{Multiline=true,Dock=DockStyle.Fill,ImeMode=ImeMode.NoControl,ScrollBars=ScrollBars.Vertical};
 var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=62,Padding=new Padding(7,12,7,5),BackColor=Color.FromArgb(246,248,251)};
 var bind=new SkinButton{Text="识别输入框",AutoSize=true,Height=35,FlatStyle=FlatStyle.Flat,BackColor=Color.White};bind.Click+=(s,e)=>{editor=null;cachedSend=null;awaitingSend=false;awaitingWrite=false;FindTarget();SendButton();if(editor==null)status.Text="未识别，请打开聊天输入框";};
 
 status=new Label{Dock=DockStyle.Top,Height=24,Text="● 等待 ChatGPT",ForeColor=Color.FromArgb(83,106,122),Padding=new Padding(10,3,0,0)};
 var download=new SkinButton{Text="↓  下载附件",Dock=DockStyle.Top,Height=40,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(231,241,254),ForeColor=Color.FromArgb(33,88,158)};download.Click+=(s,e)=>DownloadAttachment(); var inspect=new SkinButton{Text="附件控件检测",Dock=DockStyle.Top,Height=30,FlatStyle=FlatStyle.Flat};inspect.Click+=(s,e)=>InspectAttachment();
 var send=new SkinButton{Text="↑  发送",AutoSize=true,Height=35,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(36,109,217),ForeColor=Color.White};send.Click+=(s,e)=>SendMessage();
 input.SendRequested=SendMessage;input.PasteRequested=PasteAttachment;
 AllowDrop=true;input.AllowDrop=true;
 DragEventHandler enter=(s,e)=>{e.Effect=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;};
 DragEventHandler drop=(s,e)=>{var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null)PasteFiles(files);};
 DragEnter+=enter;DragDrop+=drop;input.DragEnter+=enter;input.DragDrop+=drop;
 bar.Controls.AddRange(new Control[]{bind,send});
 bar.Resize+=(s,e)=>{bind.Width=Math.Max(100,(bar.ClientSize.Width-32)/2);send.Width=bind.Width;};
 bind.AutoSize=false;send.AutoSize=false;
 var header=new Panel{Dock=DockStyle.Top,Height=124,BackColor=Color.FromArgb(248,250,252)};
 var heading=new Label{Text="",Visible=false,Font=new Font(Font.FontFamily,10,FontStyle.Bold),Dock=DockStyle.Fill,Height=30,Padding=new Padding(10,6,0,0),ForeColor=Color.FromArgb(30,45,60)};
 var update=new SkinButton{Text="检查更新",TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(4,0,0,0),Dock=DockStyle.Right,Width=88,Height=30,FlatStyle=FlatStyle.Flat,BackColor=Color.White};
 var updateDot=new Label{Text="●",ForeColor=Color.FromArgb(34,197,94),AutoSize=false,Width=14,Height=20,Visible=false,TextAlign=ContentAlignment.MiddleCenter};
 update.Controls.Add(updateDot);update.Resize+=(s,e)=>{updateDot.Location=new Point(update.ClientSize.Width-17,5);};updateDot.Location=new Point(update.ClientSize.Width-17,5);
 var titleRow=new Panel{Dock=DockStyle.Top,Height=30};
 titleRow.Controls.Add(update);
 header.Controls.Add(inspect);header.Controls.Add(download);header.Controls.Add(status);header.Controls.Add(titleRow);
 SkinTheme.Bind(this,input,header,titleRow,bar,heading,status,bind,send,download,update,updateDot);
 Controls.Add(input);Controls.Add(bar);Controls.Add(header);
 UpdateAgent.Begin(this,()=>input.TextLength==0&&!busy&&!awaitingSend&&!awaitingWrite&&!input.Composing&&downloadChecks==0,
   message=>{if(!IsDisposed)status.Text=message;},available=>{updateDot.Visible=available;},(state,percent)=>{
 update.Text=state;update.Progress=percent;update.Invalidate();
 update.Enabled=state!="下载中"&&state!="校验中"&&state!="正在重启";
 update.BackColor=state=="立即更新"?Color.FromArgb(167,232,177):state=="重试更新"?Color.FromArgb(255,218,218):Color.FromArgb(214,240,215);
 updateDot.BackColor=update.BackColor;
 });
 var pulse=new Timer{Interval=100};int phase=0;
 pulse.Tick+=(s,e)=>{if(update.Text=="立即更新"){phase=(phase+1)%20;update.BackColor=Color.FromArgb(167+Math.Abs(10-phase)*4,232,177+Math.Abs(10-phase)*3);updateDot.BackColor=update.BackColor;}};
 pulse.Start();FormClosed+=(s,e)=>pulse.Dispose();
 var tip=new ToolTip();update.MouseEnter+=(s,e)=>tip.SetToolTip(update,UpdateAgent.VersionInfo);FormClosed+=(s,e)=>tip.Dispose();
 update.Click+=(s,e)=>UpdateAgent.RequestUpdate();updateDot.Click+=(s,e)=>UpdateAgent.RequestUpdate();
 timer=new Timer{Interval=500};timer.Tick+=(s,e)=>{if(busy)return;try{FindWindow();if(!awaitingWrite&&!awaitingSend&&editor==null&&target!=IntPtr.Zero){FindTarget();if(editor!=null)SendButton();}if(downloadChecks>0)CheckDownloadDialog();else RedirectComposerFocus();}catch{editor=null;}};timer.Start(); sendTimer=new Timer{Interval=35};sendTimer.Tick+=(s,e)=>AdvanceSend(); dockTimer=new Timer{Interval=16};dockTimer.Tick+=(s,e)=>{try{DockTarget();}catch{}};dockTimer.Start();FormClosed+=(s,e)=>{dockTimer.Dispose();timer.Dispose();sendTimer.Dispose();}; Shown+=(s,e)=>{FindTarget();SendButton();DockTarget();};
 }
 int downloadChecks; IntPtr downloadTarget;
 [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flags);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder name,int max);
 bool FileNameLike(string name){return System.Text.RegularExpressions.Regex.IsMatch(name??"",@"\.(zip|7z|rar|exe|msi|crx|pdf|docx?|xlsx?|pptx?|csv|txt|json|png|jpe?g|webp|gif|mp4|py|cs|js|md|tar|gz|diff)(?:$|[\s）)】])",System.Text.RegularExpressions.RegexOptions.IgnoreCase);}
 string downloadName; bool waitingPreview;
 string AttachmentName(AutomationElement node,out bool verified){
 verified=false;
 string name=(node.Current.Name??"").Trim(),hint=(node.Current.HelpText??"")+" "+(node.Current.ItemStatus??"")+" "+(node.Current.AutomationId??"");
 object raw;
 if(node.TryGetCurrentPattern(ValuePattern.Pattern,out raw))hint+=" "+((ValuePattern)raw).Current.Value;
 foreach(int id in new[]{30093,30094}){try{var prop=AutomationProperty.LookupById(id);if(prop!=null){object v=node.GetCurrentPropertyValue(prop,true);if(v is string)hint+=" "+(string)v;}}catch{}}
 var sandbox=System.Text.RegularExpressions.Regex.Match(name+" "+hint,@"sandbox:/mnt/data/([^\s?#]+)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 if(sandbox.Success){name=Uri.UnescapeDataString(sandbox.Groups[1].Value);verified=true;}
 else{
 if(System.Text.RegularExpressions.Regex.IsMatch(name+" "+hint,@"https?://|github\.com",System.Text.RegularExpressions.RegexOptions.IgnoreCase))return null;
 name=System.Text.RegularExpressions.Regex.Replace(name,@"^(下载(?:附件|文件)?|Download(?: file| attachment)?)\s*[:：]?\s*","",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 name=System.Text.RegularExpressions.Regex.Replace(name,@"\s*[（(](?:下载|Download)[）)]$","",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 }
 if(!FileNameLike(name)||name.IndexOfAny(new[]{'/','\\',':','?','*','<','>','|'})>=0)return null;
 if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^[^\r\n]+\.[a-zA-Z0-9]{1,5}$"))return null;
 return name;
 }
 void InspectAttachment(){
 try{
 FindWindow();if(target==IntPtr.Zero){status.Text="未检测到 ChatGPT";return;}
 var root=AutomationElement.FromHandle(target);
 var nodes=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.IsOffscreenProperty,false));
 var report=new System.Text.StringBuilder();report.AppendLine("Visible UIA controls: "+nodes.Count);
 foreach(AutomationElement node in nodes){try{
 var c=node.Current;var patterns=node.GetSupportedPatterns();
 report.AppendLine("Name="+c.Name+" | ID="+c.AutomationId+" | Type="+c.ControlType.ProgrammaticName+" | HWND="+c.NativeWindowHandle+" | Class="+c.ClassName+" | Enabled="+c.IsEnabled+" | Rect="+c.BoundingRectangle);
 report.Append("Patterns: ");foreach(var pat in patterns)report.Append(pat.ProgrammaticName+" ");report.AppendLine();
 report.AppendLine("HelpText="+c.HelpText+" | ItemStatus="+c.ItemStatus);
 foreach(int id in new[]{30091,30092,30093,30094,30095,30096,30100}){try{var prop=AutomationProperty.LookupById(id);if(prop!=null){object v=node.GetCurrentPropertyValue(prop,true);if(v!=AutomationElement.NotSupported)report.AppendLine(prop.ProgrammaticName+"="+v);}}catch{}}
 }catch{}}
 using(var dialog=new Form{Text="附件控件检测（仅本地读取）",Width=850,Height=600,StartPosition=FormStartPosition.CenterParent}){
 var box=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Dock=DockStyle.Fill,Text=report.ToString()};
 var save=new Button{Text="保存检测报告",Dock=DockStyle.Bottom,Height=36};
 save.Click+=(s,e)=>{using(var picker=new SaveFileDialog{FileName="Attachment_UIA.txt",Filter="Text (*.txt)|*.txt"}){if(picker.ShowDialog(dialog)==DialogResult.OK)System.IO.File.WriteAllText(picker.FileName,report.ToString(),System.Text.Encoding.UTF8);}};
 dialog.Controls.Add(box);dialog.Controls.Add(save);dialog.ShowDialog(this);}
 }catch(Exception ex){status.Text="控件检测失败："+ex.Message;}
 }
 void DownloadAttachment(){
 if(busy||awaitingSend||awaitingWrite||downloadChecks>0)return;
 try{FindWindow();if(target==IntPtr.Zero){status.Text="未检测到 ChatGPT";return;}
 var root=AutomationElement.FromHandle(target);
 var nodes=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.IsOffscreenProperty,false));
 AutomationElement chosen=null;string filename=null;bool confirmed=false;int candidates=0;
 foreach(AutomationElement node in nodes){try{object raw;
 if(!node.Current.IsEnabled||!node.TryGetCurrentPattern(InvokePattern.Pattern,out raw))continue;
 var rect=node.Current.BoundingRectangle;if(rect.IsEmpty||rect.Width<=0||rect.Height<=0)continue;
 bool verified;string name=AttachmentName(node,out verified);if(name==null)continue;
 if(confirmed&&!verified)continue;
 if(verified&&!confirmed)candidates=0;
 chosen=node;filename=name;confirmed=verified;candidates++;
 }catch{}}
 if(chosen==null){status.Text="未发现附件调用接口，请滚动到附件链接";return;}
 if(!confirmed||candidates>1){if(MessageBox.Show(this,"下载当前识别到的文件？\n"+filename+(confirmed?"":"\n链接地址未由 ChatGPT 控件公开，请确认是附件。"),"确认附件",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;}
 downloadTarget=target;downloadName=filename;waitingPreview=true;
 ((InvokePattern)chosen.GetCurrentPattern(InvokePattern.Pattern)).Invoke();downloadChecks=40;status.Text="正在打开附件："+filename;
 }catch{downloadChecks=0;waitingPreview=false;status.Text="附件下载调用失败";}}
 bool TryPreviewDownload(){
 if(!waitingPreview||!IsWindow(downloadTarget))return false;
 var root=AutomationElement.FromHandle(downloadTarget);
 var nodes=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.IsOffscreenProperty,false));
 bool filenameVisible=false;AutomationElement button=null;int count=0;
 foreach(AutomationElement node in nodes){try{
 string name=(node.Current.Name??"").Trim();
 if(name==downloadName&&node.Current.ControlType!=ControlType.Hyperlink&&node.Current.ControlType!=ControlType.Button)filenameVisible=true;
 object raw;
 if(node.Current.ControlType==ControlType.Button&&node.Current.IsEnabled&&
 (name=="下载"||name=="下载文件"||name.Equals("Download",StringComparison.OrdinalIgnoreCase)||name.Equals("Download file",StringComparison.OrdinalIgnoreCase))&&node.TryGetCurrentPattern(InvokePattern.Pattern,out raw)){button=node;count++;}
 }catch{}}
 if(!filenameVisible||count!=1)return false;
 waitingPreview=false;((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();status.Text="已点击附件下载，等待保存窗口";return true;
 }
 void CheckDownloadDialog(){
 if(--downloadChecks==0){waitingPreview=false;status.Text="未确认保存到桌面，请检查附件预览或默认下载目录";return;}
 try{IntPtr h=GetForegroundWindow();if(h==IntPtr.Zero||h==downloadTarget){TryPreviewDownload();return;}
 var cls=new System.Text.StringBuilder(64);GetClassName(h,cls,cls.Capacity);if(cls.ToString()!="#32770"){TryPreviewDownload();return;}
 uint a,b;GetWindowThreadProcessId(h,out a);GetWindowThreadProcessId(downloadTarget,out b);
 if(GetAncestor(h,3)!=downloadTarget&&a!=b)return;
 var dialog=AutomationElement.FromHandle(h);string title=dialog.Current.Name??"";
 if(!(title.Contains("另存为")||title.Contains("保存")||title.IndexOf("Save",StringComparison.OrdinalIgnoreCase)>=0))return;
 var edits=dialog.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));AutomationElement filename=null;
 foreach(AutomationElement edit in edits){if(edit.Current.AutomationId=="1001"){if(filename!=null)return;filename=edit;}}
 if(filename==null)return;object raw;if(!filename.TryGetCurrentPattern(ValuePattern.Pattern,out raw))return;
 var value=(ValuePattern)raw;string name=System.IO.Path.GetFileName(value.Current.Value);if(String.IsNullOrWhiteSpace(name)||!FileNameLike(name))return;
 string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);if(!System.IO.Directory.Exists(desktop))return;
 string path=System.IO.Path.Combine(desktop,name);int n=1;while(System.IO.File.Exists(path)||System.IO.Directory.Exists(path)){path=System.IO.Path.Combine(desktop,System.IO.Path.GetFileNameWithoutExtension(name)+" ("+(n++)+")"+System.IO.Path.GetExtension(name));}
 var save=dialog.FindFirst(TreeScope.Descendants,new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.AutomationIdProperty,"1")));
 if(save==null||!save.Current.IsEnabled||!save.TryGetCurrentPattern(InvokePattern.Pattern,out raw))return;
 string label=save.Current.Name??"";if(!label.Contains("保存")&&label.IndexOf("Save",StringComparison.OrdinalIgnoreCase)<0)return;
 value.SetValue(path);if(value.Current.Value!=path)return;downloadChecks=0;waitingPreview=false;((InvokePattern)raw).Invoke();status.Text="已请求保存到桌面："+System.IO.Path.GetFileName(path);
 }catch{downloadChecks=0;status.Text="自动保存未确认，请手动检查保存窗口";}}
 void FindWindow(){
 if(target!=IntPtr.Zero&&IsWindow(target))return;
 IntPtr h=IntPtr.Zero;foreach(var p in Process.GetProcessesByName("ChatGPT")){try{if(p.MainWindowHandle!=IntPtr.Zero){h=p.MainWindowHandle;break;}}catch{}finally{p.Dispose();}}
 if(h!=target){target=h;editor=null;cachedSend=null;awaitingSend=false;awaitingWrite=false;ownedDraft=null;status.Text=h==IntPtr.Zero?"等待 ChatGPT | x86":"● 已连接 ChatGPT";}
 }
 [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left,Top,Right,Bottom; }
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RECT r);
 [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int cmd);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attribute,out RECT r,int size);
 bool hiddenForTarget; bool dockTopmost;
 RECT VisibleRect(IntPtr h,RECT fallback){try{RECT r;if(DwmGetWindowAttribute(h,9,out r,Marshal.SizeOf(typeof(RECT)))==0&&r.Right>r.Left&&r.Bottom>r.Top)return r;}catch{}return fallback;}
 void DockTarget(){
 if(target==IntPtr.Zero||!IsWindow(target)){if(dockTopmost){SetWindowPos(Handle,new IntPtr(-2),0,0,0,0,0x0013);dockTopmost=false;}if(hiddenForTarget){ShowWindow(Handle,4);hiddenForTarget=false;}return;}
 if(IsIconic(target)){if(!hiddenForTarget){ShowWindow(Handle,0);hiddenForTarget=true;}return;}
 if(hiddenForTarget){ShowWindow(Handle,4);hiddenForTarget=false;}
 RECT raw,own;if(!GetWindowRect(target,out raw)||!GetWindowRect(Handle,out own))return;
 RECT r=VisibleRect(target,raw),v=VisibleRect(Handle,own);
 var area=Screen.FromHandle(target).WorkingArea;int w=Math.Min(340,area.Width);int x=r.Right;
 if(x+w>area.Right)x=r.Right-w;
 x=Math.Max(area.Left,Math.Min(x,area.Right-w));int y=Math.Max(area.Top,Math.Min(r.Top,area.Bottom-160));int h=Math.Min(area.Bottom-y,Math.Max(160,Math.Min(r.Bottom,area.Bottom)-y));
 // Align visible frames, not the invisible resize borders.
 int left=v.Left-own.Left,top=v.Top-own.Top,right=own.Right-v.Right,bottom=own.Bottom-v.Bottom;
 int nx=x-left,ny=y-top,nw=w+left+right,nh=h+top+bottom;
 if(own.Left!=nx||own.Top!=ny||own.Right-own.Left!=nw||own.Bottom-own.Top!=nh)SetWindowPos(Handle,IntPtr.Zero,nx,ny,nw,nh,0x0010|0x0004);
 IntPtr foreground=GetForegroundWindow();bool active=foreground==target||foreground==Handle;
 // Keep the side panel above ChatGPT even when it overlaps at the screen edge, without activating it.
 if(active!=dockTopmost){if(SetWindowPos(Handle,new IntPtr(active?-1:-2),0,0,0,0,0x0013))dockTopmost=active;}
 }
 void FindTarget(){FindWindow();if(EditorValid())return;cachedSend=null;if(target==IntPtr.Zero){status.Text="未检测到 ChatGPT";return;}editor=null;IntPtr h=target;
 try{var root=AutomationElement.FromHandle(h);var all=root.FindAll(TreeScope.Descendants,new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document)));AutomationElement match=null;int count=0;
 foreach(AutomationElement a in all){string n=(a.Current.Name??"").ToLowerInvariant();string id=a.Current.AutomationId??"";object pat;if((id=="prompt-textarea"||n.Contains("询问 chatgpt")||n.Contains("ask chatgpt")||n.Contains("message chatgpt"))&&a.TryGetCurrentPattern(ValuePattern.Pattern,out pat)&&!((ValuePattern)pat).Current.IsReadOnly){match=a;count++;}}
 if(count==1){editor=match;status.Text="● 已连接 ChatGPT";}else status.Text="已检测 ChatGPT；未找到可写输入框 | x86";
 }catch{status.Text="已检测 ChatGPT；无法读取输入框";}}
 bool EditorValid(){try{object raw;return editor!=null&&!editor.Current.IsOffscreen&&editor.Current.IsEnabled&&editor.TryGetCurrentPattern(ValuePattern.Pattern,out raw)&&!((ValuePattern)raw).Current.IsReadOnly;}catch{return false;}}
 string Normalize(string value){return (value??"").Replace("\r\n","\n").Replace("\r","\n");}
 bool Matches(string expected){
 if(editor==null)return false;
 string wanted=Normalize(expected);object raw;
 // Prefer the document text: Chromium may expose a stale ValuePattern.
 try{if(editor.TryGetCurrentPattern(TextPattern.Pattern,out raw)){
 string text=Normalize(((TextPattern)raw).DocumentRange.GetText(-1));
 return text==wanted||text==wanted+"\n";
 }}catch{}
 try{if(editor.TryGetCurrentPattern(ValuePattern.Pattern,out raw))return Normalize(((ValuePattern)raw).Current.Value)==wanted;}catch{}return false;
 }
 AutomationElement SendButton(){
 try{object raw;if(cachedSend!=null&&cachedSend.Current.IsEnabled&&!cachedSend.Current.IsOffscreen&&IsSend(cachedSend)&&cachedSend.TryGetCurrentPattern(InvokePattern.Pattern,out raw))return cachedSend;}catch{}cachedSend=null;
 try{var root=AutomationElement.FromHandle(target);var buttons=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));AutomationElement match=null;int count=0;
 foreach(AutomationElement button in buttons){string name=(button.Current.Name??"").Trim().ToLowerInvariant();string id=button.Current.AutomationId??"";object raw;
 if((id=="send-button"||name=="发送"||name=="发送消息"||name=="send"||name=="send message"||name=="send prompt")&&button.Current.IsEnabled&&!button.Current.IsOffscreen&&button.TryGetCurrentPattern(InvokePattern.Pattern,out raw)){match=button;count++;}}
 cachedSend=count==1?match:null;return cachedSend;}catch{return null;}
 }
 bool IsSend(AutomationElement button){string n=(button.Current.Name??"").Trim().ToLowerInvariant();return button.Current.AutomationId=="send-button"||n=="发送"||n=="发送消息"||n=="send"||n=="send message"||n=="send prompt";}
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 bool FocusTarget(){try{FindTarget();if(editor==null||target==IntPtr.Zero)return false;
 uint own=GetCurrentThreadId(),other=GetWindowThreadProcessId(target,IntPtr.Zero);bool attached=false;
 try{if(other!=0&&other!=own)attached=AttachThreadInput(own,other,true);SetForegroundWindow(target);editor.SetFocus();}
 finally{if(attached)AttachThreadInput(own,other,false);}
 return GetForegroundWindow()==target&&Automation.Compare(AutomationElement.FocusedElement,editor);
 }catch{editor=null;cachedSend=null;return false;}}
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,IntPtr processId);
 [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")] static extern bool AttachThreadInput(uint source,uint destination,bool attach);
 [DllImport("user32.dll")] static extern IntPtr SetFocus(IntPtr hwnd);
 [DllImport("user32.dll")] static extern IntPtr GetFocus();
 bool ComposerFocused(){
 try{
 var focused=AutomationElement.FocusedElement;if(focused==null)return false;
 if(editor==null||!Automation.Compare(focused,editor)){
 string id=focused.Current.AutomationId??"",name=(focused.Current.Name??"").ToLowerInvariant();
 if(id!="prompt-textarea"&&!name.Contains("询问 chatgpt")&&!name.Contains("ask chatgpt")&&!name.Contains("message chatgpt"))return false;
 editor=null;cachedSend=null;FindTarget();
 }
 return editor!=null&&Automation.Compare(AutomationElement.FocusedElement,editor);
 }catch{editor=null;return false;}
 }
 bool HelperKeyboardFocused(){return GetForegroundWindow()==Handle&&GetFocus()==input.Handle;}
 void RedirectComposerFocus(){
 if(busy||awaitingSend||awaitingWrite||downloadChecks>0||target==IntPtr.Zero||GetForegroundWindow()!=target||!ComposerFocused())return;
 uint own=GetCurrentThreadId(),other=GetWindowThreadProcessId(target,IntPtr.Zero);
 bool attached=false;
 try{
 if(other!=0&&other!=own)attached=AttachThreadInput(own,other,true);
 if(GetForegroundWindow()!=target||!ComposerFocused())return;
 SetForegroundWindow(Handle);Activate();input.Focus();SetFocus(input.Handle);
 }finally{if(attached)AttachThreadInput(own,other,false);}
 if(GetForegroundWindow()==Handle){input.Focus();SetFocus(input.Handle);}
 if(HelperKeyboardFocused()){input.SelectionStart=input.TextLength;input.SelectionLength=0;status.Text="● 已连接 ChatGPT";}
 
 }
 void Restore(){Activate();input.Focus();}
 bool WriteText(string draft){try{FindTarget();object raw;if(editor==null||!editor.TryGetCurrentPattern(ValuePattern.Pattern,out raw))return false;var value=(ValuePattern)raw;if(value.Current.IsReadOnly)return false;value.SetValue(draft);return true;}catch{return false;}}
 void SendMessage(){if(input.Composing||busy||awaitingSend||awaitingWrite||String.IsNullOrWhiteSpace(input.Text))return;busy=true;try{
 FindTarget();if(editor==null){status.Text="未识别输入框，保留草稿";return;}
 string draft=input.Text;bool same=Matches(draft);
 
 pendingDraft=draft;writeChecks=0;pasteAttempts=0;writeClock.Restart();lastPasteMs=0;
 if(!same){pasteAttempts++;if(!WriteText(draft)){status.Text="直接写入失败，保留草稿";return;}ownedDraft=draft;}
 awaitingWrite=true;
 }catch{status.Text="发送未确认，保留草稿";}finally{busy=false;}
 if(awaitingWrite){sendTimer.Start();AdvanceSend();}}
 readonly Stopwatch writeClock=new Stopwatch(),sentClock=new Stopwatch(); long lastPasteMs;
 void AdvanceSend(){
 if(busy)return;
 sendTimer.Stop();busy=true;
 try{FindWindow();if(awaitingWrite)CheckWrite();if(awaitingSend)CheckSent();}
 catch{awaitingWrite=false;awaitingSend=false;status.Text="发送未确认，保留草稿";}
 finally{busy=false;if(awaitingWrite||awaitingSend)sendTimer.Start();}
 }
 void CheckWrite(){
 try{FindTarget();if(editor!=null&&Matches(pendingDraft)){
 ownedDraft=pendingDraft;var button=SendButton();if(button!=null){
 awaitingWrite=false;sentDraft=pendingDraft;awaitingSend=true;sendChecks=0;sentClock.Restart();
 ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();if(GetForegroundWindow()==target)Restore();return;}}
 }catch{awaitingWrite=false;awaitingSend=false;status.Text="发送按钮调用失败，保留草稿";if(GetForegroundWindow()==target)Restore();return;}
 if(writeClock.ElapsedMilliseconds-lastPasteMs>=1500&&pasteAttempts<3&&editor!=null&&!Matches(pendingDraft)&&input.Text==pendingDraft&&(GetForegroundWindow()==Handle||GetForegroundWindow()==target)){pasteAttempts++;lastPasteMs=writeClock.ElapsedMilliseconds;WriteText(pendingDraft);}
 if(writeClock.ElapsedMilliseconds>=6000){awaitingWrite=false;status.Text="无法确认文字或发送按钮，请检查 ChatGPT";if(GetForegroundWindow()==target)Restore();}}
 void CheckSent(){FindTarget();if(editor!=null&&Matches("")){awaitingSend=false;ownedDraft=null;if(input.Text==sentDraft)input.Clear();status.Text="● 已连接 ChatGPT";return;}if(sentClock.ElapsedMilliseconds>=6000){awaitingSend=false;status.Text="发送未确认，保留草稿";}}
 bool PasteAttachment(){if(!Clipboard.ContainsImage()&&!Clipboard.ContainsFileDropList())return false;try{if(!FocusTarget()){status.Text="未确认 ChatGPT 输入焦点，附件未传递";return true;}SendKeys.SendWait("^v");status.Text="已传递附件粘贴，请检查 ChatGPT 附件预览";return true;}catch{status.Text="附件粘贴失败";return true;}finally{Restore();}}
 void PasteFiles(string[] files){try{var list=new StringCollection();list.AddRange(files);Clipboard.SetFileDropList(list);PasteAttachment();}catch{status.Text="文件传递失败";}}
}
class NativeInput : TextBox {
 public bool Composing; public Action SendRequested; public Func<bool> PasteRequested;
 [DllImport("imm32.dll")] static extern IntPtr ImmGetContext(IntPtr hwnd);
 [DllImport("imm32.dll")] static extern bool ImmReleaseContext(IntPtr hwnd,IntPtr context);
 [DllImport("imm32.dll")] static extern bool ImmGetOpenStatus(IntPtr context);
 [DllImport("imm32.dll")] static extern bool ImmGetConversionStatus(IntPtr context,out uint conversion,out uint sentence);
 [DllImport("imm32.dll")] static extern bool ImmSetOpenStatus(IntPtr context,bool open);
 [DllImport("imm32.dll")] static extern bool ImmSetConversionStatus(IntPtr context,uint conversion,uint sentence);
 [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint thread);
 [DllImport("imm32.dll",CharSet=CharSet.Unicode)] static extern uint ImmGetDescription(IntPtr layout,System.Text.StringBuilder description,uint size);
 bool IsAbc(IntPtr layout){
 var name=new System.Text.StringBuilder(256);ImmGetDescription(layout,name,256);
 string value=name.ToString();return value.IndexOf("ABC",StringComparison.OrdinalIgnoreCase)>=0||value.Contains("智能ABC")||value.Contains("智能 ABC");
 }
 void RestoreIme(){
 if(Composing||!Focused||!IsHandleCreated)return;
 try{
 if(!IsAbc(GetKeyboardLayout(0))){
 foreach(InputLanguage language in InputLanguage.InstalledInputLanguages){
 if(IsAbc(language.Handle)||language.LayoutName.IndexOf("ABC",StringComparison.OrdinalIgnoreCase)>=0){
 InputLanguage.CurrentInputLanguage=language;break;}
 }}
 if(!IsAbc(GetKeyboardLayout(0)))return;
 IntPtr context=ImmGetContext(Handle);if(context==IntPtr.Zero)return;
 try{
 if(!ImmGetOpenStatus(context))ImmSetOpenStatus(context,true);
 uint conversion,sentence;
 if(ImmGetConversionStatus(context,out conversion,out sentence)){
 // Native Chinese + Chinese punctuation; half-width letters/numbers.
 uint desired=(conversion|0x0001u|0x0400u)&~0x0008u;
 if(desired!=conversion)ImmSetConversionStatus(context,desired,sentence);
 }
 }finally{ImmReleaseContext(Handle,context);}
 }catch{}
 }
 protected override void WndProc(ref Message m){if(m.Msg==0x0007){base.WndProc(ref m);RestoreIme();if(IsHandleCreated)BeginInvoke(new Action(RestoreIme));return;}if(m.Msg==0x10D)Composing=true; if(m.Msg==0x10E){base.WndProc(ref m);Composing=false;return;} if(m.Msg==0x302&&PasteRequested!=null&&PasteRequested())return; base.WndProc(ref m);}
 protected override bool ProcessCmdKey(ref Message m,Keys key){if(!Composing&&key==(Keys.Control|Keys.V)&&PasteRequested!=null&&PasteRequested())return true;if(!Composing&&key==(Keys.Control|Keys.Enter)){SelectedText=Environment.NewLine;return true;}if(!Composing&&key==Keys.Enter){if(SendRequested!=null)SendRequested();return true;}return base.ProcessCmdKey(ref m,key);}
}

 // Shared theme renderer; native TextBox and native IME remain unchanged.
 class SkinButton : Button {
 public int Radius=10; public int Progress=-1;
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(Progress>=0){using(var brush=new SolidBrush(Color.FromArgb(160,34,155,67)))e.Graphics.FillRectangle(brush,0,Height-4,Width*Math.Min(100,Progress)/100,4);}}
 protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Round();}
 public void Round(){
 if(Width<2||Height<2)return;
 int d=Math.Min(Radius*2,Math.Min(Width,Height));
 using(var path=new System.Drawing.Drawing2D.GraphicsPath()){
 path.AddArc(0,0,d,d,180,90);path.AddArc(Width-d-1,0,d,d,270,90);
 path.AddArc(Width-d-1,Height-d-1,d,d,0,90);path.AddArc(0,Height-d-1,d,d,90,90);path.CloseFigure();
 var previous=Region;Region=new Region(path);if(previous!=null)previous.Dispose();
 }}
 }
 static class SkinTheme {
 static Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
 static readonly string[] Palette={"E8F6EA","FFFFFF","193B26","528266","D6F0D7","187C35","229B43","B6DCC0"};
 public static void Bind(Form form,TextBox input,Panel header,Panel title,Panel bar,Label heading,Label status,Button bind,Button send,Button download,Button update,Label dot){
 var a=Palette;
 Color bg=C(a[0]),surface=C(a[1]),fg=C(a[2]),muted=C(a[3]),button=C(a[4]),accent=C(a[5]),primary=C(a[6]),border=C(a[7]);
 form.BackColor=bg;header.BackColor=bg;title.BackColor=bg;bar.BackColor=bg;
 heading.ForeColor=fg;status.ForeColor=muted;input.BackColor=surface;input.ForeColor=fg;
 input.BorderStyle=BorderStyle.FixedSingle;
 foreach(Button x in new[]{bind,send,download,update}){
 x.FlatStyle=FlatStyle.Flat;x.FlatAppearance.BorderColor=border;x.FlatAppearance.BorderSize=1;
 x.FlatAppearance.MouseOverBackColor=ControlPaint.Light(x==send?primary:button,0.15f);
 x.FlatAppearance.MouseDownBackColor=ControlPaint.Dark(x==send?primary:button,0.12f);
 x.BackColor=x==send?primary:button;x.ForeColor=x==send?Color.White:(x==download?accent:fg);
 var rounded=x as SkinButton;if(rounded!=null){rounded.Radius=10;rounded.Round();}
 }
 dot.BackColor=update.BackColor;dot.ForeColor=C("22C55E");
 }
 }
