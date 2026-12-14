using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
partial class Reader{
 [DllImport("hid.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern bool HidD_GetProductString(SafeFileHandle h,byte[] buf,int length);
 static void AddInputs(List<Gear> result){
  var known=new HashSet<string>();
  foreach(var path in Paths()){
   int pos=path.IndexOf("VID_");if(pos<0||path.Length<pos+17||WlId(path)!="")continue;
   string vid=path.Substring(pos,17);
   if(result.Any(g=>!g.Key.StartsWith("HID:")&&g.Key.Contains(vid)))continue;
   using(var h=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){
    IntPtr p;if(h.IsInvalid||!HidD_GetPreparsedData(h,out p))continue;
    var c=new ushort[64];try{HidP_GetCaps(p,c);}finally{HidD_FreePreparsedData(p);}
    if(c[1]!=1)continue;
    string kind=c[0]==2?"mouse":c[0]==6?"keyboard":c[0]==4||c[0]==5?"pad":"";
    if(kind=="")continue;
    var bytes=new byte[254];string label=HidD_GetProductString(h,bytes,bytes.Length)?Encoding.Unicode.GetString(bytes).TrimEnd('\0').Trim():"";
    string group=Group(path);string key="HID:"+vid+":"+(group==""?vid:group);
    if(known.Contains(key)){
     var existing=result.FirstOrDefault(x=>x.Key==key);
     if(existing!=null&&(kind=="pad"||kind=="mouse"&&existing.Kind=="keyboard"&&label.ToLowerInvariant().Contains("mouse")))existing.Kind=kind;
     continue;
    }
    if(result.Any(g=>g.Name.Equals(label,StringComparison.OrdinalIgnoreCase)&&!g.Key.StartsWith("HID:")||g.Driver=="logi"&&vid.StartsWith("VID_046D")&&label.ToLowerInvariant().Contains("receiver")||g.Driver=="razer"&&g.Source.EndsWith(vid.Substring(13),StringComparison.OrdinalIgnoreCase)))continue;
    if(label=="")label=(kind=="mouse"?"Мышь":kind=="keyboard"?"Клавиатура":"Геймпад")+" "+vid.Substring(4,4)+":"+vid.Substring(13);
    known.Add(key);result.Add(new Gear{Name=label,Kind=kind,Key=key,Link="HID"});
   }
  }
 }
 public static bool Capable(Row row){
  return row!=null&&row.connected&&!row.asleep&&row.kind=="mouse"&&(row.driver=="logi"||row.driver=="razer")&&row.dpi!=null&&row.dpi.Length>0&&row.dpi.Length<=8&&row.slot>=0&&row.slot<row.dpi.Length&&row.dpi.All(n=>n>0&&n<=65535)&&!string.IsNullOrEmpty(row.tag)&&row.tag.Length<=4096&&row.tag.All(Uri.IsHexDigit);
 }
 static HardwareState HubProfile(Gear g,HardwareState wanted){
  var row=g.Sensor;
  if(!Capable(row))throw new IOException();
  if(wanted!=null){
   int i=wanted.Active;
   if(i<0||i>=row.dpi.Length)throw new IOException();
   int dpi=wanted.Dpi[2*i];
   var rows=ReadHub("--volt-dpi "+row.tag+" "+i+" "+dpi);
   row=rows==null?null:rows.SingleOrDefault(r=>r.key==g.Source&&r.driver==g.Driver&&Capable(r));
   if(row==null)throw new IOException();
   g.Sensor=row;
   if(row.dpi[row.slot]!=dpi)throw new InvalidOperationException();
  }
  return new HardwareState{Active=row.slot,Dpi=row.dpi.SelectMany(x=>new[]{x,x}).ToArray()};
 }
}
partial class Studio{
 readonly Timer changes=new Timer{Interval=850};
 bool queued;
 void MonitorDevices(){
  changes.Tick+=async delegate{
   if(tab<11||!Visible){changes.Stop();return;}
   if(loading)return;
   if(Pending){queued=true;changes.Stop();Invalidate();return;}
   changes.Stop();await ScanGear();
  };
 }
 protected override void WndProc(ref Message m){
  base.WndProc(ref m);
  if(m.Msg==0x219&&tab>=11&&!IsDisposed&&changes!=null){
   changes.Stop();changes.Start();
  }
 }
 void BasicGear(Gear device){
  bool kb=device.Key.Contains("36A7&PID_F887");
  bool audio=new[]{"buds","speaker","mic","audio"}.Contains(device.Kind);
  TextAt("Подключение",504,213,14,faint);
  ShortText(device.Link,504,236,385,16,bright);
  TextAt("Заряд",504,279,14,faint);
  TextAt(device.Power>=0?device.Power+"%":"Нет данных о заряде",504,302,16,bright);
  if(kb)Button("Веб-редактор клавиатуры WLmouse",504,355,390,40,()=>{try{System.Diagnostics.Process.Start("https://kb75.wlmouse.gg/");}catch{MessageBox.Show("https://kb75.wlmouse.gg/");}},true);
  else if(audio)Button("Громкость и звук",504,355,390,40,()=>{
   tab=13;ScanSound(device.Kind=="mic"?1:0);
   int index=device.EndpointId!=null?outputs.FindIndex(x=>x.Id==device.EndpointId):outputs.FindIndex(x=>x.Name.Equals(device.Name,StringComparison.OrdinalIgnoreCase)||x.Name.IndexOf(device.Name,StringComparison.OrdinalIgnoreCase)>=0);
   if(index>=0)audioIndex=index;else if(device.EndpointId!=null){tab=11;MessageBox.Show(this,"Аудиоустройство отключено. Обновите список.","Volt Studio");}Invalidate();
  },true);
  else if(device.Kind=="pad")Button("Проверить XInput",504,355,390,40,()=>{tab=12;Invalidate();},true);
  else{
   TextAt(device.Kind=="mouse"?"Мышь не передала параметры DPI и частоты.":"Устройство не передало аппаратные настройки.",504,365,14,faint);
   TextAt("Доступные настройки",504,410,15,bright,true);
  }
  if(device.Track==null&&!audio){
   string route=device.Kind=="mouse"?"mousetouchpad":device.Kind=="keyboard"?"typing":device.Link=="Bluetooth"?"bluetooth":"connecteddevices";
   Button("Параметры Windows",504,465,390,40,()=>{try{System.Diagnostics.Process.Start("ms-settings:"+route);}catch{MessageBox.Show("Откройте параметры Windows.");}});
   TextAt("Общие параметры Windows действуют на все",504,521,14,faint);
   TextAt("устройства этого типа.",504,544,14,faint);
  }
  if(audio&&device.Track==null){
   TextAt(device.Kind=="mic"?"Доступна регулировка уровня микрофона.":"Доступна регулировка громкости выхода.",504,439,14,faint);
   TextAt("Изменения звука применяются сразу.",504,468,14,faint);
  }
  if(device.Track!=null){
   Check("Показывать на панели задач",504,451,390,!a.Excluded.Contains(device.Track),()=>{
    if(!a.Excluded.Remove(device.Track))a.Excluded.Add(device.Track);
   });
   TextAt("Учитываются общие фильтры вкладки «Устройства».",504,509,13,faint);
   TextAt("Нажмите «Сохранить тему» для применения.",504,534,13,faint);
  }
 }
 void DpiPage(Gear device){
  bool rz=device.Driver=="razer";
  TextAt(rz?"Razer   /   Профиль мыши":"Logitech   /   HID++",504,204,15,accent,true);
  TextAt("Доступные уровни DPI",504,249,15,bright);
  int n=edit.Dpi.Length/2;
  for(int j=0;j<n;j++){
   int i=j;Button(edit.Dpi[i*2].ToString(),504+i%4*99,278+i/4*44,93,36,()=>{
    if(i!=edit.Active){edit=original.Copy();edit.Active=i;Invalidate();}
   },i==edit.Active);
  }
  int slot=edit.Active*2;
  Button("Задать DPI   ·   "+edit.Dpi[slot],504,379,390,40,()=>EnterDpi(edit.Dpi[slot]));
  TextAt(rz?"Изменяется только выбранный уровень.":"Мышь выберет ближайшее доступное значение.",504,439,14,faint);
  ShortText(Pending?"Ожидает записи":message,504,484,390,14,accent);
  Button("Обновить",504,536,148,39,async()=>await ScanGear());
  Button("Записать в мышь",667,536,227,39,async()=>{if(Pending)await LoadGear(selectedGear,true);},Pending);
 }
}


