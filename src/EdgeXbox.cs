using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

internal static class EdgeXbox {
 static readonly string Bridge=EdgePair.Bridge;
 static readonly string Hide=EdgePair.Hide;
 static string Physical {get{return EdgePair.Physical;}}
 static string Virtual {get{return EdgePair.Virtual;}}
 static readonly string Dir=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string LogFile=Path.Combine(Dir,"EdgeXbox.log");
 static readonly string SourceLog=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"padsense\padsense.log");

 [StructLayout(LayoutKind.Sequential)]
 struct SEARCH {public int size,auth,remembered,unknown,connected,inquiry;public byte wait; public IntPtr radio;}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct DEV {public int size;public long addr;public uint type;public int connected,remembered,auth;public long d0,d1,d2,d3;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=248)]public string name;}
 [DllImport("bthprops.cpl",SetLastError=true)]static extern IntPtr BluetoothFindFirstDevice(ref SEARCH s,ref DEV d);
 [DllImport("bthprops.cpl")]static extern bool BluetoothFindNextDevice(IntPtr h,ref DEV d);
 [DllImport("bthprops.cpl")]static extern bool BluetoothFindDeviceClose(IntPtr h);

 [DllImport("hid.dll")]static extern void HidD_GetHidGuid(out Guid g);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Get_Device_Interface_List_SizeW(out uint size,ref Guid g,string id,uint flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Get_Device_Interface_ListW(ref Guid g,string id,[Out]char[] a,uint size,uint flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string path,uint mode,int share,IntPtr sec,int open,int flags,IntPtr tmpl);
 [DllImport("hid.dll",SetLastError=true)]static extern bool HidD_GetFeature(SafeFileHandle h,[In,Out] byte[] buf,int len);

 static void Log(string s){
  try {
   if(File.Exists(LogFile)&&new FileInfo(LogFile).Length>196608)File.WriteAllText(LogFile,"");
   File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+"  "+s+Environment.NewLine);
  }catch(IOException){}
 }
 static bool Connected(){
  var s=new SEARCH{size=Marshal.SizeOf(typeof(SEARCH)),connected=1};
  var d=new DEV{size=Marshal.SizeOf(typeof(DEV))};
  var h=BluetoothFindFirstDevice(ref s,ref d);
  if(h==IntPtr.Zero)return false;
  int found=0;
  try{do{if(d.connected!=0&&d.name!=null&&d.name.StartsWith("DualSense Edge",StringComparison.OrdinalIgnoreCase))found++;}while(BluetoothFindNextDevice(h,ref d));}
  finally{BluetoothFindDeviceClose(h);}
  return found==1;
 }
 static int BridgePID(){
  int id=0;
  foreach(Process p in Process.GetProcessesByName("padsense"))using(p){
   if(p.SessionId==Session&&String.Equals(p.MainModule.FileName,Bridge,StringComparison.OrdinalIgnoreCase)){
    if(id!=0)return 0;id=p.Id;
   }
  }
  return id;
 }
 static int Session=Process.GetCurrentProcess().SessionId;
 static string Device(string key){
  Guid g;HidD_GetHidGuid(out g);uint size;
  if(CM_Get_Device_Interface_List_SizeW(out size,ref g,null,0)!=0)return null;
  var data=new char[size];
  if(CM_Get_Device_Interface_ListW(ref g,null,data,size,0)!=0)return null;
  foreach(string p in new string(data).Split('\0'))
   if(p.StartsWith(@"\\?\"+key.Replace('\\','#')+"#",StringComparison.OrdinalIgnoreCase))return p;
  return null;
 }

 static readonly string Flag=Path.Combine(Dir,"edge-hidden");
 static readonly string Manual=Path.Combine(Dir,"sony-mode");
 static volatile bool exiting=false;
 static volatile string status="正在检测手柄";
 static volatile int motor;

 static readonly Stopwatch clock=Stopwatch.StartNew();
 static string Cli(string arg){
   var psi=new ProcessStartInfo(Hide,arg){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=Path.GetDirectoryName(Hide)};
   using(var p=Process.Start(psi)){
    if(!p.WaitForExit(4000)||p.ExitCode!=0)throw new IOException("HidHide: "+arg.Split(' ')[0]);
    return p.StandardOutput.ReadToEnd();
   }
 }
 static bool Hidden(){return Cli("--dev-list").IndexOf("\""+Virtual+"\"",StringComparison.OrdinalIgnoreCase)>=0;}
 static void Claim(){
   if(Hidden()&&!File.Exists(Flag))throw new IOException("Sony interface already hidden by another program");
   File.WriteAllText(Flag,"EdgeXbox");
   Cli("--dev-hide \""+Virtual+"\"");
   if(!Hidden())throw new IOException("HidHide could not confirm device");
 }
 static void Release(){
   for(int i=0;File.Exists(Flag)&&i<3;i++){
     try{
       Cli("--dev-unhide \""+Virtual+"\"");
       if(!Hidden()){File.Delete(Flag);Log("Sony visible");return;}
     }catch(Exception ex){Log("Unhide: "+ex.Message);}
     Thread.Sleep(120);
   }
 }
 static bool SB(){
   if((int)(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\Apps\3489700","Running",0)??0)==1)return true;
   foreach(string n in new[]{"SB","SB-Win64-Shipping","StellarBladeDemo-Win64-Shipping"}){
    foreach(Process p in Process.GetProcessesByName(n))using(p){
      try{if(p.SessionId==Session && (n!="SB" || p.MainModule.FileName.IndexOf(@"\StellarBlade\",StringComparison.OrdinalIgnoreCase)>=0))return true;}catch{}
    }
   }
   return false;
 }
 static int currentMode=0;
 static bool Native(){return Volatile.Read(ref currentMode)==1||SB();}
 static ushort Buttons(byte f,byte s,byte ext){
    int r=0;
    switch(f&15){
      case 0:r=1;break;case 1:r=9;break;case 2:r=8;break;case 3:r=10;break;
      case 4:r=2;break;case 5:r=6;break;case 6:r=4;break;case 7:r=5;break;
    }
    if((f&16)!=0)r|=0x4000;
    if((f&32)!=0)r|=0x1000;
    if((f&64)!=0)r|=0x2000;
    if((f&128)!=0)r|=0x8000;
    r|=(s&3)<<8;
    if((s&16)!=0)r|=32;
    if((s&32)!=0)r|=16;
    r|=s&192;
    if((ext&1)!=0)r|=0x400;
    if((ext&2)!=0)r|=32;
    return (ushort)r;
 }
 static short Axis(int b){
    return b<=126?(short)((b-127)*32768/127):b>=129?(short)((b-128)*32767/127):(short)0;
 }
 static int sent=0;
 static void Rumble(FileStream io,int value){
    byte[] report=new byte[64];report[0]=2;report[1]=3;
    report[3]=(byte)(value&255);report[4]=(byte)((value>>8)&255);
    using(var cancel=new CancellationTokenSource(120)){
       io.WriteAsync(report,0,report.Length,cancel.Token).GetAwaiter().GetResult();
       io.Flush();sent=value;
    }
 }
 static bool barError;
 static bool Bar(){
   try{return Windows.Gaming.UI.GameBar.IsInputRedirected;}
   catch(Exception ex){if(!barError)Log("Game Bar status unavailable: "+ex.Message);barError=true;return false;}
 }
 static ushort Navigation(bool redirected,byte face,byte extra,byte ext){
    return redirected?(ushort)(Buttons(face,extra,ext)&0xF73F):(ushort)0;
 }
 // Read Bluetooth input without sending any output to the physical device.
 // PadSense remains the sole owner of the wireless feedback channel.
 static FileStream BluetoothInput(){
   string path=Device(Physical);if(path==null)return null;
   var f=CreateFileW(path,0x80000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
   if(f.IsInvalid){Log("Bluetooth read unavailable "+Marshal.GetLastWin32Error());f.Dispose();return null;}
   return new FileStream(f,FileAccess.Read,78,true);
 }
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool DeviceIoControl(SafeFileHandle file,uint code,IntPtr input,int inputLength,IntPtr output,int outputLength,out uint count,IntPtr ov);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetOverlappedResult(SafeFileHandle file,IntPtr ov,out uint count,bool wait);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool CancelIoEx(SafeFileHandle file,IntPtr ov);
 static bool ValidBluetooth(byte[] raw){
   if(raw.Length!=78||raw[0]!=0x31)return false;
   uint crc=0xffffffff;
   for(int i=-1;i<74;i++){
     crc^=i<0?0xa1u:(uint)raw[i];
     for(int bit=0;bit<8;bit++)crc=(crc>>1)^((crc&1)!=0?0xedb88320u:0);
   }
   return ~crc==BitConverter.ToUInt32(raw,74);
 }
 sealed class InputReader:IDisposable{
    readonly CancellationTokenSource cancel=new CancellationTokenSource();
    readonly byte[] raw=new byte[78];
    readonly ManualResetEvent done=new ManualResetEvent(false);
    readonly IntPtr memory=Marshal.AllocHGlobal(112);
    SafeFileHandle device;
    System.Threading.Tasks.Task<int> pending;
    long lastStream=clock.ElapsedMilliseconds,nextQuery,lastGood,failUntil;
    uint stamp;bool sampleMode;int samples;
    public bool Snapshot(){
      if(device==null){
        string path=Device(Physical);if(path==null)return false;
        device=CreateFileW(path,0x80000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
      }
      if(device.IsInvalid)return false;
      IntPtr output=IntPtr.Add(memory,32);
      done.Reset();
      for(int i=0;i<32;i+=8)Marshal.WriteInt64(memory,i,0);
      Marshal.WriteIntPtr(memory,24,done.SafeWaitHandle.DangerousGetHandle());
      Marshal.WriteByte(output,0,0x31);
      uint count;
      if(!DeviceIoControl(device,0xb01a2,IntPtr.Zero,0,output,78,out count,memory)){
         int error=Marshal.GetLastWin32Error();
         if(error!=997){Log("Snapshot error "+error);return false;}
         if(!done.WaitOne(95)){
            CancelIoEx(device,memory);GetOverlappedResult(device,memory,out count,true);
            Log("Snapshot timed out");return false;
         }
         if(!GetOverlappedResult(device,memory,out count,true)){Log("Snapshot failure "+Marshal.GetLastWin32Error());return false;}
      }
      Marshal.Copy(output,raw,0,78);
      if(!ValidBluetooth(raw)){Log("Invalid snapshot size="+count+" report="+raw[0]);return false;}
      return true;
    }
    public uint SnapshotTime(){return BitConverter.ToUInt32(raw,29);}
    public bool Next(FileStream source,byte[] packet,byte[] b){
      long start=clock.ElapsedMilliseconds;
      do{
        if(pending==null)pending=source.ReadAsync(packet,0,packet.Length,cancel.Token);
        if(!pending.IsCompleted)pending.Wait(sampleMode?6:60);
        long now=clock.ElapsedMilliseconds;
        if(pending.IsCompleted){
          int n=pending.GetAwaiter().GetResult();pending=null;
          if(n==64&&packet.Length==64&&packet[0]==1){Buffer.BlockCopy(packet,0,b,0,64);return true;}
          if(n!=78||packet[0]!=0x31)return false;
          uint ts=BitConverter.ToUInt32(packet,29);
          if(lastGood!=0&&now-lastGood<2000&&unchecked((int)(ts-stamp))<=0)continue;
          if(sampleMode){Log("Streaming resumed after "+samples+" snapshots");sampleMode=false;samples=0;}
          lastStream=lastGood=now;stamp=ts;
          Buffer.BlockCopy(packet,1,b,0,64);b[0]=1;return true;
        }
        if(packet.Length==78&&now-lastStream>=50&&now>=nextQuery&&now>=failUntil&&Bar()){
          if(!sampleMode){sampleMode=true;Log("Game Bar: reading current Bluetooth state");}
          nextQuery=now+12;
          if(!Snapshot()){failUntil=now+1200;sampleMode=false;continue;}
          uint ts=SnapshotTime();
          if(lastGood!=0&&now-lastGood<2000&&unchecked((int)(ts-stamp))<=0)continue;
          stamp=ts;lastGood=now;samples++;
          if(samples==1||samples==50)Log("Fresh snapshots "+samples);
          Buffer.BlockCopy(raw,1,b,0,64);b[0]=1;return true;
        }
      }while(clock.ElapsedMilliseconds-start<250&&!exiting);
      throw new OperationCanceledException();
    }
    public void Dispose(){
      cancel.Cancel();if(pending!=null)try{pending.Wait(300);}catch{}
      cancel.Dispose();if(device!=null)device.Dispose();done.Dispose();Marshal.FreeHGlobal(memory);
    }
 }
 static void SonyGuide(FileStream input,ViGEmClient client){
   var packet=new byte[78];var b=new byte[64];
   IXbox360Controller pad=null;
   long check=0,opened=0,lastBar=0,guideAt=0,down=0;
   bool previous=true,seen=false,pressed=false;
   Log("Sony native; listening for PS only");
   var read=new InputReader();
   {
    try{
     while(!exiting&&currentMode==0){
       long now=clock.ElapsedMilliseconds;
       if(now>=check){if(!SB()||!Connected())break;check=now+850;}
       try{if(!read.Next(input,packet,b))break;}
       catch(OperationCanceledException){
         previous=true;down=0;
         if(pad!=null){
           pad.ResetReport();pad.SubmitReport();
           if(clock.ElapsedMilliseconds-opened>3500&&!Bar()){DropGuide(pad);pad=null;}
         }
         continue;
       }
       now=clock.ElapsedMilliseconds;
       bool ps=(b[10]&1)!=0;
       if(ps&&!previous)down=now;
       if(pad==null&&!ps&&previous&&down!=0&&now-down<600){
          pad=client.CreateXbox360Controller();pad.AutoSubmitReport=false;
          pad.Connect();pad.ResetReport();pad.SubmitReport();
          opened=clock.ElapsedMilliseconds;lastBar=0;seen=pressed=false;
          Log("Sony PS; temporary Guide attached");
       }
       previous=ps;
       if(pad==null)continue;
       if(!pressed&&now-opened>=480){
          pad.SetButtonsFull(1024);pad.SubmitReport();pressed=true;guideAt=now;continue;
       }
       if(!pressed||now-guideAt<140)continue;
       bool visible=Bar();
       if(visible){
          if(!seen){seen=true;Log("Sony Game Bar active");}
          lastBar=now;
       }
       // No gameplay buttons are ever sent unless Windows reports the overlay.
       ushort nav=Navigation(visible,b[8],b[9],b[10]);
       pad.SetButtonsFull(nav);pad.SubmitReport();
       if((seen&&now-lastBar>180)||(!seen&&now-guideAt>3300)||now-opened>180000){
          Log("Guide released; overlay detected="+seen);
          DropGuide(pad);pad=null;
       }
     }
    }finally{read.Dispose();if(pad!=null)DropGuide(pad);}
   }
 }
 static void DropGuide(IXbox360Controller pad){
   try{pad.ResetReport();pad.SubmitReport();pad.Disconnect();}catch{}
   var d=pad as IDisposable;if(d!=null)d.Dispose();
 }
 static void Play(FileStream io,ViGEmClient client,FileStream input){
   var pad=client.CreateXbox360Controller();
   pad.AutoSubmitReport=false;
   motor=0;sent=0;int mine=Interlocked.Increment(ref generation);
   bool connected=false,feedback=false,outputAvailable=true;
   Xbox360FeedbackReceivedEventHandler handler=delegate(object sender,Xbox360FeedbackReceivedEventArgs e){
     if(mine!=generation)return;
     motor=((int)e.LargeMotor<<8)|e.SmallMotor;
   };
   try{
    Claim();
    if(exiting||Native())return;
    pad.Connect();connected=true;pad.FeedbackReceived+=handler;pad.ResetReport();pad.SubmitReport();
    status="Xbox 兼容模式 · PS 键打开游戏栏";
    Log("Xbox attached; Sony input hidden; feedback enabled; input="+(io==input?"USB":"Bluetooth"));
    long nextCheck=0,nextBt=0,lastMove=clock.ElapsedMilliseconds,lastOutput=0,lastDiag=0;
    uint stamp=0;byte[] b=new byte[64];int count=0;bool guide=false;bool muted=false;
    var read=new InputReader();
    byte[] packet=new byte[input==io?64:78];long diagUntil=0,barNext=0;bool wasBar=false;int lastDpad=8;
    long paused=0;
    try{
      while(!exiting){
       long now=clock.ElapsedMilliseconds;
       if(now>=nextCheck){
         nextCheck=now+450;if(Native())break;
       }
       if(now>=nextBt){
         nextBt=now+1400;if(!Connected())break;
       }
       try{if(!read.Next(input,packet,b))break;}
       catch(OperationCanceledException){
         if(paused==0){
           paused=clock.ElapsedMilliseconds;pad.ResetReport();pad.SubmitReport();
           Log("No reports; held buttons cleared; Game Bar="+Bar());
         }
         if(clock.ElapsedMilliseconds-paused>15000&&!Bar())break;
         continue;
       }
       now=clock.ElapsedMilliseconds;
       if(paused!=0){Log("Reports resumed after "+(now-paused)+" ms");paused=0;}
       uint ts=BitConverter.ToUInt32(b,28);
       if(stamp!=ts){lastMove=now;stamp=ts;}
       if(now-lastMove>250){
         if(!muted){pad.ResetReport();pad.SubmitReport();muted=true;Log("Held reports cleared");}
         if(now-lastMove>2800)break;
         continue;
       }
       muted=false;
       ushort buttons=Buttons(b[8],b[9],b[10]);
       bool ps=(buttons&0x400)!=0;
       if(ps!=guide){guide=ps;diagUntil=now+18000;Log(ps?"Guide down":"Guide up");}
       if(now<diagUntil){
          if(now>=barNext){barNext=now+100;bool bar=Bar();if(bar!=wasBar){Log("Game Bar="+bar);wasBar=bar;}}
          int dpad=buttons&15;if(dpad!=lastDpad){Log("Navigation "+dpad);lastDpad=dpad;}
       }
       pad.SetButtonsFull(buttons);
       pad.SetAxisValue(Xbox360Axis.LeftThumbX,Axis(b[1]));
       pad.SetAxisValue(Xbox360Axis.LeftThumbY,Axis(255-b[2]));
       pad.SetAxisValue(Xbox360Axis.RightThumbX,Axis(b[3]));
       pad.SetAxisValue(Xbox360Axis.RightThumbY,Axis(255-b[4]));
       pad.SetSliderValue(Xbox360Slider.LeftTrigger,b[5]);
       pad.SetSliderValue(Xbox360Slider.RightTrigger,b[6]);
       pad.SubmitReport();count++;
       int desire=motor;
       if(outputAvailable&&desire!=sent&&(desire==0||now-lastOutput>=12)){
          lastOutput=now;
          try{Rumble(io,desire);}catch(Exception ex){Log("Feedback unavailable: "+ex.Message);outputAvailable=false;continue;}
          if(!feedback&&desire!=0){feedback=true;Log("Xbox feedback forwarded to Edge");}
       }
       if((count==150)||(now-lastDiag>180000)){lastDiag=now;Log("Live reports "+count);}
      }
    }finally{read.Dispose();}
   }finally{
     Interlocked.Increment(ref generation);
     try{if(sent!=0)Rumble(io,0);}catch{}
     try{if(connected){pad.FeedbackReceived-=handler;pad.ResetReport();pad.SubmitReport();pad.Disconnect();}}catch(Exception ex){Log(ex.Message);}
     var disposable=pad as IDisposable;if(disposable!=null)disposable.Dispose();
     Release();
   }
 }
 static int generation;

 static void Worker(){
   Release();
   while(!exiting){
     try{
       if(currentMode==1){status="索尼原生模式";Thread.Sleep(800);continue;}
       if(!Connected()||BridgePID()==0){status="等待 DualSense Edge 和 PadSense";Thread.Sleep(1200);continue;}
       if(SB()){
         status="《剑星》· 索尼原生 · PS 游戏栏";
         using(var input=BluetoothInput()){
           if(input!=null)using(var client=new ViGEmClient())SonyGuide(input,client);
         }
         Thread.Sleep(400);continue;
       }
       string path=Device(Virtual);
       if(path==null){status="等待 PadSense 虚拟手柄";Thread.Sleep(1400);continue;}
       using(var f=CreateFileW(path,0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){
          if(f.IsInvalid)throw new IOException("HID access "+Marshal.GetLastWin32Error());
          using(var io=new FileStream(f,FileAccess.ReadWrite,64,true))
          using(var input=BluetoothInput())
          using(var client=new ViGEmClient())Play(io,client,input??io);
       }
       if(!exiting)Thread.Sleep(300);
     }catch(Exception ex){
       Release();status="等待重新连接";Log(ex.GetType().Name+" "+ex.Message);Thread.Sleep(2300);
     }
   }
   Release();
 }
 static readonly string ModeFile=Path.Combine(Dir,"request.txt");
 static void Mode(int mode){
   if(mode==1)File.WriteAllText(Manual,"manual");
   else if(File.Exists(Manual))File.Delete(Manual);
   Interlocked.Exchange(ref currentMode,mode);
 }
 static void Check(bool v){if(!v)throw new Exception("Incorrect mapping");}
 static void Test(){
    Check(Navigation(false,0xff,0xff,0xff)==0);
    Check(Navigation(true,6,0,0)==4&&Navigation(true,2,0,0)==8);
    Check(Navigation(true,8,0,1)==1024&&Navigation(true,0x28,0,0)==4096);
    Check(Buttons(8,0,0)==0);
    Check(Buttons(8,0,1)==Xbox360Button.Guide.Value);
    Check(Buttons(8,0,2)==32);
    Check(Buttons(8,0xf3,0)==0x3f0);
    int[] masks={1,9,8,10,2,6,4,5,0};
    for(int i=0;i<9;i++)Check(Buttons((byte)i,0,0)==masks[i]);
    Check(Buttons(0x18,0,0)==0x4000&&Buttons(0x28,0,0)==0x1000&&Buttons(0x48,0,0)==0x2000&&Buttons(0x88,0,0)==0x8000);
    Check(Axis(0)==-32768&&Axis(255)==32767&&Axis(127)==0&&Axis(128)==0);
 }
 [STAThread]static int Main(string[] args){
  if(args.Length==1&&args[0]=="test"){Test();return 0;}
  if(!EdgePair.Load())return 2;
  if(args.Length==1&&args[0]=="sample"){
    using(var reader=new InputReader()){
       int fresh=0;uint stamp=0;
       for(int i=0;i<8;i++){if(reader.Snapshot()&&reader.SnapshotTime()!=stamp){fresh++;stamp=reader.SnapshotTime();}Thread.Sleep(18);}
       Log("Bluetooth sample test "+fresh+"/8");return fresh>=6?0:1;
    }
  }

  if(args.Length==2&&args[0]=="watch"){
     int id;if(!int.TryParse(args[1],out id))return 1;
     try{using(Process proc=Process.GetProcessById(id)){if(proc.ProcessName=="EdgeXbox")proc.WaitForExit();}}catch{}
     Release();return 0;
  }
  if(args.Length==1&&Array.IndexOf(new[]{"sony","auto","quit"},args[0])>=0){
    File.WriteAllText(ModeFile,args[0]);return 0;
  }
  bool owner;
  using(Mutex singleton=new Mutex(true,@"Local\EdgeXbox_Portable_v1",out owner)){
   if(!owner)return 0;
   Log("Start");Test();
   if(File.Exists(ModeFile))File.Delete(ModeFile);
   currentMode=File.Exists(Manual)?1:0;
   Process.Start(new ProcessStartInfo(Application.ExecutablePath,"watch "+Process.GetCurrentProcess().Id){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Dir});
   var worker=new Thread(Worker){IsBackground=true,Name="Edge Xbox mode"};worker.Start();
   using(var tray=new NotifyIcon())
   using(var menu=new ContextMenuStrip())
   using(var timer=new System.Windows.Forms.Timer()){
     tray.Icon=SystemIcons.Application;tray.Text="Edge Xbox";tray.ContextMenuStrip=menu;
     var smart=menu.Items.Add("自动｜Xbox，剑星用索尼",null,(s,e)=>Mode(0)) as ToolStripMenuItem;
     var native=menu.Items.Add("保持索尼原生模式",null,(s,e)=>Mode(1)) as ToolStripMenuItem;
     menu.Items.Add(new ToolStripSeparator());menu.Items.Add("退出并恢复索尼手柄",null,(s,e)=>Application.Exit());
     timer.Interval=400;
     timer.Tick+=delegate{
       try{
        if(File.Exists(ModeFile)){
         string cmd=File.ReadAllText(ModeFile).Trim();
         if(cmd.Length>0){File.Delete(ModeFile);
          if(cmd=="quit"){Application.Exit();return;}
          if(cmd=="sony"||cmd=="auto")Mode(cmd=="sony"?1:0);
         }
        }
        smart.Checked=currentMode==0;native.Checked=!smart.Checked;
        tray.Text="Edge Xbox · "+status;
       }catch(IOException){}
     };
     timer.Start();tray.Visible=true;
     try{Application.Run();}finally{exiting=true;worker.Join(4500);tray.Visible=false;}
   }
  }
  return 0;
 }
}
