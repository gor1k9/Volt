using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Microsoft.Win32.SafeHandles;
partial class Reader{
 [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle h,IntPtr ptr);
 static IEnumerable<string> Paths(){
  Guid g=new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");int n;
  if(CM_Get_Device_Interface_List_SizeW(out n,ref g,null,0)!=0)return new string[0];
  var buf=new char[n];
  if(CM_Get_Device_Interface_ListW(ref g,null,buf,n,0)!=0)return new string[0];
  return new string(buf).ToUpperInvariant().Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries);
 }
 static string Group(string path){
  var parts=path.Split('#');if(parts.Length<3)return "";
  int node;if(CM_Locate_DevNodeW(out node,"HID\\"+parts[1]+"\\"+parts[2],0)!=0)return "";
  return BitConverter.ToString(Prop(node,"8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c",2));
 }
 static byte[] Packet(FileStream fs,int len){
  var b=new byte[len];var task=fs.ReadAsync(b,0,len);
  if(!task.Wait(350)){CancelIoEx(fs.SafeFileHandle,IntPtr.Zero);return null;}
  if(task.Result<3)return null;
  Array.Resize(ref b,task.Result);return b;
 }
 static int Sony(string path,bool ps5,bool bt,out bool charge){
  charge=false;
  using(var h=CreateFile(path,0x80000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){
   IntPtr p;if(h.IsInvalid||!HidD_GetPreparsedData(h,out p))return -1;
   var c=new ushort[64];try{HidP_GetCaps(p,c);}finally{HidD_FreePreparsedData(p);}
   if(c[1]!=1||c[0]!=5||c[2]<30)return -1;
   using(var fs=new FileStream(h,FileAccess.Read,c[2],true)){
    for(int i=0;i<24;i++){
     var b=Packet(fs,c[2]);if(b==null)return -1;
     int pos=ps5?(bt?54:53):(bt?32:30);
#if TEST
     Console.WriteLine("report {0:X2} size {1} status {2:X2}",b[0],b.Length,b.Length>pos?b[pos]:0);
#endif
     if(bt&&b[0]==1){
      if(i==0){var cal=new byte[c[4]];if(cal.Length<41)return -1;cal[0]=5;HidD_GetFeature(h,cal,cal.Length);}
      continue;
     }
     if(b.Length<=pos||b[0]!=(bt?(ps5?49:17):1))return -1;
     int state=b[pos]>>4,level=b[pos]&15;
     if(ps5){
      if(state==2)return 100;
      if(state>1||level>10)return -1;
      charge=state==1;
     }else{
      if(level>11)return -1;
      charge=(b[pos]&16)!=0&&level<11;
     }
     return Math.Min(100,level*10+5);
    }
   }
  }return -1;
 }
 [DllImport("xinput1_4.dll")]static extern uint XInputGetBatteryInformation(uint slot,byte type,out ushort info);
 static void Xbox(List<Device> list){
  var known=list.Where(x=>x.Online&&x.Name.ToLowerInvariant().Contains("xbox")).ToList();
  for(uint slot=0;slot<4;slot++){
   ushort info;
   if(XInputGetBatteryInformation(slot,0,out info)!=0)continue;
   int type=info&255,level=info>>8;
   if((type!=2&&type!=3)||level>3)continue;
   Device d;
   if(known.Count>0){d=known[0];known.RemoveAt(0);if(d.Level>=0)continue;}
   else{d=new Device{Id="XInput"+slot,Name="Геймпад XInput "+(slot+1),Kind="pad",Online=true};list.Add(d);}
   d.Level=new[]{5,25,55,85}[level];d.Approx=true;
   d.Link="XInput  ·  "+new[]{"до 10%","10–40%","40–70%","70–100%"}[level];
  }
 }
 static void Controllers(List<Device> list,Dictionary<string,Device> groups){
  foreach(string path in Paths()){
   bool bt=path.Contains("VID&0002054C_PID&");
   if(!bt&&!path.Contains("VID_054C&PID_"))continue;
   string pid=path.Substring(path.IndexOf("PID",StringComparison.Ordinal)+4,4);
   bool ps5=pid=="0CE6"||pid=="0DF2";
   if(!ps5&&pid!="05C4"&&pid!="09CC")continue;
   try{
    string group=Group(path);Device d;
    bool known=groups.TryGetValue(group,out d);
    if(!known)d=new Device{Name=ps5?(pid=="0DF2"?"DualSense Edge":"DualSense"):"DualShock 4",Kind="pad",Id="Sony"+(group.Length>0?group:pid),Link=bt?"Bluetooth":"USB"};
    bool power;int value=Sony(path,ps5,bt,out power);
    if(value<0)continue;
    d.Approx=value<100;d.Name=ps5?(pid=="0DF2"?"DualSense Edge":"DualSense"):"DualShock 4";d.Online=true;d.Kind="pad";d.Level=value;d.Charging=power;if(d.Approx)d.Link+="  ·  "+(value-5)+"–"+(value+5)+"%";
    if(!known)list.Add(d);
   }catch(Exception e){System.Diagnostics.Debug.WriteLine(e.Message);
#if TEST
    Console.WriteLine(e.Message);
#endif
   }
  }
 }
#if TEST
 public static void Main(){foreach(var d in Scan())Console.WriteLine(d);}
#endif
}

