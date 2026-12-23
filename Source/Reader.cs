using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
class Device {
 public Reader.Row Source;
 public string Name,Kind,Link,Id,Detail;
 public int Level=-1,Rssi;
 public string SignalText{get{return Rssi<0?"  ·  "+Rssi+" дБм":"";}}
 public bool Charging,Online,Approx; public string Percent {get{return Level<0?"—":(Approx?"≈":"")+Level+"%";}}
 public override string ToString(){return Name+" "+Kind+" "+Link+" "+Online+" "+Level+" "+Charging;}
}
partial class Reader {
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out int n,ref Guid g,string id,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid g,string id,[Out] char[] buf,int n,int flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern SafeFileHandle CreateFile(string path,uint access,int share,IntPtr security,int mode,int flags,IntPtr template);
 [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr p);
 [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
 [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p,[Out] ushort[] caps);
 [DllImport("hid.dll")] static extern bool HidD_SetFeature(SafeFileHandle h,byte[] buf,int n);
 [DllImport("hid.dll")] static extern bool HidD_GetFeature(SafeFileHandle h,[In,Out] byte[] buf,int n);
 static readonly Dictionary<string,string> models=new Dictionary<string,string>{
  {"36A7&A880","WLmouse Beast MAX"},{"36A7&A881","WLmouse Beast MAX"},
  {"36A7&A887","WLmouse Beast X"},{"36A7&A868","WLmouse Beast X Mini Pro"},
  {"36A7&A856","WLmouse Beast X V2"},{"36A7&A878","WLmouse Sword X"},
  {"36A7&A860","WLmouse Beast G"},{"36A7&A861","WLmouse Beast G"},
  {"373E&001E","LAMZU Maya X"},{"373E&001C","LAMZU Maya X"}
 };
 static void Mice(List<Device> list){
  foreach(string path in Paths().OrderByDescending(x=>x.Contains("PID_A881")||x.Contains("PID_001C")||x.Contains("PID_A861"))){
   int offset=path.IndexOf("VID_");if(offset<0||path.Length<offset+17)continue;
   string key=path.Substring(offset+4,13).Replace("&PID_","&");string name;
   if(!models.TryGetValue(key,out name)||list.Any(x=>x.Name==name))continue;
   bool cable=key=="36A7&A881"||key=="373E&001C"||key=="36A7&A861";
   var d=new Device{Name=name,Id=name=="WLmouse Beast MAX"?"beast":name,Kind="mouse",Link=cable?"USB":"2,4 ГГц"};   using(var h=CreateFile(path,0xc0000000,3,IntPtr.Zero,3,0,IntPtr.Zero)){
    IntPtr p;
    if(h.IsInvalid||!HidD_GetPreparsedData(h,out p))continue;
    var c=new ushort[64];
    try{HidP_GetCaps(p,c);}finally{HidD_FreePreparsedData(p);}
    if(c[1]!=65535||c[0]!=0||c[4]<9)continue;
    var q=new byte[c[4]];
    q[3]=q[4]=2;q[6]=0x83;
    for(int attempt=0;attempt<2&&!d.Online;attempt++){if(!HidD_SetFeature(h,q,q.Length))continue;
    for(int i=0;i<4;i++){
     Thread.Sleep(65);
     var a=new byte[q.Length];
     if(!HidD_GetFeature(h,a,a.Length))continue;
     
     if(a[1]==161&&a[6]==131&&a[8]<=100&&a[7]<=1){
      d.Online=true;d.Level=a[8];d.Charging=a[7]==1;list.Add(d);break;
     }
    }
   }
  }
  }
 }

 [StructLayout(LayoutKind.Sequential)] struct Key {
  public Guid g;public int id;
  public Key(string s,int i){g=new Guid(s);id=i;}
 }
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_ID_List_SizeW(out int n,string filter,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_ID_ListW(string filter,[Out] char[] b,int n,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out int node,string id,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_DevNode_PropertyW(int node,ref Key k,out int type,[Out] byte[] b,ref int size,int flags);
 static byte[] Prop(int node,string guid,int id){
  Key k=new Key(guid,id);int t,n=1024;byte[] b=new byte[n];
  if(CM_Get_DevNode_PropertyW(node,ref k,out t,b,ref n,0)!=0)return new byte[0];
  Array.Resize(ref b,n);return b;
 }
 static string Kind(string name){
  string s=name.ToLowerInvariant();
  if(s.Contains("watch")||s.Contains("band ")||s.Contains("часы"))return "watch";
  if(s.Contains("stylus")||s.Contains("s pen")||s.Contains("стилус"))return "pen";
  if(s.Contains("buds")||s.Contains("earphones")||s.Contains("airpods")&&!s.Contains("max"))return "buds";
  if(s.Contains("g435")||s.Contains("wh-")||s.Contains("cloud ii"))return "audio";
  if(s.Contains("mouse")||s.Contains("мыш"))return "mouse";
  if(s.Contains("keyboard")||s.Contains("клав"))return "keyboard";
  if(s.Contains("dualsense")||s.Contains("xbox")||s.Contains("dualshock")||s.Contains("controller")||s.Contains("gamepad")||s.Contains("геймпад"))return "pad";
  if(s.Contains("jbl flip")||s.Contains("speaker")||s.Contains("колон")||s.Contains("jbl charge"))return "speaker";
  if(s.Contains("head")||s.Contains("buds")||s.Contains("pods")||s.Contains("науш")||s.Contains("wh-"))return "audio";
  if(s.Contains("phone")||s.Contains("galaxy")||s.Contains("телефон"))return "phone";
  return "bt";
 }
 [DllImport("bthprops.cpl")] static extern IntPtr BluetoothFindFirstDevice(byte[] query,[In,Out] byte[] info);
 [DllImport("bthprops.cpl")] static extern bool BluetoothFindNextDevice(IntPtr h,[In,Out] byte[] info);
 [DllImport("bthprops.cpl")] static extern bool BluetoothFindDeviceClose(IntPtr h);
 static HashSet<string> Connected(){
  var set=new HashSet<string>();
  var q=new byte[IntPtr.Size==8?40:32];q[0]=(byte)q.Length;q[16]=1;
  var info=new byte[560];BitConverter.GetBytes(560).CopyTo(info,0);
  IntPtr h=BluetoothFindFirstDevice(q,info);
  if(h!=IntPtr.Zero)try{
   do{if(info[20]!=0)set.Add("DEV_"+BitConverter.ToUInt64(info,8).ToString("X12"));}while(BluetoothFindNextDevice(h,info));
  }finally{BluetoothFindDeviceClose(h);}
  return set;
 }
 public static List<Device> Scan(){return Serialized(ScanUnlocked);}
 static List<Device> ScanUnlocked(){
  var rows=ReadHub();var list=new List<Device>();if(rows==null||!rows.Any(r=>r.connected&&r.percent>=0&&r.key=="wlmouse:A880"))Mice(list);
  int n;if(CM_Get_Device_ID_List_SizeW(out n,null,256)!=0)return list;
  var b=new char[n];if(CM_Get_Device_ID_ListW(null,b,n,256)!=0)return list;
  var active=Connected();var groups=new Dictionary<string,Device>();
  var levels=new Dictionary<string,int>();
  foreach(var id in new string(b).ToUpperInvariant().Split('\0')){
   LocalUsb(list,id);if(!id.StartsWith("BTH")&&!id.StartsWith("HID\\"))continue;
   int node;if(CM_Locate_DevNodeW(out node,id,0)!=0)continue;
   string group=BitConverter.ToString(Prop(node,"8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c",2));
   if(group.Length==0)group=id;
   var level=Prop(node,"104ea319-6ee2-4701-bd47-8ddbf425bbe5",2);
   if(level.Length==1&&level[0]<=100)levels[group]=level[0];
   if(!id.StartsWith("BTHENUM\\DEV_")&&!id.StartsWith("BTHLE\\DEV_"))continue;
   string name=System.Text.Encoding.Unicode.GetString(Prop(node,"a45c254e-df1c-4efd-8020-67d146a850e0",14)).TrimEnd('\0');
   if(name.Length==0)name="Устройство Bluetooth";
   string addr=id.Split('\\')[1];
   Device d=list.Find(x=>x.Id==addr);
   if(d==null){d=new Device{Name=name,Id=addr,Link="Bluetooth",Kind=Kind(name)};list.Add(d);}
   groups[group]=d; if(id.StartsWith("BTHENUM")){var cod=Prop(node,"2bd67d8b-8beb-48d5-87e0-6cda3428040a",10);if(cod.Length>=2&&(cod[1]&31)==2)d.Kind="phone";}
   d.Online|=active.Contains(addr)||Prop(node,"78c34fc8-104a-4aca-9ea4-524d52996e57",55).FirstOrDefault()!=0;
  }
  foreach(var pair in groups)if(levels.ContainsKey(pair.Key)){pair.Value.Level=levels[pair.Key];}
  if(rows==null||!rows.Any(r=>r.key.StartsWith("ps:")&&r.connected&&r.percent>=0))Controllers(list,groups);if(rows==null||!rows.Any(r=>(r.key.StartsWith("xinput:")||r.key.StartsWith("xbox:"))&&r.kind=="gamepad"&&r.connected&&r.percent>=0))Xbox(list);if(rows!=null)Merge(list,rows);ReadSignals(list);return list.OrderByDescending(x=>x.Online && x.Level>=0).ThenByDescending(x=>x.Online).ToList();
 }
 
}








