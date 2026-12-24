using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.IO;
partial class Volt:Form {

 NotifyIcon idle; Strip strip; Dictionary<string,History> logs=new Dictionary<string,History>();
 List<Device> devices=new List<Device>();
 Timer timer=new Timer{Interval=10000};
 bool busy,failed,rescan;
 protected override void WndProc(ref Message m){
  base.WndProc(ref m);
  if(m.Msg==0x219&&strip!=null&&!IsDisposed&&!Disposing)rescan=true;
 }
 string selected="";
 int range,hover=-1; DateTime updated; bool night; ContextMenuStrip menu; string themeFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VoltTray","dark");
 int[] spans={12,1,24,168};
 float scale;
 Device Current(){return devices.Find(x=>x.Id==selected)??devices.FirstOrDefault();}
 Volt(bool preview){
  Text="Volt";BackColor=bg;DoubleBuffered=false;ShowInTaskbar=false;TopMost=true;
  FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
  SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.Opaque,true);scale=1;if(!preview)using(var g=CreateGraphics())scale=g.DpiX/96f;
  ClientSize=new Size((int)(376*scale),(int)(370*scale));
  snowClock.Tick+=delegate{PaintCard();};
  dismiss.Tick+=delegate{
   var p=Cursor.Position;
   if(!floating||!Visible){dismiss.Stop();return;}
   if(Rectangle.Inflate(Bounds,3,3).Contains(p)||(strip!=null&&strip.Near(p)))outside=0;
   else if(++outside>=2)Hide();
  };
  Assign(cfg);applied=File.GetLastWriteTimeUtc(Look.FileName);if(preview)return;SetupMenu();idle=new NotifyIcon{Icon=Badge("volt",0,false,Light()),Text="Volt • Нет показаний заряда",ContextMenuStrip=menu};idle.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Open("");};strip=new Strip(this);ListenStudio();
  alertClock.Tick+=delegate{alertClock.Stop();warning.Visible=false;};Deactivate+=delegate{Hide();};
  timer.Tick+=delegate{Poll();};
  FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing||e.CloseReason==CloseReason.TaskManagerClosing){e.Cancel=true;Hide();}};
 }
 async void Stop(){
  if(stopping)return;
  stopping=true;
  timer.Stop();
  for(int i=0;i<40&&gameBusy;i++)await Task.Delay(100);
  if(!gameBusy&&savedMouse!=null){
   var restore=Task.Run(()=>RestoreMouse());
   await Task.WhenAny(restore,Task.Delay(4500));
   if(restore.IsFaulted)TraceFault("Возврат профиля",restore.Exception);
  }
  alertClock.Stop();warning.Visible=false;timer.Stop();timer.Dispose();idle.Visible=false;idle.Icon.Dispose();idle.Dispose();strip.Dispose();Hide();Application.ExitThread();
 }
 void Open(string id){
  dismiss.Stop();floating=false;selected=id;hover=-1;FitCard();
  var pt=Cursor.Position;var a=Screen.FromPoint(pt).WorkingArea;
  int x=Math.Max(a.Left+6,Math.Min(pt.X-Width/2,a.Right-Width-10));
  int y=pt.Y<a.Top+Height+12?Math.Max(pt.Y+12,a.Top+10):Math.Min(a.Bottom-10-Height,pt.Y-Height-10);
  Location=new Point(x,Math.Min(y,a.Bottom-Height));
  Show();Activate();BringToFront();PaintCard();Poll();
 }
 static List<Device> Read(){return Reader.Scan().Where(d=>d.Online).ToList();}
 readonly Dictionary<string,int> misses=new Dictionary<string,int>();
 List<Device> Stable(List<Device> data){
  var keep=new List<Device>();
  foreach(var old in devices){
   var d=data.FirstOrDefault(x=>x.Id==old.Id);
   if((d==null||(old.Level>=0&&d.Level<0))&&cfg.Grace>0){
    int n;misses.TryGetValue(old.Id,out n);
    if(n<cfg.Grace){misses[old.Id]=n+1;keep.Add(old);if(d!=null)data.Remove(d);continue;}
   }
   misses.Remove(old.Id);if(d!=null){keep.Add(d);data.Remove(d);}
  }
  keep.AddRange(data);return keep;
 }
 async void Poll(){
  if(busy||gameBusy||stopping||IsDisposed)return;rescan=false;busy=true;
  try{
   var data=await Task.Run(()=>Read());
   if(IsDisposed||stopping||Disposing)return;
   AdjustInterval(data);strip.UpdateReadings(data.ToList(),false);
   devices=Stable(data);failed=false;if(Current()==null||!misses.ContainsKey(Current().Id))updated=DateTime.UtcNow;
   foreach(var d in devices.Where(x=>x.Level>=0&&!misses.ContainsKey(x.Id))){
    if(!logs.ContainsKey(d.Id))logs[d.Id]=new History(d.Id);
    logs[d.Id].Add(DateTime.UtcNow,d.Level,d.Charging);Low(d);
   }
  }catch(Exception ex){TraceFault("Опрос",ex);failed=true;if(!IsDisposed)strip.ClearReadings();}
  finally{busy=false;if(!IsDisposed&&!stopping){Broadcast();SyncIcons();if(Visible)PaintCard();}}
 }
 void SyncIcons(){FitCard();strip.Sync();} void ShowMouseGuide(){
  try{Hide();System.Diagnostics.Process.Start(Path.Combine(Application.StartupPath,"VoltStudio.exe"),"--mouse");}
  catch(Exception e){MessageBox.Show(e.Message,"Volt");}
 }
 void SetupMenu(){
  menu=new ContextMenuStrip();menu.Items.Add("Настройки интерфейса…",null,delegate{try{System.Diagnostics.Process.Start(Path.Combine(Application.StartupPath,"VoltStudio.exe"));}catch(Exception e){MessageBox.Show(e.Message,"Volt");}});Appearance();SuiteMenu();
  menu.Items.Add("Проверка заряда мыши…",null,delegate{ShowMouseGuide();});
  menu.Items.Add("Обновить",null,delegate{Poll();});
  menu.Items.Add("Сменить тему",null,delegate{cfg.Paint=Look.Palettes[night?1:0].Split(' ');Assign(cfg);Persist();});
  var intervals=new ToolStripMenuItem("График");
  foreach(string label in new[]{"12 ч + прогноз","1 час","24 часа","7 дней"}){
   var opt=new ToolStripMenuItem(label){Checked=intervals.DropDownItems.Count==range};
   opt.Click+=delegate{foreach(ToolStripMenuItem t in intervals.DropDownItems)t.Checked=t==opt;range=intervals.DropDownItems.IndexOf(opt);Persist();Open(selected);};
   intervals.DropDownItems.Add(opt);
  }
  intervals.DropDownOpening+=delegate{for(int i=0;i<intervals.DropDownItems.Count;i++)((ToolStripMenuItem)intervals.DropDownItems[i]).Checked=i==range;};
  menu.Items.Add(intervals);menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Выйти из Volt",null,delegate{Stop();});
 }
 protected override void OnMouseMove(MouseEventArgs e){
  int x=(int)(e.X/scale),y=(int)(e.Y/scale);
  Cursor=PeriodAt(e)>=0||QuickHit(e,false)||Current()!=null&&Current().Id=="beast"&&y>=Height/scale-37?Cursors.Hand:Cursors.Default;
  y-=cfg.GraphShift();int pos=cfg.Has('G')&&x>=18&&x<=358&&y>=218&&y<=344?Math.Min(356,Math.Max(20,x)):-1;
  if(pos!=hover){hover=pos;PaintCard();}
 }
 protected override void OnMouseLeave(EventArgs e){hover=-1;PaintCard();}
 protected override void OnMouseUp(MouseEventArgs e){
  if(!ClientRectangle.Contains(e.Location)||(e.Button!=MouseButtons.Left&&e.Button!=MouseButtons.Right))return;
  if(e.Button==MouseButtons.Right){Hide();menu.Show(Cursor.Position);}
  else if(PeriodAt(e)>=0){
   range=PeriodAt(e);hover=-1;Persist();PaintCard();
  }
  else if(QuickHit(e,true))return;
  else if(Current()!=null&&Current().Id=="beast"&&e.Y/scale>=Height/scale-37)ShowMouseGuide();
  else if(e.Y/scale<50&&devices.Count>1)MoveDevice(1);
  else Poll();
 }
 void MoveDevice(int delta){if(devices.Count>0)selected=devices[(devices.IndexOf(Current())+devices.Count+delta)%devices.Count].Id;FitCard();PaintCard();}
 protected override void OnMouseWheel(MouseEventArgs e){MoveDevice(-Math.Sign(e.Delta));}
 protected override bool ProcessCmdKey(ref Message msg,Keys key){
  if(key==Keys.Escape){Hide();return true;}
  if(key==Keys.Left||key==Keys.Right){MoveDevice(key==Keys.Left?-1:1);return true;}
  return base.ProcessCmdKey(ref msg,key);
 }
 readonly Frost frost=new Frost();
 readonly Timer dismiss=new Timer{Interval=75};
 int outside;
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x80000|0x80;return c;}}
 protected override void Dispose(bool disposing){if(disposing){if(signals!=null)foreach(var request in signals)request.Dispose();dashboard.Dispose();alertClock.Dispose();warning.Dispose();if(chooser!=null)chooser.Dispose();snowClock.Dispose();dismiss.Dispose();frost.Dispose();}base.Dispose(disposing);}
 protected override void OnVisibleChanged(EventArgs e){
  base.OnVisibleChanged(e);
  snowClock.Enabled=Visible&&cfg.AnimateCard();
  if(Visible)PaintCard();
  else{dismiss.Stop();floating=false;outside=0;}
 }
 void PaintCard(){if(Visible&&!IsDisposed&&!Disposing&&!frost.Present(this,Draw))Hide();}
 protected override void OnPaint(PaintEventArgs e){}
 Color Ink{get{return cfg.Get(1);}}
 Color Sub{get{return Mix(Ink,cfg.Get(0),30);}}
 Color LevelColor(int n){return cfg.Power(n,false);}
 void Draw(Graphics g){
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var pane=Frost.Path(.6f,.6f,Width-1.2f,Height-1.2f,cfg.Radius*scale)){
   // Alpha zero would send clicks through the empty space between glyphs.
   if(cfg.NoCardBase){using(var hit=new SolidBrush(Color.FromArgb(1,0,0,0)))g.FillPath(hit,pane);}
   else if(cfg.Glass&&!SystemInformation.HighContrast)Frost.Pane(g,pane,cfg.Get(0),cfg.CardClear,cfg);
   else using(var brush=new SolidBrush(cfg.Get(0)))g.FillPath(brush,pane);
   if(!cfg.NoCardBase&&cfg.FxCard)Prism.Wash(g,cfg,pane,cfg.Intensity);
  }
  g.ScaleTransform(scale,scale);
  g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
  if(!cfg.NoCardBase)cfg.SkyLight(g,376,Height/scale);
  if(cfg.Winter&&!cfg.NoCardBase)Flurry.Draw(g,376,Height/scale,38,cfg.Radius);
  if(cfg.Border&&!cfg.NoCardBase)using(var pen=new Pen(cfg.Winter?C("99DCFF"):night?C("333437"):C("DADDDD"),1.4f))using(var shape=Box(1,1,374,Height/scale-2,cfg.Radius))g.DrawPath(pen,shape);
  var d=Current();
  if(d==null){
   LabelAt(g,"Volt",20,21,19,Ink,330,true);
   LabelAt(g,failed?"Не удалось прочитать заряд":updated==DateTime.MinValue?"Поиск устройств…":"Нет подключённых устройств",20,90,17,Ink,340,true);
   LabelAt(g,"Интервал проверки — "+timer.Interval/1000+" с",20,130,14,Sub,340);return;
  }
  if(d.Id=="beast"){
   int edge=(int)(Height/scale)-37;
   Line(g,Mix(cfg.Get(0),Ink,13),1,P(18,edge),P(358,edge));
   LabelAt(g,"Проверка заряда мыши",18,edge+8,14,Ink,314,true);
   LabelAt(g,"›",333,edge+1,22,Ink,24,false,true);
  }
  if(cfg.LabelIcon)Symbol(g,d.Kind,Ink,29,31,21);
  LabelAt(g,d.Name,cfg.LabelIcon?49:18,17,18,Ink,devices.Count>1?261:308,true);
  if(devices.Count>1)LabelAt(g,(devices.IndexOf(d)+1)+"/"+devices.Count+" ›",304,20,14,Sub,52,false,true);
  DrawPercent(g,d);
  if(cfg.Tools.Length>0)QuickDraw(g,d);
  if(d.Level<0){LabelAt(g,d.Link+"  ·  Подключено",18,110,15,Sub,340);LabelAt(g,"Устройство не передаёт заряд",18,165,16,Ink,340,true);LabelAt(g,"Если появятся данные о батарее,",18,202,15,Sub,340);LabelAt(g,"Volt отобразит заряд автоматически.",18,226,15,Sub,340);return;}
  History h;if(!logs.TryGetValue(d.Id,out h))return;
  int y=108;
  foreach(char part in cfg.Order){
   if(!cfg.Has(part))continue;
   if(part=='T')LabelAt(g,h.Summary(),18,y,14,Sub,342);
   if(part=='B')DrawMeter(g,d,y);
   if(part=='I')LabelAt(g,(d.Link.StartsWith("2,4")?"Приёмник 2,4 ГГц":d.Link)+d.SignalText+(d.Detail==null?"":"  ·  "+d.Detail),18,y,15,Sub,339);
   if(part=='G'){var st=g.Save();g.TranslateTransform(0,y-198);Graph(g,h,d);g.Restore(st);}
   y+=cfg.Block(part);
  }
 }
 void Graph(Graphics g,History h,Device d){
  PeriodRow(g);
  var now=h.Data.Count==0?updated:h.Data.Last().Time;
  int hours=spans[range],ahead=new[]{12,1,12,24}[range];
  var begin=now.AddHours(-hours);
  double minutes=h.Minutes();
  bool future=cfg.Forecast&&(minutes>0||range==0&&!d.Charging);
  int center=future?(range<=1?188:232):356;
  Func<DateTime,float> X=t=>center+(float)((t-now).TotalHours*(t<=now?(center-20.0)/hours:(356.0-center)/ahead));
  Func<double,float> Y=n=>328-(float)n*.96f;
  if(cfg.Grid)using(var guide=new Pen(Mix(cfg.Get(0),Ink,13),1)){
   for(int i=0;i<5;i++){g.DrawLine(guide,20,232+i*24,356,232+i*24);g.DrawLine(guide,20+84*i,232,20+84*i,328);}
  }
  string title=new[]{"12 часов","1 час","24 часа","7 дней"}[range];
  if(future)title+=minutes>0?"  ·  прогноз на "+ahead+" ч":"  ·  собираем данные";
  if(h.Failed)title="Не удалось сохранить историю";
  if(hover>=0){
   var at=now.AddHours((double)(hover-center)*(hover>center?(double)ahead/(356-center):(double)hours/(center-20)));
   string val="нет данных";
   if(Math.Abs(hover-center)<=2)val=d.Percent;
   else if(hover>center&&minutes>0)val="≈ "+Math.Max(0,Math.Round(d.Level*(1-(at-now).TotalMinutes/minutes)))+"%  (прогноз)";
   else if(hover<center){
    var nearest=h.Data.LastOrDefault(s=>s.Time<=at);
    if(nearest!=null&&(at-nearest.Time).TotalMinutes<=4)val=nearest.Level+"%";
   }
   title=at.ToLocalTime().ToString(range==3?"dd.MM  HH:mm":"HH:mm")+"    "+val;
   Line(g,night?C("77797B"):C("A2A6A7"),1,P(hover,227),P(hover,333));
  }
  LabelAt(g,title,18,198,14,hover>=0?Ink:Sub,343);
  var last=DateTime.MinValue;PointF prev=new PointF();
  using(var p=new Pen(LevelColor(d.Level),cfg.LineSize){StartCap=LineCap.Round,EndCap=LineCap.Round}){
   foreach(var sample in h.Chart(hours,center-20)){
    if(sample.Time<begin||sample.Time>now)continue;
    var pt=new PointF(X(sample.Time),Y(sample.Level));
    p.Color=cfg.Power(sample.Level,sample.Power);
    if((sample.Time-last).TotalMinutes<=Math.Max(4,120.0*hours/(center-20)))g.DrawLine(p,prev,pt);
    else Fill(g,p.Color,pt.X-1.5f,pt.Y-1.5f,3,3,1.5f);
    last=sample.Time;prev=pt;
   }
   if(future&&minutes>0){
    float x=X(now.AddMinutes(Math.Min(ahead*60,minutes))),y=Y(Math.Max(0,d.Level*(1-ahead*60/minutes)));
    var c=LevelColor(d.Level);
    using(var fade=new LinearGradientBrush(new Point(0,230),new Point(0,329),Color.FromArgb(65,c),Color.FromArgb(2,c)))
     g.FillPolygon(fade,new[]{new PointF(center,Y(d.Level)),new PointF(x,y),new PointF(x,329),new PointF(center,329)});
    p.Color=Color.FromArgb(205,c);p.DashStyle=DashStyle.Dash;
    g.DrawLine(p,center,Y(d.Level),x,y);
    Fill(g,c,x-3,y-3,6,6,3);
    if(hover<0){
     int target=(int)Math.Max(0,Math.Round(d.Level*(1-ahead*60/minutes)));
     LabelAt(g,"≈ "+target+"%",269,y<255?y+5:y-23,13,c,87,true,true);
    }
   }
  }
  Fill(g,cfg.Power(d.Level,d.Charging),center-5,Y(d.Level)-5,10,10,5);
  LabelAt(g,new[]{"12 ч назад","1 ч назад","24 ч назад","7 дней назад"}[range],18,338,14,Sub,126);
  if(future)LabelAt(g,"Сейчас",center-27,338,14,Sub,72);
  LabelAt(g,future?"через "+ahead+" ч":"Сейчас",266,338,14,Sub,92,false,true);
 }
 void Preview(){
  devices=Read();updated=DateTime.UtcNow;
  foreach(var d in devices.Where(x=>x.Level>=0)){
   logs[d.Id]=new History(d.Id);logs[d.Id].Add(updated,d.Level,d.Charging);
  }
  using(var bmp=new Bitmap(376,Height))using(var g=Graphics.FromImage(bmp)){Draw(g);bmp.Save("Volt.png");}
  using(var icon=Badge("volt",0,false,false))using(var file=File.Create("Volt.ico"))icon.Save(file);
 }
 [STAThread] static void Main(string[] args){
  SetProcessDPIAware();Application.EnableVisualStyles();
  if(args.Contains("--uninstall")){RemoveInstall();return;} if(args.Contains("--preview")){using(var preview=new Volt(true))preview.Preview();return;}
  bool first;
  using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\VoltTrayShowV4",out first)){
   if(!first){if(args.Contains("--open")||!Look.Windows10&&!cfg.SafeTray)signal.Set();return;}
   using(var f=new Volt(false)){
    var handle=f.Handle;
    var watch=System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,(s,t)=>{if(f.IsHandleCreated&&!f.IsDisposed)f.BeginInvoke((Action)(()=>f.Open("")));},null,-1,false);
    f.BeginInvoke((Action)(()=>{f.CheckVersion(false);f.timer.Start();f.strip.Sync();if(args.Contains("--open"))f.Open("");else f.Poll();}));
    using(var quit=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\VoltTrayQuitV4")){var end=System.Threading.ThreadPool.RegisterWaitForSingleObject(quit,(s,t)=>f.BeginInvoke((Action)f.Stop),null,-1,true);Application.Run();end.Unregister(null);}watch.Unregister(null);
   }
  }
 }
}

























