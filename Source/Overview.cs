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
  var sample=OverviewItem.From(new Device{Id="test",Kind="mouse",Link="Bluetooth",Name="WLmouse Beast X",Level=52},h);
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
  TextAt("Мои устройства",32,135,20,bright,true);
  Box(209,137,35,23,Color.FromArgb(38,accent),9);
  TextAt(list.Count.ToString(),226,139,14,accent,true,true);
  if(pages>1){
   Button("‹",301,147,40,32,()=>{sheet=(sheet+pages-1)%pages;Invalidate();});
   TextAt((sheet+1)+" / "+pages,376,153,14,faint,false,true);
   Button("›",409,147,40,32,()=>{sheet=(sheet+1)%pages;Invalidate();});
  }
  if(active==null){
   Box(32,196,418,286,tile,16);
   TextAt(live==null?"Ожидание Volt":live.Failed?"Ошибка чтения":"Нет подключённых устройств",54,232,19,bright,true);
   TextAt(live==null?"Запустите Volt 8.4 из меню «Пуск».":"Подключите или разбудите устройство.",54,280,15,faint);
   TextAt("Затем нажмите правой кнопкой по значку",54,316,15,faint);
   TextAt("на панели задач и выберите «Обновить».",54,339,15,faint);
   Button("Открыть оформление",54,402,210,41,()=>{tab=0;Invalidate();},true);
   Preview();
  }else{
   for(int i=0;i<visible.Count;i++){
    var d=visible[i];int y=177+79*i;
    bool hot=Zone(32,y,413,70,()=>{selectedLive=d.Id;Invalidate();});
    var color=d.Level<0?faint:BlendInk(a.Power(d.Level,d.Charging),bright,19);
    Box(32,y,413,70,Surface(hot?11:5),15);
    if(d==active){
     Box(32,y,413,70,Color.FromArgb(24,accent),15);
     Box(32,y,413,70,Color.FromArgb(149,accent),15,true);
    }
    Box(47,y+14,42,42,Color.FromArgb(24,d==active?accent:bright),13);
    Volt.DeviceIcon(g,d.Kind,d==active?accent:bright,68,y+35);
    OverviewText((a.FirstDevice==d.Id?"★  ":"")+d.Name,100,y+10,230,16,bright,true);
    OverviewText(d.Link+(d.Charging?"  ·  Зарядка":""),100,y+33,226,13,faint);
    OverviewText(d.Percent,348,y+17,95,20,color,true);
    if(d.Level>=0){
     Box(103,y+57,315,4,Surface(16),2);
     if(d.Level>0)Box(103,y+57,Math.Max(4,315*d.Level/100),4,color,2);
    }
   }
   LiveChart(active);
  }
  TextAt(live==null?"Данные появятся после первого опроса":"Последний опрос  "+live.Time.ToLocalTime().ToString("HH:mm:ss")+"     ·     Интервал  "+live.Seconds+" с",34,501,14,faint);
  Button("Эффекты Frost",32,550,143,42,()=>Navigate(-3));
  Button("Виджеты",183,550,115,42,()=>{tab=-2;onBar=true;Invalidate();});
  Button("Индикатор",306,550,139,42,()=>{tab=9;Invalidate();});
 }
 void LiveChart(OverviewItem d){
  Box(466,133,454,465,Surface(5),21);
  Box(466,133,454,465,Color.FromArgb(22,bright),21,true);
  OverviewText(d.Name,490,152,299,18,bright,true);
  var ink=d.Level<0?faint:BlendInk(a.Power(d.Level,d.Charging),bright,22);
  TextAt(d.Percent,488,179,41,bright,true);
  var ring=new RectangleF(804,161,80,80);
  using(var pen=new Pen(Surface(14),7))g.DrawEllipse(pen,ring);
  if(d.Level>0)using(var pen=new Pen(ink,7){StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round})g.DrawArc(pen,ring,-90,3.6f*d.Level);
  Volt.DeviceIcon(g,d.Kind,ink,844,201);
  OverviewText(d.Summary,490,235,311,14,faint);
  using(var rule=new Pen(Color.FromArgb(27,bright)))g.DrawLine(rule,492,273,894,273);
  TextAt("За 24 часа",492,290,16,bright,true);
  if(d.Min>=0){
   TextAt("Мин. "+d.Min+"%     Макс. "+d.Max+"%",676,293,14,faint);
   for(int i=0;i<3;i++){
    int y=334+i*46;
    using(var pen=new Pen(Color.FromArgb(32,bright)))g.DrawLine(pen,532,y,891,y);
    TextAt((100-i*50)+"",493,y-9,12,faint);
   }
   var run=new List<PointF>();
   using(var line=new Pen(accent,2.5f){LineJoin=System.Drawing.Drawing2D.LineJoin.Round})
   using(var area=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(530,329,365,100),Color.FromArgb(95,accent),Color.FromArgb(3,accent),90f))
   using(var point=new SolidBrush(accent)){
    for(int i=0;i<d.Levels.Length;i++){
     var p=new PointF(532+359*(1-d.Minutes[i]/1440f),426-.92f*d.Levels[i]);
     run.Add(p);
     bool end=i==d.Levels.Length-1;
     if(!end&&d.Minutes[i]-d.Minutes[i+1]<=4)continue;
     if(run.Count>1){
      var poly=run.ToList();poly.Add(new PointF(p.X,426));poly.Add(new PointF(run[0].X,426));
      g.FillPolygon(area,poly.ToArray());g.DrawLines(line,run.ToArray());
     }else g.FillEllipse(point,p.X-2,p.Y-2,4,4);
     if(end){
      using(var glow=new SolidBrush(Color.FromArgb(48,accent)))g.FillEllipse(glow,p.X-9,p.Y-9,18,18);
      g.FillEllipse(point,p.X-4,p.Y-4,8,8);
     }
     run.Clear();
    }
   }
   TextAt("−24 ч",532,438,13,faint);TextAt("−12 ч",695,438,13,faint);TextAt("Сейчас",849,438,13,faint);
  }else{
   IconAt("\uE9D2",692,361,30,faint);
   TextAt("Устройство не передаёт заряд",692,393,16,faint,false,true);
  }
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
  OverviewText(!a.Allows(d.Kind)?"Включите категорию во вкладке «Устройства».":d.Level<0&&!a.Usb?"Включите показ устройств без заряда.":"Порядок и видимость на панели задач",502,543,393,14,faint);
 }
}
