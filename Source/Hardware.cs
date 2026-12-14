using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading;
using Microsoft.Win32.SafeHandles;
sealed class Gear{
 public string Name,Path,Link,Kind,Key;
 public int MaxRate,Power=-1;
 public string Track,Driver,Source,EndpointId;public Reader.Row Sensor;
 public bool Native{get{return Path!=null||Driver!=null;}}
}
sealed class HardwareState{
 public int Profile,Rate,Active,Debounce=-1,Lift=-1;
 public int[] Dpi;
 public HardwareState Copy(){var s=(HardwareState)MemberwiseClone();s.Dpi=(int[])Dpi.Clone();return s;}
 public bool Matches(HardwareState b){
  return b!=null&&Profile==b.Profile&&Rate==b.Rate&&Active==b.Active&&Dpi.SequenceEqual(b.Dpi)&&Debounce==b.Debounce&&Lift==b.Lift;
 }
}
partial class Reader{
 static readonly Dictionary<string,string> wlNames=new Dictionary<string,string>{
  {"A880","Beast X Max"},{"A881","Beast X Max"},{"A868","Beast X Mini Pro"},{"A869","Beast X Mini Pro"},
  {"A885","Beast X Mini"},{"A886","Beast X Mini"},{"A883","Beast X"},{"A884","Beast X"},
  {"A870","Beast X Pro"},{"A871","Beast X Pro"},{"A878","Sword X"},{"A879","Sword X"},
  {"A872","Strider"},{"A873","Strider"},{"A874","Ying"},{"A875","Ying"},
  {"A863","Huan"},{"A864","Huan"},{"A866","Beast Miao"},{"A867","Beast Miao"},{"A882","1K Receiver"}
 };
 public static bool WlControls(Device d){
  if(d.Id=="beast"||d.Id=="sample")return true;
  return wlNames.Any(x=>d.Id.EndsWith(":"+x.Key,StringComparison.OrdinalIgnoreCase)||string.Equals("WLmouse "+x.Value,d.Name,StringComparison.OrdinalIgnoreCase));
 }
 static string WlId(string path){
  int i=path.IndexOf("VID_36A7&PID_");if(i<0||i+17>path.Length)return "";
  string key=path.Substring(i+13,4);return wlNames.ContainsKey(key)?key:"";
 }
 static SafeFileHandle MousePort(string path){
  if(WlId(path)=="")throw new IOException();
  var h=CreateFile(path,0xc0000000,3,IntPtr.Zero,3,0,IntPtr.Zero);
  IntPtr p;
  if(!h.IsInvalid&&HidD_GetPreparsedData(h,out p)){
   var caps=new ushort[64];try{HidP_GetCaps(p,caps);}finally{HidD_FreePreparsedData(p);}
   if(caps[0]==0&&caps[1]==65535&&caps[4]==65)return h;
  }
  h.Dispose();throw new IOException();
 }
 public static List<Gear> MatchedGears(List<Device> devices){
  var result=new List<Gear>();
  foreach(string path in Paths().Distinct()){
   string key=WlId(path);
   if(key=="")continue;
   try{using(MousePort(path)){
    bool usb="A881 A869 A886 A884 A871 A879 A873 A875 A864 A867".Split(' ').Contains(key);
    result.Add(new Gear{Name="WLmouse "+wlNames[key],Key=key,Path=path,Kind="mouse",Link=usb?"USB":"2,4 ГГц",MaxRate=key=="A882"?1000:8000});
   }}catch(IOException){}
  }
  foreach(var item in devices.Where(d=>d.Online)){
   var existing=result.FirstOrDefault(x=>x.Path!=null&&(item.Id=="beast"&&x.Name.EndsWith("Max")||item.Id.EndsWith(":"+x.Key,StringComparison.OrdinalIgnoreCase)));
   if(existing!=null){existing.Track=item.Id;existing.Power=item.Level;continue;}
   result.Add(new Gear{Name=item.Name,Key=item.Id,Link=item.Link,Kind=item.Kind,Power=item.Level,Track=item.Id,Sensor=item.Source,Source=item.Source==null?null:item.Source.key,Driver=Capable(item.Source)?item.Source.driver:null});
  }
  return result;
 }
 public static List<Gear> Available(){
  var result=MatchedGears(Scan());
  AddInputs(result);
  for(int flow=0;flow<=1;flow++){
   foreach(var ep in Endpoint.List(flow)){
    if(string.IsNullOrEmpty(ep.Name))continue;
    var match=result.FirstOrDefault(x=>x.EndpointId==null&&(flow==1?x.Kind=="mic":x.Kind=="audio"||x.Kind=="buds"||x.Kind=="speaker")&&ep.Name.IndexOf(x.Name,StringComparison.OrdinalIgnoreCase)>=0);
    if(match!=null)match.EndpointId=ep.Id;
    else result.Add(new Gear{Name=ep.Name,EndpointId=ep.Id,Kind=flow==1?"mic":"audio",Key="audio:"+ep.Id,Link=flow==1?"Аудиовход":"Аудиовыход"});
   }
  }
  return result;
 }
 public static readonly int[] Rates={125,250,500,1000,2000,4000,8000};
 static readonly int[] codes={8,4,2,1,32,64,128};
 static byte[] PacketFor(int page,int op,int length,int profile,int value){
  byte[] request=new byte[65];
  request[3]=2;request[4]=(byte)length;request[5]=(byte)page;request[6]=(byte)op;
  request[7]=(byte)profile;request[8]=(byte)value;return request;
 }
 static byte[] Query(SafeFileHandle h,byte[] q){
  if(!HidD_SetFeature(h,q,q.Length))throw new IOException();
  for(int attempt=0;attempt<12;attempt++){
   Thread.Sleep(45);
   var r=new byte[65];
   if(!HidD_GetFeature(h,r,r.Length))continue;
   if(r[3]!=2||r[5]!=q[5]||r[6]!=q[6])continue;
   int offset=r[1]==161?7:r[2]==161?8:0;
   if(offset>0)return r.Skip(offset).ToArray();
  }
  throw new IOException();
 }
 static byte[] Fetch(SafeFileHandle h,int profile,int page,int op){
  var data=Query(h,PacketFor(page,op,op==129?10:2,profile,op==129?6:0));
  if(data[0]!=profile)throw new IOException();return data;
 }
 static HardwareState Snapshot(SafeFileHandle h){
  int id=Query(h,PacketFor(0,133,1,0,0))[0];
  if(id>6)throw new IOException();
  int raw=Fetch(h,id,1,128)[1],index=Array.IndexOf(codes,raw==16?1:raw);
  int active=Fetch(h,id,1,130)[1];
  var data=Fetch(h,id,1,129);
  int n=data[1];
  if(n<1||n>6||active<1||active>n||index<0)throw new IOException();
  var s=new HardwareState{Profile=id,Rate=Rates[index],Active=active-1,Dpi=new int[2*n]};
  for(int k=0;k<s.Dpi.Length;k++)s.Dpi[k]=data[2+2*k]*256+data[3+2*k];
  if(s.Dpi[2*s.Active]<1)throw new IOException();
  try{int d=Fetch(h,id,0,136)[1];if(d<=20)s.Debounce=d;}catch(IOException){}
  try{int v=Fetch(h,id,1,136)[1];if(v==1||v==2||v==135)s.Lift=v;}catch(IOException){}
  return s;
 }
 public static List<byte[]> Plan(HardwareState old,HardwareState next,int maxRate){
  var list=new List<byte[]>();int id=old.Profile;
  if(id!=next.Profile||old.Dpi.Length!=next.Dpi.Length||old.Dpi.Length>12||next.Active<0||next.Active*2>=old.Dpi.Length)throw new InvalidDataException();
  if(!old.Dpi.SequenceEqual(next.Dpi)){
   var pkt=PacketFor(1,1,26,id,old.Dpi.Length/2);
   for(int k=0;k<old.Dpi.Length;k++){
    int v=next.Dpi[k];
    if(v!=old.Dpi[k]&&(v<100||v>30000||v%50!=0))throw new InvalidDataException();
    pkt[9+2*k]=(byte)(v>>8);pkt[10+2*k]=(byte)v;
   }
   list.Add(pkt);
  }
  if(next.Active!=old.Active){
   if(next.Dpi[2*next.Active]<1)throw new InvalidDataException();
   list.Add(PacketFor(1,2,2,id,next.Active+1));
  }
  if(next.Debounce!=old.Debounce){
   if(old.Debounce<0||next.Debounce<0||next.Debounce>20)throw new InvalidDataException();
   list.Add(PacketFor(0,8,2,id,next.Debounce));
  }
  if(next.Lift!=old.Lift){
   if(old.Lift<1||(next.Lift!=1&&next.Lift!=2&&next.Lift!=135))throw new InvalidDataException();
   list.Add(PacketFor(1,8,2,id,next.Lift));
  }
  if(old.Rate!=next.Rate){
   int i=Array.IndexOf(Rates,next.Rate);if(i<0||next.Rate>maxRate)throw new InvalidDataException();
   list.Add(PacketFor(1,0,2,id,codes[i]));
  }
  return list;
 }
 static T Serialized<T>(Func<T> action){
  using(var gate=new Mutex(false,@"Local\VoltHardware71")){
   try{if(!gate.WaitOne(13000))throw new IOException();}catch(AbandonedMutexException){}
   try{return action();}finally{gate.ReleaseMutex();}
  }
 }
 public static HardwareState Configure(Gear g,HardwareState old,HardwareState wanted){
  var result=Serialized(()=>UsePort(g,old,wanted));
  if(wanted!=null){
   try{System.Threading.EventWaitHandle evt;
    if(System.Threading.EventWaitHandle.TryOpenExisting(@"Local\VoltProfile74",out evt))using(evt)evt.Set();
   }catch(UnauthorizedAccessException){}
  }
  return result;
 }
 static HardwareState UsePort(Gear g,HardwareState old,HardwareState wanted){
  if(g.Driver!=null)return HubProfile(g,wanted);
  if(!g.Native||g.Key!=WlId(g.Path))throw new IOException();
  using(var port=MousePort(g.Path)){
   var live=Snapshot(port);
   if(wanted==null)return live;
   if(!live.Matches(old))throw new InvalidOperationException();
   foreach(var cmd in Plan(old,wanted,g.MaxRate)){
    Query(port,cmd);Thread.Sleep(65);
   }
   return Snapshot(port);
  }
 }
}






