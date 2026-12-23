using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;
partial class Reader{
 public class Row{
  public string driver{get;set;}public string tag{get;set;}public int slot{get;set;}public int[] dpi{get;set;}
  public string key{get;set;}public string name{get;set;}public string via{get;set;}public string kind{get;set;}
  public string detail{get;set;}public string level{get;set;}public int percent{get;set;}public bool charging{get;set;}
  public bool connected{get;set;}public bool asleep{get;set;}public long? measuredAt{get;set;}
 }
 public static volatile string HubStatus;
 static List<Row> ReadHub(string args=""){
  var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"batteryhub-json.exe");
  if(args=="")HubStatus="модуль недоступен";
  if(!File.Exists(path))return null;
  try{
   using(var p=new Process()){
    p.StartInfo=new ProcessStartInfo(path,args){WorkingDirectory=Path.GetDirectoryName(path),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8};
    if(File.Exists(Path.Combine(Look.Root,"skip-g435")))p.StartInfo.EnvironmentVariables["VOLT_SKIP_G435"]="1";
    p.Start();var result=p.StandardOutput.ReadToEndAsync();
    if(!p.WaitForExit(args==""?8500:21000)){p.Kill();if(args=="")HubStatus="тайм-аут";return null;}
    if(p.ExitCode!=0||!result.Wait(1000))return null;
    var rows=new JavaScriptSerializer().Deserialize<List<Row>>(result.Result);if(args=="")HubStatus="ответ получен";return rows;
   }
  }catch(Exception){return null;}
 }
 public static volatile bool Signals;
 static void ReadSignals(List<Device> devices){
  if(!Signals)return;
  var matches=devices.Where(x=>x.Online&&System.Text.RegularExpressions.Regex.IsMatch(x.Id??"",@"\ADEV_[A-F0-9]{12}\z")).Take(24).ToList();
  if(matches.Count==0)return;
  var result=ReadHub("--signal "+string.Join(" ",matches.Select(x=>x.Id.Substring(4))));
  if(result==null)return;
  foreach(var d in matches){
   var row=result.FirstOrDefault(x=>x.key==d.Id);
   if(row!=null&&row.slot<0&&row.slot>=-127)d.Rssi=row.slot;
  }
 }
 static string HubKind(Row row){
  string n=row.name.ToLowerInvariant();
  if(n.Contains("buds")||n.Contains("airpods")&&!n.Contains("max")||n.Contains("earphones")||n.Contains("freepods"))return "buds";
  if(n.Contains("микрофон")||n.Contains("microphone")||n.Contains("quadcast")||n.Contains("yeti"))return "mic";
  if(n.Contains("watch"))return "watch";
  if(n.Contains("stylus")||n.Contains("surface pen"))return "pen";
  switch(row.kind){case "buds":case "mouse":case "keyboard":case "phone":return row.kind;case "gamepad":return "pad";case "headset":return "audio";case "speaker":return "speaker";case "microphone":return "mic";}
  var k=Kind(row.name);return k=="bt"?"battery":k;
 }
 static void Merge(List<Device> list,List<Row> rows){
  var claimed=new HashSet<Device>();
  foreach(var r in rows){
   if(!r.connected||r.asleep||string.IsNullOrEmpty(r.key)||string.IsNullOrEmpty(r.name)||r.percent>100)continue;
   string kind=HubKind(r);
   string via=(r.via??"").Replace("2.4 GHz receiver","Приёмник 2,4 ГГц").Replace(" receiver"," · USB");
   if(r.key=="wlmouse:A880"&&!list.Any(x=>x.Id=="beast"))list.Add(new Device{Id="beast",Kind="mouse",Name="WLmouse Beast MAX",Link=via});var d=list.OrderByDescending(x=>x.Online).FirstOrDefault(x=>!claimed.Contains(x)&&(x.Name.Equals(r.name,StringComparison.OrdinalIgnoreCase)||(x.Id=="beast"&&r.key=="wlmouse:A880")||(x.Kind=="pad"&&x.Name.StartsWith("DualSense")&&r.name=="DualSense"&&x.Online)));
   if(d==null&&kind=="pad"&&(r.key.StartsWith("xinput:")||r.key.StartsWith("xbox:")))d=list.FirstOrDefault(x=>!claimed.Contains(x)&&x.Online&&x.Name.ToLowerInvariant().Contains("xbox")&&x.Kind=="pad");if(d==null&&r.name=="DualSense")d=list.FirstOrDefault(x=>!claimed.Contains(x)&&x.Online&&x.Name.StartsWith("DualSense"));if(d==null){
    d=new Device{Id="Hub"+r.key,Name=r.name,Kind=kind,Link=via};list.Add(d);
   }
   d.Source=r;claimed.Add(d);if(r.name=="DualSense")d.Name="DualSense";
   d.Online=true;if(kind!="battery")d.Kind=kind;
   if(d.Level<0&&r.percent>=0){
    d.Level=r.percent;d.Charging=r.charging;d.Link=via;
    d.Approx=(r.key.StartsWith("ps:")&&r.percent<100)||!string.IsNullOrEmpty(r.level);
   }
   if(!string.IsNullOrWhiteSpace(r.detail)&&r.detail.Length<60)d.Detail=r.detail;
  }
 }
 static void LocalUsb(List<Device> list,string id){
  if(!id.StartsWith("USB\\VID_")||id.Contains("&MI_"))return;
  string kind=null;
  if(id.StartsWith("USB\\VID_36A7&PID_F887\\"))kind="keyboard";
  if(id.StartsWith("USB\\VID_0951&PID_16A4\\"))kind="audio";
  if(kind==null)return;
  int node;if(CM_Locate_DevNodeW(out node,id,0)!=0)return;
  string name=Encoding.Unicode.GetString(Prop(node,"540b947e-8b40-45bc-a8a2-6a0b894cbda2",4)).TrimEnd('\0');
  if(name.Length==0)name=kind=="keyboard"?"WLKB YING 75":"HyperX Virtual Surround Sound";
  list.Add(new Device{Id=id.Split('\\')[1],Kind=kind,Name=name,Link="USB",Online=true});
 }
}



