using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

public partial class Look {
 public string FirstDevice="";
 public bool PeriodButtons=true;
}
public sealed class OverviewItem {
 public string Id,Name,Kind,Link,Percent,Summary;
 public int Level,Min,Max;
 public bool Charging;
 public int[] Minutes,Levels;
 internal static OverviewItem From(Device d,History h){
  var item=new OverviewItem{Id=d.Id,Name=d.Name,Kind=d.Kind,Link=d.Link+d.SignalText,Percent=d.Percent,Level=d.Level,Charging=d.Charging,Min=-1,Max=-1,Summary="Нет показаний",Minutes=new int[0],Levels=new int[0]};
  if(h==null||h.Data.Count==0||d.Level<0)return item;
  var points=h.Chart(24,160);
  var end=points.Last().Time;
  item.Min=points.Min(p=>p.Level);item.Max=points.Max(p=>p.Level);
  item.Summary=h.Summary();
  item.Minutes=points.Select(p=>(int)(end-p.Time).TotalMinutes).ToArray();
  item.Levels=points.Select(p=>p.Level).ToArray();
  return item;
 }
}
public sealed class OverviewData {
 public DateTime Time;
 public List<OverviewItem> Items=new List<OverviewItem>();
 public int Seconds;
 public bool Failed;
}
// Only current-session data. Studio never opens device handles to refresh this page.
sealed class OverviewBus:IDisposable {
 const int Size=2*1024*1024;
 internal const string Channel=@"Local\VoltOverview81";
 MemoryMappedFile map;
 readonly string name;
 public OverviewBus(string key){name=key;}
 public void Send(OverviewData data){
  var bytes=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(data));
  if(bytes.Length>Size-8)throw new InvalidDataException();
  if(map==null)map=MemoryMappedFile.CreateOrOpen(name,Size);
  using(var view=map.CreateViewAccessor()){
   int generation=view.ReadInt32(0);
   view.Write(0,0);view.Write(4,bytes.Length);
   view.WriteArray<byte>(8,bytes,0,bytes.Length);
   view.Write(0,generation==int.MaxValue?1:generation+1);
  }
 }
 public static OverviewData Read(string key){
  using(var file=MemoryMappedFile.OpenExisting(key,MemoryMappedFileRights.Read))
  using(var view=file.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read)){
   int generation=view.ReadInt32(0),length=view.ReadInt32(4);
   if(generation<=0||length<=0||length>Size-8)return null;
   var bytes=new byte[length];
   if(view.ReadArray<byte>(8,bytes,0,length)!=length||generation!=view.ReadInt32(0))return null;
   return new JavaScriptSerializer().Deserialize<OverviewData>(Encoding.UTF8.GetString(bytes));
  }
 }
 public void Dispose(){if(map!=null)map.Dispose();}
}
partial class Volt {
 readonly OverviewBus dashboard=new OverviewBus(OverviewBus.Channel);
 void Broadcast(){
  try{
   var snapshot=new OverviewData{Time=DateTime.UtcNow,Seconds=timer.Interval/1000,Failed=failed};
   if(!failed)foreach(var d in devices.Where(x=>!misses.ContainsKey(x.Id))){
    History h;logs.TryGetValue(d.Id,out h);
    snapshot.Items.Add(OverviewItem.From(d,h));
   }
   dashboard.Send(snapshot);
  }catch(Exception ex){TraceFault("Обзор",ex);}
 }
 static int PeriodHit(Look look,int x,int y){
  if(!look.PeriodButtons||!look.Has('G')||x<18||x>=358)return -1;
  int top=368+look.GraphShift();
  return y>=top&&y<top+28&&(x-18)%86<82?(x-18)/86:-1;
 }
 int PeriodAt(MouseEventArgs e){
  return Current()==null||Current().Level<0?-1:PeriodHit(cfg,(int)(e.X/scale),(int)(e.Y/scale));
 }
 void PeriodRow(Graphics g){
  if(!cfg.PeriodButtons)return;
  string[] labels={"±12 ч","1 час","24 часа","7 дней"};
  for(int i=0;i<4;i++){
   int x=18+86*i;
   Fill(g,Color.FromArgb(228,Mix(cfg.Get(0),Ink,i==range?82:13)),x,368,82,28,8);
   using(var f=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var b=new SolidBrush(i==range?cfg.Get(0):Ink))
   using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
    g.DrawString(labels[i],f,b,new RectangleF(x,368,82,28),sf);
  }
 }
 internal static OverviewData TestOverview(){
  var h=new History(null);var now=DateTime.UtcNow;
  for(int i=0;i<=48;i++)h.Add(now.AddMinutes((i-48)*30),100-i,false);
  var sample=OverviewItem.From(new Device{Id="test",Kind="mouse",Link="Bluetooth",Name="Mouse",Level=52},h);
  var data=new OverviewData{Time=now,Seconds=60};
  data.Items.Add(sample);
  string key=OverviewBus.Channel+Guid.NewGuid().ToString("N");
  using(var bus=new OverviewBus(key)){
   bus.Send(new OverviewData());bus.Send(data);
   data=OverviewBus.Read(key);
   if(data.Items.Single().Min!=52||data.Items[0].Max!=100||data.Items[0].Minutes.First()!=1440)throw new Exception("Live overview");
  }
  var look=new Look{Order="GBIT"};
  if(PeriodHit(look,280,280)!=3||PeriodHit(look,18,198)!=-1)throw new Exception("Graph navigation");
  look.PeriodButtons=false;
  if(PeriodHit(look,18,280)!=-1||look.Block('G')!=176)throw new Exception("Compact graph");
  return data;
 }
}

