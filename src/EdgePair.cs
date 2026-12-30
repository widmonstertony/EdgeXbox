using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;

internal static class EdgePair {
 static readonly string Programs=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
 public static readonly string Bridge=Path.Combine(Programs,@"PadSense\padsense.exe");
 public static readonly string Hide=Path.Combine(Programs,@"Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe");
 public static string Physical,Virtual;
 const string Bluetooth=@"HID\{00001124-0000-1000-8000-00805F9B34FB}_VID&0002054C_PID&0DF2\";
 const string Usb=@"HID\VID_054C&PID_0DF2&MI_03\";
 static bool Match(string id,string prefix){
    return id.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)&&Regex.IsMatch(id.Substring(prefix.Length),@"\A[A-Za-z0-9_&.-]{1,128}\z");
 }
 public static bool Load(){
   try{
     string[] lines=File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"devices.txt"));
     if(lines.Length!=2||!Match(lines[0],Bluetooth)||!Match(lines[1],Usb))return false;
     Physical=lines[0];Virtual=lines[1];return true;
   }catch(IOException){return false;}
 }
#if DISCOVERY
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_ID_List_SizeW(out int size,string filter,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_ID_ListW(string filter,[Out]char[] list,int length,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint node,string id,int flags);
 [DllImport("cfgmgr32.dll")]static extern int CM_Get_Parent(out uint parent,uint node,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_DevNode_Registry_PropertyW(uint node,uint property,out uint type,byte[] data,ref int size,int flags);
 static bool IsUsbIp(string id){
    uint node;
    if(CM_Locate_DevNodeW(out node,id,0)!=0)return false;
    for(int hops=0;hops<10;hops++){
      uint parent,type;
      if(CM_Get_Parent(out parent,node,0)!=0)break;
      node=parent;byte[] data=new byte[512];int length=data.Length;
      if(CM_Get_DevNode_Registry_PropertyW(node,5,out type,data,ref length,0)==0&&type==1&&
         Encoding.Unicode.GetString(data,0,length).TrimEnd('\0').Equals("usbip2_ude",StringComparison.OrdinalIgnoreCase))return true;
    }
    return false;
 }
 static int Main(){
   const int presentHid=0x101;
   int length;
   if(CM_Get_Device_ID_List_SizeW(out length,"HID",presentHid)!=0||length<1||length>1048576)return 2;
   char[] buffer=new char[length];
   if(CM_Get_Device_ID_ListW("HID",buffer,length,presentHid)!=0)return 2;
   var bt=new List<string>();var usb=new List<string>();
   foreach(string name in new string(buffer).Split('\0')){
      if(Match(name,Bluetooth))bt.Add(name);
      if(Match(name,Usb)&&IsUsbIp(name))usb.Add(name);
   }
   if(bt.Count!=1||usb.Count!=1){
     Console.Error.WriteLine("Expected 1 Bluetooth Edge and 1 PadSense Edge. Found {0} and {1}. Check PadSense and disconnect other Edge controllers.",bt.Count,usb.Count);
     return 3;
   }
   Console.WriteLine(bt[0]);Console.WriteLine(usb[0]);return 0;
 }
#endif
}
