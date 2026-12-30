using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

internal static class EdgeReconnect {
 static readonly string Bridge=EdgePair.Bridge;
 static readonly string Hide=EdgePair.Hide;
 static string Physical {get{return EdgePair.Physical;}}
 static string Virtual {get{return EdgePair.Virtual;}}
 static readonly string Dir=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string LogFile=Path.Combine(Dir,"EdgeReconnect.log");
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
 // A live virtual device may repeat the last 64-byte report. Check the sensor clock.
 static int Sample(){
  string path=Device(Virtual); if(path==null)return -1;
  using(var f=CreateFileW(path,0x80000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){
   if(f.IsInvalid)return -2;
   using(var io=new FileStream(f,FileAccess.Read,64,true))
   using(var cts=new CancellationTokenSource(520)){
    byte[] b=new byte[64];int n=0,changes=0;uint prev=0;
    try{while(!cts.IsCancellationRequested){
     int len=io.ReadAsync(b,0,64,cts.Token).GetAwaiter().GetResult();
     if(len!=64||b[0]!=1)break;
     uint stamp=BitConverter.ToUInt32(b,28);
     if(n++>0&&stamp!=prev)changes++;
     prev=stamp;
    }}catch(OperationCanceledException){}
    Log("USB packets="+n+" updated="+changes);
    if(changes>=3)return 1;
    return n>=12&&changes==0?0:-3;
   }
  }
 }
 static string Cli(string args){
  var info=new ProcessStartInfo(Hide,args){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,WorkingDirectory=Path.GetDirectoryName(Hide)};
  using(var p=Process.Start(info)){
   if(!p.WaitForExit(4000))throw new IOException("HidHide timeout");
   if(p.ExitCode!=0)throw new IOException("HidHide exit "+p.ExitCode);
   return p.StandardOutput.ReadToEnd();
  }
 }
 static bool Hidden(){return Cli("--dev-list").IndexOf("--dev-hide \""+Physical+"\"",StringComparison.OrdinalIgnoreCase)>=0;}
 static bool Resume(int pid){
  string path=Device(Physical);
  if(path==null||!Hidden()||!Connected()||BridgePID()!=pid)return false;
  // The installer grants this program access. Never unhide the physical device.
  using(var f=CreateFileW(path,0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){
    if(f.IsInvalid)return false;
    byte[] cal=new byte[41];cal[0]=5;
    bool ok=HidD_GetFeature(f,cal,cal.Length);
    Log("BT calibration="+ok);return ok;
  }
 }
 static bool Check(int pid,bool readOnly){
  int state=Sample();
  if(state==1){Log("Live");return true;}
  if(state!=0||readOnly){Log("No action, sample="+state);return false;}
  if(!Connected()||BridgePID()!=pid||Sample()!=0)return false;
  if(!Resume(pid)){Log("Calibration unavailable");return false;}
  Thread.Sleep(250);
  bool ok=Sample()==1;
  Log(ok?"Recovered":"Still stale");return ok;
 }
 static int Main(string[] args){
  if(args.Length==1&&args[0]=="test")return 0;
  if(!EdgePair.Load())return 2;
  if(args.Length!=0)return Connected()&&BridgePID()!=0&&Check(BridgePID(),true)?0:1;
  bool owner;
  using(var gate=new Mutex(true,@"Local\PadSenseEdgeReconnect_v1",out owner)){
   if(!owner)return 0;
   Log("Started");
   int last=0,attempts=0; long signal=0;
   DateTime due=DateTime.MaxValue;
   while(!File.Exists(Path.Combine(Dir,"stop-reconnect"))){
    try{
     int pid=Connected()?BridgePID():0;
     long stamp=pid!=0&&File.Exists(SourceLog)?File.GetLastWriteTimeUtc(SourceLog).Ticks:0;
     if(pid!=last||(pid!=0&&signal!=stamp&&due==DateTime.MaxValue)){
      if(pid!=last)Log(pid==0?"Link away":"Link up pid="+pid);
      due=pid==0?DateTime.MaxValue:DateTime.UtcNow.AddMilliseconds(450);
      attempts=0;
     }
     last=pid;signal=stamp;
     if(pid!=0&&DateTime.UtcNow>=due){
      due=DateTime.MaxValue;
      if(!Check(pid,false)&&++attempts<3)due=DateTime.UtcNow.AddSeconds(3);
     }
    }catch(Exception ex){Log(ex.GetType().Name+" "+ex.Message);due=DateTime.MaxValue;Thread.Sleep(3000);}
    Thread.Sleep(due==DateTime.MaxValue?1200:500);
   }
  return 0;
  }
 }
}
