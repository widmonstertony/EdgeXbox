using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Reflection;
using System.Globalization;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Security.Cryptography;
using Microsoft.Win32;

[assembly: AssemblyTitle("EdgeXbox Setup")]
[assembly: AssemblyProduct("EdgeXbox")]
[assembly: AssemblyVersion("0.2.0.0")]

internal sealed class Component {
 public readonly string Name, Url, Hash, Args;
 public Component(string name,string url,string hash,string args){
  Name=name;Url="https://github.com/"+url;Hash=hash;Args=args;
 }
 public string FileName {get{return Path.GetFileName(new Uri(Url).AbsolutePath);}}
}

internal static class Bootstrap {
 public static bool Chinese=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="zh";
 public static string T(string zh,string en){return Chinese?zh:en;}
 internal const string DriverArgs="/exenoui /qn /norestart";
 internal static readonly Component Pad=new Component("PadSense CE 0.3.2",
  "PadSense/PadSense-CE/releases/download/v0.3.2/PadSense-Setup-0.3.2.exe",
  "2E77D124120F95DF58AEF027EB2C6936D2FB9AA2AC38874E53FFC588DAAD868F",
  "/SP- /VERYSILENT /NORESTART /RESTARTEXITCODE=3010 /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS");
 internal static readonly Component Hid=new Component("HidHide 1.5.230",
  "nefarius/HidHide/releases/download/v1.5.230.0/HidHide_1.5.230_x64.exe",
  "F4BBBCB82E6258641B887C74BC81C4C5F66E4AA811808DFC304347687B7605F6",DriverArgs);
 internal static readonly Component Bus=new Component("ViGEmBus 1.22.0",
  "nefarius/ViGEmBus/releases/download/v1.22.0/ViGEmBus_1.22.0_x64_x86_arm64.exe",
  "89220A7865076B342892F98865F3499FB7C4CFD673159E89D352C360FD014C6A",DriverArgs);
 public static readonly Component[] All={Pad,Hid,Bus};
 static readonly string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static readonly string Installed=Path.Combine(Local,"EdgeXboxPortable");
 static readonly string Old=Path.Combine(Local,"EdgeXbox","EdgeXbox.exe");
 static readonly string ResumeDir=Path.Combine(Local,"EdgeXboxSetup");
 static readonly string ResumeExe=Path.Combine(ResumeDir,"EdgeXbox-0.2.0.exe");
 static readonly string ResumeCommand="\""+ResumeExe+"\" --resume";
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string RunOnce=@"Software\Microsoft\Windows\CurrentVersion\RunOnce";
 const string ResumeName="EdgeXboxResume-0.2.0";
 static readonly string[] Assets={"Setup.ps1","DetectEdge.exe","EdgeXbox.exe","EdgeReconnect.exe","Nefarius.ViGEm.Client.dll","THIRD-PARTY.md"};
 public static bool Existing {get{return File.Exists(Path.Combine(Installed,"EdgeXbox.install"));}}
 public static bool Legacy {get{return File.Exists(Old)&&(File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"EdgeXbox.lnk"))||Running(Old));}}
 static bool Running(string path){
  foreach(Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path)))using(p){
   try{if(p.SessionId==Process.GetCurrentProcess().SessionId&&String.Equals(p.MainModule.FileName,path,StringComparison.OrdinalIgnoreCase))return true;}catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
  }
  return false;
 }
 public static bool Service(string name){
  using(RegistryKey k=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+name))return k!=null;
 }
 public static bool Active(string name){
  using(var c=new System.ServiceProcess.ServiceController(name)){
   try{return c.Status==System.ServiceProcess.ServiceControllerStatus.Running;}catch(InvalidOperationException){return false;}
  }
 }
 public static bool Has(Component c){
  if(c==Pad)return File.Exists(EdgePair.Bridge)&&Service("PadSenseHide")&&Service("usbip2_ude")&&Service("usbip2_filter");
  if(c==Hid)return File.Exists(EdgePair.Hide)&&Service("HidHide");
  return Service("ViGEmBus");
 }
 static string InstalledVersion(string name){
  foreach(var key in new[]{@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"})
   using(var root=Registry.LocalMachine.OpenSubKey(key)){
    if(root==null)continue;
    foreach(string child in root.GetSubKeyNames())using(var app=root.OpenSubKey(child)){
     if(app!=null&&String.Equals(name,app.GetValue("DisplayName") as string,StringComparison.OrdinalIgnoreCase))return app.GetValue("DisplayVersion","unknown").ToString();
    }
   }
  return null;
 }
 public static void CheckConflicts(){
  if(!Environment.Is64BitProcess||Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE")!="AMD64")
   throw new Exception(T("需要 Windows x64。","Windows x64 is required."));
  string pv=InstalledVersion("PadSense");
  string hv=InstalledVersion("HidHide");
  if(!Has(Pad)&&((pv!=null&&pv!="0.3.2")||(pv!=null&&!File.Exists(EdgePair.Bridge))||Running(EdgePair.Bridge)))
   throw new Exception(T("检测到其他版本、自定义路径或正在运行的残缺 PadSense。请先关闭并检查原安装。","Existing PadSense is running, incomplete or in a custom location. Close it and check its installation."));
  if(!Has(Hid)&&((hv!=null&&hv!="1.5.230")||Service("HidHide")&&!File.Exists(EdgePair.Hide)))
   throw new Exception(T("已有其他 HidHide 安装，未覆盖。请检查默认目录与版本。","Conflicting HidHide installation. Check the default location and version."));
 }
 public static string Status(){
  var lines=new List<string>();
  foreach(var c in All){
   string name=c==Bus?"ViGEmBus":c==Hid?"HidHide":"PadSense";
   bool present=Has(c);
   string indicator=present?T("已检测到  ","Found  "):T("缺少组件  ","Missing  ");
   if(present&&!Active(c==Pad?"usbip2_ude":name))indicator=T("驱动尚未启动  ","Driver inactive  ");
   lines.Add(indicator+(present?name:c.Name));
  }
  lines.Add("EdgeXbox   "+(Legacy?T("已有本机版","original local install"):Existing?T("已安装","installed"):T("待安装","ready for setup")));
  return String.Join(Environment.NewLine,lines);
 }
 static void Verify(Stream file,Component c){
  using(var sha=SHA256.Create()){
   if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!=c.Hash)
    throw new InvalidDataException(c.Name+T(" 校验失败，已阻止运行。"," SHA-256 mismatch. Execution blocked."));
  }
 }
 static string Download(Component c,string folder,Action<string> log){
  string file=Path.Combine(folder,c.FileName);
  log(T("正在从官方 GitHub 下载 ","Downloading from the publisher on GitHub: ")+c.Name);
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  using(var wc=new WebClient()){
   wc.Headers[HttpRequestHeader.UserAgent]="EdgeXboxSetup/0.2.0";
   wc.DownloadFile(c.Url,file);
  }
  using(var data=File.OpenRead(file))Verify(data,c);
  log(c.Name+T("  SHA-256 已通过","  SHA-256 verified"));return file;
 }
 static int InstallVendor(Component c,string folder,Action<string> log){
  string path=Download(c,folder,log);
  log(T("安装中，请留意 Windows 管理员确认窗口  ","Installing. Check for a Windows administrator prompt.  ")+c.Name);
  using(var locked=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
   Verify(locked,c);
   using(var p=Process.Start(new ProcessStartInfo(path,c.Args){Verb="runas",UseShellExecute=true,WorkingDirectory=folder})){
    p.WaitForExit();return p.ExitCode;
   }
  }
 }
 // Recheck each product immediately before setup: PadSense normally supplies HidHide.
 public static bool Ensure(Func<Component,bool> present,Func<Component,int> install,Action<string> log){
  bool restart=false;
  foreach(var c in All){
   if(present(c))continue;
   int code=install(c);
   if(code==3010||code==1641){restart=true;log(c.Name+T(" 需要重启。"," requires a restart."));if(code==1641)break;continue;}
   if(code!=0)throw new Exception(c.Name+T(" 安装器退出码 "," installer exit code ")+code);
   if(!present(c))throw new Exception(c.Name+T(" 未通过安装后检查。请重启后再试。"," failed its post-install check. Restart Windows and retry."));
  }
  return restart;
 }
 static void ScheduleResume(){
  Directory.CreateDirectory(ResumeDir);
  if((File.GetAttributes(ResumeDir)&FileAttributes.ReparsePoint)!=0)throw new IOException("Invalid resume folder");
  if(!String.Equals(Application.ExecutablePath,ResumeExe,StringComparison.OrdinalIgnoreCase)){
   if(File.Exists(ResumeExe)&&(File.GetAttributes(ResumeExe)&FileAttributes.ReparsePoint)!=0)throw new IOException("Invalid resume file");
   File.Copy(Application.ExecutablePath,ResumeExe,true);
  }
  using(var k=Registry.CurrentUser.CreateSubKey(RunOnce))k.SetValue(ResumeName,ResumeCommand);
 }
 static void ClearResume(){
  using(var k=Registry.CurrentUser.OpenSubKey(RunOnce,true))if(k!=null&&(k.GetValue(ResumeName) as string)==ResumeCommand)k.DeleteValue(ResumeName,false);
  if(!String.Equals(Application.ExecutablePath,ResumeExe,StringComparison.OrdinalIgnoreCase)&&File.Exists(ResumeExe)&&
     (File.GetAttributes(ResumeDir)&FileAttributes.ReparsePoint)==0)try{File.Delete(ResumeExe);}catch(IOException){}
 }
 static void LaunchBridge(){
  if(!Running(EdgePair.Bridge)){
   using(Process p=Process.Start(new ProcessStartInfo(EdgePair.Bridge){WorkingDirectory=Path.GetDirectoryName(EdgePair.Bridge),UseShellExecute=false})){}
  }
 }
 static void EnablePadLogin(){
  using(var k=Registry.CurrentUser.CreateSubKey(RunKey)){
   if(k.GetValue("PadSense")==null)k.SetValue("PadSense","\""+EdgePair.Bridge+"\"");
  }
 }
 static string TempDir(){
  var path=Path.Combine(Path.GetTempPath(),"EdgeXbox-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(path);return path;
 }
 static string Destination(string folder,string name){
  return name.EndsWith(".exe")||name.EndsWith(".dll")?Path.Combine(folder,"bin",name):Path.Combine(folder,name);
 }
 static void Unpack(string folder){
  Directory.CreateDirectory(Path.Combine(folder,"bin"));
  foreach(string name in Assets)
   using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
   using(var output=new FileStream(Destination(folder,name),FileMode.CreateNew,FileAccess.Write)){
    if(data==null)throw new Exception("Missing resource "+name);data.CopyTo(output);
   }
 }
 static void Cleanup(string folder){
  try{
   foreach(string name in Assets)File.Delete(Destination(folder,name));
   foreach(Component c in All)File.Delete(Path.Combine(folder,c.FileName));
   if(Directory.Exists(Path.Combine(folder,"bin")))Directory.Delete(Path.Combine(folder,"bin"),false);
   Directory.Delete(folder,false);
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static int Capture(string exe,string args,string folder,out string text){
  var si=new ProcessStartInfo(exe,args){WorkingDirectory=folder,CreateNoWindow=true,UseShellExecute=false,
     RedirectStandardError=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
  using(var p=Process.Start(si)){
   var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
   p.WaitForExit();text=(stdout.Result+"\r\n"+stderr.Result).Replace(folder,"<setup>").Trim();
   return p.ExitCode;
  }
 }
 static bool Ready(string folder){
  string unused;
  if(Capture(Path.Combine(folder,"bin","DetectEdge.exe"),"",folder,out unused)!=0)return false;
  string config;
  if(Capture(EdgePair.Hide,"--dev-list --app-list --inv-state --cloak-state",folder,out config)!=0)return false;
  string[] ids=unused.Split(new char[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
  return ids.Length==2&&config.IndexOf("--dev-hide \""+ids[0]+"\"",StringComparison.OrdinalIgnoreCase)>=0&&
    config.IndexOf("--app-reg \""+EdgePair.Bridge+"\"",StringComparison.OrdinalIgnoreCase)>=0&&
    config.Contains("--inv-off")&&config.Contains("--cloak-on");
 }
 static void Setup(string folder,string mode,Action<string> log){
  string script=Path.Combine(folder,"Setup.ps1");
  string ps=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
  string text;
  int code=Capture(ps,"-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File \""+script+"\" "+mode,folder,out text);
  if(text.Length>0)log(text);
  if(code!=0&&mode=="-PayloadTest")throw new Exception(text);
  if(code!=0)throw new Exception(T("配置未完成，请检查上面的信息。","Setup did not complete. Check the details above."));
 }
 static void Require(bool value){if(!value)throw new Exception("Self-test failed");}
 static void Tests(string folder){
  string diagnostic="";Setup(folder,"-PayloadTest",s=>diagnostic=s);if(!diagnostic.Contains("Payload OK"))throw new Exception("Embedded script test failed: "+diagnostic);
  foreach(int mask in Enumerable.Range(0,8)){
   foreach(bool bundle in new[]{true,false}){
    int have=mask;int count=0;
    bool pending=Ensure(c=>(have&(1<<Array.IndexOf(All,c)))!=0,c=>{
      int bit=1<<Array.IndexOf(All,c);Require((have&bit)==0);have|=bit;count++;
      if(bundle&&c==Pad)have|=2;return 0;
    },s=>{});
    Require(!pending&&have==7&&count==3-Enumerable.Range(0,3).Count(i=>(mask&(1<<i))!=0)-(bundle&&(mask&3)==0?1:0));
   }
  }
  Require(Ensure(c=>c!=Bus,c=>3010,s=>{}));
  bool rejected=false;
  try{Ensure(c=>false,c=>1603,s=>{});}catch(Exception){rejected=true;}Require(rejected);
  rejected=false;try{Ensure(c=>false,c=>0,s=>{});}catch(Exception){rejected=true;}Require(rejected);
  foreach(var c in All){
   rejected=false;
   try{using(var bad=new MemoryStream(new byte[]{1,2,3}))Verify(bad,c);}catch(InvalidDataException){rejected=true;}
   Require(rejected&&c.Args.ToLowerInvariant().Contains("/norestart"));
  }
  foreach(string n in new[]{"EdgeXbox.exe","EdgeReconnect.exe"}){
    string output;Require(Capture(Path.Combine(folder,"bin",n),"test",folder,out output)==0);
  }
 }
 public static void Run(string mode,bool resume,Action<string> log,Action<bool> pairing,Func<bool> cancel){
  string folder=TempDir();
  try{
   Unpack(folder);
   if(mode=="--self-test"){Tests(folder);log("PASS: 16 dependency combinations, restart, failed and incomplete installs, corrupt downloads, embedded tools.");return;}
   if(mode=="--verify-downloads"){foreach(var c in All)Download(c,folder,log);return;}
   if(mode=="--remove"){
    if(Existing)Setup(folder,"-Remove",log);
    ClearResume();
    log(T("已移除便携版。PadSense、手柄配对和驱动保留。","Portable setup removed. PadSense, pairing and drivers retained."));return;
   }
   log(Status());CheckConflicts();
   if(mode=="--check"){
    if(All.Any(c=>!Has(c)))throw new Exception(T("存在缺失组件。","Missing components."));
    log(Ready(folder)?T("手柄和桥接已就绪。","Controller and bridge ready."):T("请连接手柄并检查 PadSense 桥接。","Connect the Edge and check PadSense."));
    return;
   }
   bool installedNew=false;
   bool restart=Ensure(Has,c=>{installedNew=true;return InstallVendor(c,folder,log);},log);
   if(!restart){
    for(int i=0;i<8&&(!Active("ViGEmBus")||!Active("HidHide")||!Active("usbip2_ude"));i++)Thread.Sleep(500);
    restart=!Active("ViGEmBus")||!Active("HidHide")||!Active("usbip2_ude");
   }
   if(restart){
    if(resume&&!installedNew)throw new Exception(T("重启后驱动仍未就绪，请检查设备管理器中的驱动状态。","A driver is still inactive after restart. Check Device Manager."));
    ScheduleResume();
    log(T("请自行保存工作并重启 Windows，下次登录将继续安装。","Save your work and restart Windows. Setup resumes at next sign-in."));
    return;
   }
   ClearResume();
   if(Legacy){log(T("已保留本机专用版，未安装第二套映射。","Original local mapper retained. No duplicate installed."));return;}
   LaunchBridge();
   if(Existing){
    EnablePadLogin();
    log(T("已有 EdgeXbox，已检查依赖并保留原有设置。","EdgeXbox already installed. Dependencies checked and existing configuration preserved."));return;
   }
   log(T("正在等待一只蓝牙 DualSense Edge 和 PadSense 桥接。","Waiting for one Bluetooth DualSense Edge and its PadSense bridge."));
   for(int i=0;!Ready(folder);i++){
    if(i==3){
     log(T("请打开手柄。首次使用可点蓝牙设置完成配对。连接后自动继续。","Turn on the controller. Pair it in Bluetooth settings if needed. Setup continues when ready."));
     pairing(true);
    }
    if(cancel())throw new OperationCanceledException();
    if(i>=300)throw new Exception(T("等待超时。请确认只有一只 Edge、PadSense 已桥接且 HidHide 为正常模式，然后重试。","Timed out. Check for one Edge, active PadSense bridging and normal HidHide mode, then retry."));
    Thread.Sleep(1000);
   }
   pairing(false);
   if(cancel())throw new OperationCanceledException();
   log(T("正在配置 Xbox 映射和《剑星》自动切换…","Configuring the mapper and Stellar Blade switching…"));
   Setup(folder,"",log);
   EnablePadLogin();
   log(T("已完成。Edge Xbox 已在托盘运行，登录时自动启动。","Done. Edge Xbox is in the tray and will start at sign-in."));
  }finally{Cleanup(folder);}
 }
 [STAThread] public static int Main(string[] args){
  string mode=args.Length==0?"":args[0];
  if(mode=="--self-test"||mode=="--verify-downloads"||mode=="--check"){
   try{
    using(var stdout=new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false))){
     stdout.AutoFlush=true;
     Run(mode,false,stdout.WriteLine,v=>{},()=>false);
    }
    return 0;
   }
   catch(Exception ex){using(var err=new StreamWriter(Console.OpenStandardError(),new UTF8Encoding(false)))err.WriteLine(ex.Message);return 1;}
  }
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  bool owner;
  using(var gate=new Mutex(true,@"Local\EdgeXboxSetup-v020",out owner)){
   if(!owner)return 1;
   Application.Run(new SetupWindow(mode=="--resume"));
  }
  return 0;
 }
}
internal sealed class SetupWindow:Form {
 readonly TextBox details=new TextBox();
 readonly Button go=new Button(),remove=new Button(),bluetooth=new Button(),close=new Button();
 readonly ProgressBar busy=new ProgressBar();
 volatile bool running,waiting,cancel;
 static string T(string zh,string en){return Bootstrap.T(zh,en);}
 void AddButton(Button b,string text,int left,int width){
  b.Text=text;b.SetBounds(left,356,width,39);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=Color.FromArgb(190,200,204);Controls.Add(b);
 }
 void Log(string line){Invoke((Action)(()=>details.AppendText(line+Environment.NewLine)));}
 void StartWork(string mode,bool resume){
  if(running)return;
  if(mode=="--remove"&&MessageBox.Show(T("移除 EdgeXbox 映射与启动项？保留驱动和 PadSense。","Remove EdgeXbox and its startup entries? Drivers and PadSense will remain."),Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  running=true;cancel=false;go.Enabled=remove.Enabled=close.Enabled=false;details.Clear();busy.Style=ProgressBarStyle.Marquee;
  var worker=new Thread(()=>{
    try{
     Bootstrap.Run(mode,resume,Log,v=>Invoke((Action)(()=>{waiting=v;bluetooth.Visible=v;close.Enabled=v;close.Text=v?T("取消等待","Cancel"):T("关闭","Close");})),()=>cancel);
    }catch(OperationCanceledException){Log(T("已取消等待。已安装的依赖保留。","Waiting cancelled. Installed dependencies retained."));}
    catch(Exception ex){Log(T("未完成  ","Not completed: ")+ex.Message);}
    finally{Invoke((Action)(()=>{
     waiting=running=false;go.Enabled=close.Enabled=remove.Enabled=true;bluetooth.Visible=false;
     close.Text=T("关闭","Close");remove.Visible=Bootstrap.Existing;
     go.Text=T("重新检查","Check again");busy.Style=ProgressBarStyle.Blocks;
    }));}
  });
  worker.SetApartmentState(ApartmentState.STA);worker.IsBackground=true;worker.Start();
 }
 public SetupWindow(bool resume){
  Text="EdgeXbox  •  0.2.0";BackColor=Color.White;Font=new Font("Microsoft YaHei UI",10);
  AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(672,416);StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
  var title=new Label{Text=T("DualSense Edge  ·  一键安装","DualSense Edge  ·  One-click setup"),Font=new Font(Font.FontFamily,16,FontStyle.Bold)};
  title.SetBounds(22,16,630,39);Controls.Add(title);
  var note=new Label{Text=T("仅从官方 GitHub 下载缺少的组件。安装驱动时需要 Windows 授权，不会主动重启。","Only missing packages are fetched from GitHub. Approve driver prompts. No forced restart.")};
  note.SetBounds(24,62,624,45);Controls.Add(note);
  details.SetBounds(24,109,624,160);details.Multiline=true;details.ReadOnly=true;details.BackColor=Color.FromArgb(244,247,249);details.ScrollBars=ScrollBars.Vertical;details.BorderStyle=BorderStyle.None;Controls.Add(details);
  busy.SetBounds(24,272,624,4);Controls.Add(busy);
  var license=new LinkLabel{Text=T("继续即表示接受 PadSense CE 个人非商业使用许可（查看条款）。","By installing you accept the PadSense CE license for personal, noncommercial use. View terms.")};
  license.SetBounds(24,291,624,56);license.LinkClicked+=(s,e)=>Process.Start(new ProcessStartInfo("https://github.com/PadSense/PadSense-CE/blob/main/LICENSE.md"){UseShellExecute=true});Controls.Add(license);
  AddButton(go,T("一键安装","Install"),24,147);go.BackColor=Color.FromArgb(0,92,125);go.ForeColor=Color.White;go.Click+=(s,e)=>StartWork("",false);
  AddButton(remove,T("卸载映射","Remove"),183,124);remove.Visible=Bootstrap.Existing;remove.Click+=(s,e)=>StartWork("--remove",false);
  AddButton(bluetooth,T("蓝牙设置","Bluetooth settings"),195,212);bluetooth.Visible=false;
  bluetooth.Click+=(s,e)=>{try{Process.Start(new ProcessStartInfo("ms-settings:bluetooth"){UseShellExecute=true});}catch(Exception ex){MessageBox.Show(ex.Message);}};
  AddButton(close,T("关闭","Close"),535,113);close.Click+=(s,e)=>Close();
  FormClosing+=(s,e)=>{if(running&&e.CloseReason==CloseReason.UserClosing){if(waiting)cancel=true;e.Cancel=true;}};
  Shown+=(s,e)=>{details.Text=Bootstrap.Status();if(resume)StartWork("",true);};
 }
}