partial class Studio {
 const int Home=-4;
 readonly Timer overviewClock=new Timer{Interval=2000};
 OverviewData live;
 int sheet;
 string selectedLive;
 bool liveEnabled;
 void InitOverview(){
  liveEnabled=true;
  overviewClock.Tick+=delegate{RefreshOverview();};
  Shown+=delegate{RefreshOverview();};
 }
 void RefreshOverview(){
  if(!Visible||(tab!=Home&&tab!=PerDevice)||WindowState==FormWindowState.Minimized||pressed>=0)return;
  try{
   var data=OverviewBus.Read(OverviewBus.Channel);
   if(data==null||live!=null&&data.Time==live.Time)return;
   live=data;
  }catch{if(live==null)return;live=null;}
  focus=hover=-1;Invalidate();
 }
 void OverviewText(string s,int x,int y,int width,int size,Color color,bool bold=false){
  using(var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var brush=new SolidBrush(color))
  using(var format=new StringFormat{FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
   g.DrawString(s??"",font,brush,new RectangleF(x,y,width,size+10),format);
 }
 void Overview(){
  var list=live==null?new List<OverviewItem>():live.Items;
  int pages=Math.Max(1,(list.Count+3)/4);sheet=Math.Min(sheet,pages-1);
  var visible=list.Skip(sheet*4).Take(4).ToList();
  var active=visible.FirstOrDefault(x=>x.Id==selectedLive)??visible.FirstOrDefault();
  TextAt("Подключено  ·  "+list.Count,32,149,21,bright,true);
  if(pages>1){
   Button("‹",301,147,40,32,()=>{sheet=(sheet+pages-1)%pages;Invalidate();});
   TextAt((sheet+1)+" / "+pages,376,153,14,faint,false,true);
   Button("›",409,147,40,32,()=>{sheet=(sheet+1)%pages;Invalidate();});
  }
  if(active==null){
   Box(32,196,418,286,tile,16);
   TextAt(live==null?"Ожидание Volt":live.Failed?"Ошибка чтения":"Нет подключённых устройств",54,232,19,bright,true);
   TextAt(live==null?"Запустите Volt 8.2 из меню «Пуск».":"Подключите или разбудите устройство.",54,280,15,faint);
   TextAt("Затем нажмите правой кнопкой по значку",54,316,15,faint);
   TextAt("на панели задач и выберите «Обновить».",54,339,15,faint);
   Button("Открыть оформление",54,402,210,41,()=>{tab=0;Invalidate();},true);
   Preview();
  }else{
   for(int i=0;i<visible.Count;i++){
    var d=visible[i];int y=194+76*i;
    bool hot=Zone(32,y,418,68,()=>{selectedLive=d.Id;Invalidate();});
    Box(32,y,418,68,hot?Hex("32363F"):tile,13);
    if(d==active)Box(32,y,418,68,accent,13,true);
    var color=d.Level<0?faint:a.Power(d.Level,d.Charging);
    OverviewText((a.FirstDevice==d.Id?"★  ":"")+d.Name,46,y+7,295,16,bright,true);
    OverviewText(d.Link+(d.Charging?"  ·  Зарядка":""),46,y+31,295,13,faint);
    OverviewText(d.Percent,348,y+12,98,20,color,true);
    Box(49,y+54,384,5,stroke,2);
    if(d.Level>0)Box(49,y+54,Math.Max(4,384*d.Level/100),5,color,2);
   }
   LiveChart(active);
  }
  TextAt(live==null?"Данные появятся после первого опроса":"Последний опрос  "+live.Time.ToLocalTime().ToString("HH:mm:ss")+"     ·     Интервал  "+live.Seconds+" с",32,504,14,faint);
  Button("Эффекты Frost",32,548,143,40,()=>{tab=-3;Invalidate();},true);
  Button("Виджеты",183,548,115,40,()=>{tab=-2;onBar=true;Invalidate();});
  Button("Индикатор",306,548,144,40,()=>{tab=9;Invalidate();});
 }
 void LiveChart(OverviewItem d){
  Box(480,147,440,449,tile,17);
  OverviewText(d.Name,502,164,396,18,bright,true);
  TextAt("ЗАРЯД   /   24 ЧАСА",502,208,12,accent,true);
  if(d.Min>=0){
   TextAt("Мин. "+d.Min+"%     Макс. "+d.Max+"%",502,236,20,bright,true);
   for(int i=0;i<=2;i++){
    int y=284+i*53;
    using(var pen=new Pen(stroke))g.DrawLine(pen,548,y,891,y);
    TextAt((100-i*50)+"",504,y-9,12,faint);
   }
   PointF prev=PointF.Empty;
   using(var pen=new Pen(accent,2.5f))
   using(var brush=new SolidBrush(accent))
   for(int i=0;i<d.Levels.Length;i++){
    var point=new PointF(548+343*(1-d.Minutes[i]/1440f),390-1.06f*d.Levels[i]);
    if(i>0&&d.Minutes[i-1]-d.Minutes[i]<=4)g.DrawLine(pen,prev,point);
    else g.FillEllipse(brush,point.X-3,point.Y-3,6,6);
    prev=point;
   }
   TextAt("−24 ч",548,400,13,faint);TextAt("Сейчас",850,400,13,faint);
  }else TextAt("Устройство не передаёт заряд",502,272,17,faint);
  OverviewText(d.Summary,502,437,397,15,bright,true);
  bool first=a.FirstDevice==d.Id;
  Button(first?"Открепить":"Показывать первым",502,481,191,39,()=>{
   a.FirstDevice=first?"":d.Id;
   if(!first)a.Excluded.Remove(d.Id);
   Changed();
  },first);
  bool hidden=a.Excluded.Contains(d.Id);
  Button(hidden?"Показать на панели":"Скрыть с панели",702,481,196,39,()=>{
   if(hidden)a.Excluded.Remove(d.Id);
   else{a.Excluded.Add(d.Id);if(first)a.FirstDevice="";}
   Changed();
  });
  OverviewText(!a.Allows(d.Kind)?"Включите категорию во вкладке «Устройства».":d.Level<0&&!a.Usb?"Включите показ устройств без заряда.":"Сохраните выбор кнопкой «Применить».",502,543,393,14,faint);
 }
}
