using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;

public partial class Look {
 public bool SafeTray, SmartScan=true, Alerts=true, SilentPlay=true;
 public int Atmosphere;
 public bool Daylight=true;
 internal Look ForEffect(int effect){
  var preview=(Look)MemberwiseClone();
  preview.Atmosphere=effect;
  return preview;
 }
 public Dictionary<string,string> Accents=new Dictionary<string,string>();
 void ValidateFrost(){
  Atmosphere=Limit(Atmosphere,0,5);
  Accents=(Accents??new Dictionary<string,string>()).Where(x=>x.Key.Length<=256&&Regex.IsMatch(x.Value??"",@"\A[0-9a-fA-F]{6}(-[0-9a-fA-F]{6})?\z")).Take(128).ToDictionary(x=>x.Key,x=>x.Value);
 }
 internal string Personal(Device d){
  string v;return d.Id!=null&&Accents.TryGetValue(d.Id,out v)?v:null;
 }
 internal Color DeviceInk(Device d){
  string v=Personal(d);
  return v==null||d.Charging||d.Level<=Threshold?Power(d.Level,d.Charging):ColorTranslator.FromHtml("#"+v.Substring(0,6));
 }
 internal void AccentTile(Graphics g,Device d,int x,int w,int h){
  string v=Personal(d);if(v==null)return;
  using(var b=new LinearGradientBrush(new Rectangle(x,0,w,h),ColorTranslator.FromHtml("#"+v.Substring(0,6)),ColorTranslator.FromHtml("#"+v.Substring(v.Length-6)),0f))
   g.FillRectangle(b,x+6,h-3,w-12,2);
 }
 internal bool DrawPersonal(Graphics g,Device d,int y,Color rail){
  if(Shape!=6)return false;
  float h=24+Length*.36f,w=BarSize+4,x=22+(332-w)*Align/2,y0=y+(72-h)/2;
  using(var p=Frost.Path(x,y0,w,h,w/2)){
   using(var b=new SolidBrush(rail))g.FillPath(b,p);
   if(d.Level>0){
    float fill=h*d.Level/100f;
    var state=g.Save();g.SetClip(p,CombineMode.Intersect);
    using(var b=MeterBrush(d,new RectangleF(x,y0,w,h),true))g.FillRectangle(b,x,Reverse?y0:y0+h-fill,w,fill);
    g.Restore(state);
   }
  }
  return true;
 }
 internal Brush MeterBrush(Device d,RectangleF rect,bool vertical){
  var c=DeviceInk(d);string v=Personal(d);
  if(v!=null&&v.Length==13&&!d.Charging&&d.Level>Threshold)return new LinearGradientBrush(rect,c,ColorTranslator.FromHtml("#"+v.Substring(7)),vertical?90f:0f);
  if(FxMeter)return Prism.BrushFor(this,rect,255);
  if(Gradient&&Shape!=5)return new LinearGradientBrush(rect,UiColor(4),c,vertical?90f:0f);
  return new SolidBrush(c);
 }
 internal void SkyLight(Graphics g,float w,float h){
  if(Atmosphere==0||SystemInformation.HighContrast)return;
  double t=(uint)Environment.TickCount*.00005*(Speed+10);
  var state=g.Save();
  using(var p=Frost.Path(0,0,w,h,Radius))g.SetClip(p,CombineMode.Intersect);
  if(Atmosphere>=4)Glacier.Ice(g,w,h,Intensity*2,t,Atmosphere==5);
  else if(Atmosphere==2){
   using(var b=new SolidBrush(Color.FromArgb(Math.Min(210,Intensity*2),GlassColor())))
    for(int i=0;i<65;i++){
     float r=1+i%4;
     g.FillEllipse(b,(float)((i*103+10*Math.Sin(t*.4+i)+12)%w),h-(float)((i*71+t*(2+i%3))%h),r,r);
    }
  }else{
   for(int i=0;i<3;i++){
    using(var path=new GraphicsPath()){
     float x=(float)(w*(.5+.42*Math.Sin(t*.16+i*2))),y=(float)(h*(.34+.24*Math.Cos(t*.22+i*4)));
     path.AddEllipse(x-w*.61f,y-h*.38f,w*1.22f,h*.76f);
     using(var b=new PathGradientBrush(path)){
      var color=Atmosphere==1?Prism.Stop(this,i):GlassColor();
      b.CenterColor=Color.FromArgb(Intensity,color);b.SurroundColors=new[]{Color.FromArgb(0,color)};g.FillPath(b,path);
     }
    }
   }
   if(Atmosphere==3)using(var pen=new Pen(Color.FromArgb(90,Color.White),1.3f))
    g.DrawBezier(pen,0,h*.26f,w*.3f,h*(float)(.25+.15*Math.Sin(t*.3)),w*.7f,0,w,h*.19f);
  }
  g.Restore(state);
 }
}
partial class Studio {
 int dragRow=-1;
 int RowAt(MouseEventArgs e){
  int y=(int)(e.Y/zoom)-TopInset,x=(int)(e.X/zoom)-Rail;
  if(x<32||x>349)return -1;
  if(tab==1&&y>=228&&y<444)return (y-228)/54;
  if(tab==-2&&y>=207&&y<207+56*(onBar?a.BarTools:a.Tools).Length)return (y-207)/56;
  return -1;
 }
 static string Reorder(string s,int i,int j){return s.Remove(i,1).Insert(j,s[i].ToString());}
 void EndDrag(){dragRow=-1;Cursor=Cursors.Default;}
 void DragHint(MouseEventArgs e){if(dragRow>=0)Cursor=RowAt(e)>=0?Cursors.SizeNS:Cursors.No;}
 int galleryStart=-100;
 bool HoveringEffect(){return tab==-3&&hover>=galleryStart&&hover<galleryStart+6;}
 void FrostPage(){
  string[] names={"Без эффекта","Северное сияние","Частицы","Стекло","Ледяные кристаллы","Метель"};
  galleryStart=zones.Count;
  int shown=HoveringEffect()?hover-galleryStart:a.Atmosphere;
  Cache(shown);
  for(int j=0;j<6;j++){
   int i=j,x=32+i%2*228,y=127+i/2*114;
   bool selected=a.Atmosphere==i,hot=Zone(x,y,217,105,()=>{a.Atmosphere=i;Changed();});
   Box(x,y,217,105,tile,14);
   var state=g.Save();
   using(var clip=Frost.Path(x+4,y+4,209,71,10))g.SetClip(clip,CombineMode.Intersect);
   g.TranslateTransform(x+4,y+4);
   g.ScaleTransform(209f/280,71f/100);
   if(hot&&!SystemInformation.HighContrast)Glacier.Motion(g,i,previewLook);
   else g.DrawImage(Glacier.Picture(i),0,0,280,100);
   g.Restore(state);
   TextAt(names[i],x+11,y+79,14,hot||selected?accent:bright,true);
   if(selected||hot)Box(x,y,217,105,hot?accent:BlendInk(accent,tile,35),14,true);
   if(selected){
    Box(x+186,y+79,20,20,accent,10);
    using(var pen=new Pen(ButtonInk(accent),2))g.DrawLines(pen,new[]{new Point(x+191,y+89),new Point(x+195,y+93),new Point(x+202,y+85)});
   }
  }
  Box(490,127,430,333,tile,16);
  TextAt(names[shown],505,139,16,accent,true);
  Button(new[]{"Мышь","Наушники","Геймпад","Клавиатура","Вкладыши"}[example]+"  ›",767,134,141,32,()=>{example=(example+1)%5;dirty=true;Invalidate();});
  float k=Math.Min(395f/cardCache.Width,258f/cardCache.Height);
  int w=(int)(cardCache.Width*k),h=(int)(cardCache.Height*k);
  g.DrawImage(cardCache,705-w/2,171+(258-h)/2,w,h);
  TextAt(a.NoCardBase?"Подложка выключена · эффект виден только на фоне":shown==a.Atmosphere?"Пример карточки  ·  Наведи на эффект":"Предпросмотр  ·  Нажми на эффект для выбора",705,435,13,faint,false,true);
  Step("Интенсивность",470,a.Intensity,5,100,5,v=>a.Intensity=v,"%");
  Button("Цвета и градиенты",490,470,210,35,()=>Navigate(-1));
  Button("Настроить стекло",710,470,210,35,()=>Navigate(8));
  Check("Открывать только по клику",32,518,445,a.SafeTray,()=>a.SafeTray=!a.SafeTray);
  Check("Адаптивная проверка батареи",32,570,445,a.SmartScan,()=>a.SmartScan=!a.SmartScan);
  Check("Предупреждать о низком заряде",490,518,430,a.Alerts,()=>a.Alerts=!a.Alerts);
  Check("Тихий режим в игре и на полном экране",490,570,430,a.SilentPlay,()=>a.SilentPlay=!a.SilentPlay);
 }
}

partial class Volt {
 bool stopping,fullscreen,gameBusy,checking;
 string game="",lastError="нет",status="Ожидание";
 int unchanged,scans;
 readonly HashSet<string> warned=new HashSet<string>();
 readonly NotifyIcon warning=new NotifyIcon();
 static readonly string localFile=Path.Combine(Look.Root,"frost-local.json");
 // Hardware consent is never imported from a theme.
 public class Rule {public string Exe,Port,Model;public int Dpi,Rate;}
 public class LocalOptions {
  public bool Signal,Updates=true;
  public string Available="",Notified="";
  public DateTime Checked;
  public List<Rule> Games=new List<Rule>();
 }
 internal static LocalOptions ReadLocal(){
  try{
   var o=new JavaScriptSerializer().Deserialize<LocalOptions>(File.ReadAllText(localFile));
   if(o!=null&&o.Games!=null&&o.Games.All(x=>x!=null&&!string.IsNullOrEmpty(x.Exe)&&!string.IsNullOrEmpty(x.Port)))return o;
  }catch{}
  return new LocalOptions();
 }
 readonly LocalOptions optionsLocal=ReadLocal();
 void SaveLocal(){
  try{
   Directory.CreateDirectory(Look.Root);
   string tmp=localFile+".tmp";File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(optionsLocal));
   if(File.Exists(localFile))File.Replace(tmp,localFile,null);else File.Move(tmp,localFile);
  }catch(Exception ex){TraceFault("Сохранение",ex);MessageBox.Show("Не удалось сохранить настройки Frost.");}
 }
 bool Quiet{get{return cfg.SilentPlay&&(fullscreen||game.Length!=0);}}
 void TraceFault(string source,Exception ex){
  lastError=DateTime.Now.ToString("HH:mm")+"  "+source+" · "+ex.GetType().Name;
 }
 static int IntervalFor(int seconds,bool smart,int count,bool urgent){
  return smart&&!urgent&&count>=3?Math.Min(120,seconds*(count>=8?4:2)):seconds;
 }
 void AdjustInterval(List<Device> next){
  scans++;
  bool same=next.Count==devices.Count&&next.All(x=>devices.Any(y=>x.Id==y.Id&&x.Level==y.Level&&x.Charging==y.Charging));
  unchanged=same?Math.Min(10,unchanged+1):0;
  timer.Interval=IntervalFor(cfg.Seconds,cfg.SmartScan,unchanged,next.Any(d=>d.Charging||d.Level>=0&&d.Level<=cfg.Threshold))*1000;
 }
 internal static bool ShouldWarn(HashSet<string> seen,Device d,int threshold,bool allow){
  if(d.Charging||d.Level>=threshold+3)seen.Remove(d.Id);
  return allow&&!d.Charging&&d.Level>=0&&d.Level<=threshold&&seen.Add(d.Id);
 }
 void Low(Device d){
  if(!ShouldWarn(warned,d,cfg.Threshold,cfg.Alerts&&!Quiet))return;
  try{
   warning.Icon=idle.Icon;warning.Visible=true;
   warning.ShowBalloonTip(7000,"Низкий заряд",d.Name+"  ·  "+d.Percent,ToolTipIcon.Warning);
   alertClock.Stop();alertClock.Start();
  }catch(Exception ex){TraceFault("Уведомление",ex);}
 }
 readonly Timer alertClock=new Timer{Interval=10000};
 void SuiteMenu(){
  Reader.Signals=optionsLocal.Signal;
  var colorsMenu=new ToolStripMenuItem("Цвет устройства");
  colorsMenu.DropDownItems.Add("…");
  colorsMenu.DropDownOpening+=delegate{
   colorsMenu.DropDownItems.Clear();
   if(devices.Count==0)colorsMenu.DropDownItems.Add("Нет устройств").Enabled=false;
   foreach(var item in devices){
    Device d=item;
    var m=new ToolStripMenuItem(d.Name.Replace("&","&&"));
    m.DropDownItems.Add("Один цвет…",null,delegate{PickAccent(d,false);});
    m.DropDownItems.Add("Градиент из двух цветов…",null,delegate{PickAccent(d,true);});
    m.DropDownItems.Add("Вернуть цвета темы",null,delegate{cfg.Accents.Remove(d.Id);SaveOptions();PaintCard();});
    colorsMenu.DropDownItems.Add(m);
   }
  };
  menu.Items.Add(colorsMenu);
  var frost=new ToolStripMenuItem("Frost  ·  устройства и игры");
  frost.DropDownItems.Add(Toggle("Режим совместимости",cfg.SafeTray,on=>{cfg.SafeTray=on;flyby=!on&&cfg.CardHover;if(on&&floating)Hide();}));
  frost.DropDownItems.Add(Toggle("Тихий режим в играх",cfg.SilentPlay,on=>cfg.SilentPlay=on));
  frost.DropDownItems.Add(Toggle("Уведомления о заряде",cfg.Alerts,on=>cfg.Alerts=on));
  frost.DropDownItems.Add(Toggle("Адаптивный опрос",cfg.SmartScan,on=>{cfg.SmartScan=on;unchanged=0;timer.Interval=cfg.Seconds*1000;}));
  var ble=new ToolStripMenuItem("Измерять сигнал BLE"){CheckOnClick=true,Checked=optionsLocal.Signal};
  signalItem=ble;ble.Click+=delegate{Reader.Signals=optionsLocal.Signal=ble.Checked;SaveLocal();rescan=true;};
  frost.DropDownItems.Add(ble);
  string skipFile=Path.Combine(Look.Root,"skip-g435");
  var skip=new ToolStripMenuItem("Не опрашивать USB-приёмники G435"){Checked=File.Exists(skipFile)};
  skipItem=skip;skip.Click+=delegate{
   try{
    Directory.CreateDirectory(Look.Root);
    if(File.Exists(skipFile))File.Delete(skipFile);else File.WriteAllText(skipFile,"1");
    skip.Checked=File.Exists(skipFile);rescan=true;
   }catch(Exception ex){TraceFault("G435",ex);MessageBox.Show(ex.Message,"Volt");}
  };
  frost.DropDownItems.Add(skip);
  frost.DropDownItems.Add("Запомнить текущие DPI и Гц для игры…",null,delegate{strip.SaveRule();});
  var rules=new ToolStripMenuItem("Удалить профиль игры");
  rules.DropDownItems.Add("…");
  rules.DropDownOpening+=delegate{
   rules.DropDownItems.Clear();
   foreach(var item in optionsLocal.Games){
    var rule=item;
    rules.DropDownItems.Add(Path.GetFileName(rule.Exe)+" · "+rule.Model+" · "+rule.Dpi+" DPI / "+rule.Rate+" Гц",null,delegate{optionsLocal.Games.Remove(rule);SaveLocal();});
   }
   if(rules.DropDownItems.Count==0)rules.DropDownItems.Add("Нет профилей").Enabled=false;
  };
  frost.DropDownItems.Add(rules);
  frost.DropDownItems.Add("Совместимость и диагностика",null,delegate{Diagnostics();});
  menu.Items.Add(frost);
  var update=new ToolStripMenuItem("Обновления Volt");
  var daily=new ToolStripMenuItem("Автопроверка раз в сутки"){CheckOnClick=true,Checked=optionsLocal.Updates};
  dailyItem=daily;daily.Click+=delegate{optionsLocal.Updates=daily.Checked;SaveLocal();if(daily.Checked)CheckVersion(true);};
  update.DropDownItems.Add(daily);
  update.DropDownItems.Add("Проверить GitHub сейчас…",null,delegate{CheckVersion(true);});
  update.DropDownItems.Add("Откатить версию…",null,delegate{Rollback();});
  menu.Items.Add(update);
 }
 void PickAccent(Device d,bool gradient){
  using(var picker=new ColorDialog{FullOpen=true,Color=cfg.DeviceInk(d)}){
   if(picker.ShowDialog()!=DialogResult.OK)return;
   string v=(picker.Color.ToArgb()&0xffffff).ToString("X6");
   if(gradient){
    picker.Color=cfg.GlassColor();
    if(picker.ShowDialog()!=DialogResult.OK)return;
    v+="-"+(picker.Color.ToArgb()&0xffffff).ToString("X6");
   }
   cfg.Accents[d.Id]=v;SaveOptions();PaintCard();
  }
 }
 void Diagnostics(){
  string info="Volt 8.5 Frost   ·   "+(Look.Windows10?"Windows 10":"Windows")+"   ·   "+(Environment.Is64BitOperatingSystem?"x64":"x86")+
   "\r\nПроверок за сеанс: "+scans+"   ·   интервал "+timer.Interval/1000+" с   ·   память "+Environment.WorkingSet/1048576+" МБ"+
   "\r\nРежим совместимости: "+(cfg.SafeTray?"да":"нет")+"   ·   тихий режим: "+(Quiet?"активен":"неактивен")+
   "\r\nМодуль устройств: "+(Reader.HubStatus??"ожидание")+"   ·   последняя ошибка: "+lastError+
   "\r\nПрофили: "+status+"\r\n\r\n";
  foreach(var d in devices){
   History h;
   info+=d.Name+"   ·   "+d.Link+"   ·   "+d.Percent+d.SignalText+"\r\n"+
    (Reader.WlControls(d)?"WLmouse · DPI и Гц после чтения профиля":Reader.Capable(d.Source)?"Доступны уровни DPI":"Только показания")+
    (misses.ContainsKey(d.Id)?"   ·   пропуск ответа":"")+"\r\n"+
    (logs.TryGetValue(d.Id,out h)?h.Summary()+(h.Failed?" · ошибка истории":""):"")+"\r\n\r\n";
  }
  info+="База возможностей\r\nWLmouse: "+Reader.WlModels()+"\r\nLogitech, Razer: DPI при наличии уровней.\r\nBluetooth, HID, XInput: показания зависят от модели и подключения.\r\nBLE: дБм видны только при совпадении адреса.";
  using(var dialog=new Form{Text="Volt  /  Диагностика",Size=new Size(674,475),StartPosition=FormStartPosition.CenterScreen,ShowIcon=false}){
   var box=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,BackColor=Color.FromArgb(12,16,22),ForeColor=Color.AliceBlue,Font=new Font("Segoe UI",11),Text=info};
   dialog.Controls.Add(box);box.Select(0,0);dialog.ShowDialog();
  }
 }

 sealed partial class Strip {
  public void SaveRule(){
   var mouse=currentGear;var s=liveState;
   if(mouse==null||s==null||mouse.Path==null||s.Rate<=0||reading||writingProfile){
    MessageBox.Show("Включите виджет DPI, выберите совместимую WLmouse и дождитесь чтения DPI и Гц.","Volt");return;
   }
   using(var choose=new OpenFileDialog{Filter="Игра (*.exe)|*.exe",Title="Выберите файл самой игры"}){
    if(choose.ShowDialog()!=DialogResult.OK)return;
    var rule=new Rule{Exe=choose.FileName,Model=mouse.Name,Port=mouse.Path,Dpi=s.Dpi[s.Active*2],Rate=s.Rate};
    if(MessageBox.Show("При переходе в "+Path.GetFileName(rule.Exe)+" автоматически записывать в "+rule.Model+" "+rule.Dpi+" DPI и "+rule.Rate+" Гц? При выходе из окна Volt попробует вернуть прежние значения. Закройте другие редакторы мыши.","Volt",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
    host.optionsLocal.Games.RemoveAll(x=>string.Equals(x.Exe,rule.Exe,StringComparison.OrdinalIgnoreCase));
    host.optionsLocal.Games.Add(rule);host.SaveLocal();
   }
  }
  public bool Locked(){return reading||writingProfile||MenuOpen;}
  public bool Full(){
   IntPtr h=GetForegroundWindow();return CoversScreen(h,FindWindow("Shell_TrayWnd",null),Screen.FromHandle(h).Bounds);
  }
  [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
  public string ActiveApp(){
   try{
    int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
    using(var p=Process.GetProcessById(pid))return p.MainModule.FileName;
   }catch{return "";}
  }
 }
 static bool Conflict(){
  foreach(string name in new[]{"lghub","lghub_agent","Razer Synapse","RazerAppEngine","WLMouse","VoltStudio"}){
   var running=Process.GetProcessesByName(name);
   foreach(var p in running)p.Dispose();
   if(running.Length!=0)return true;
  }
  return false;
 }
 static HardwareState Target(HardwareState s,Rule r,int limit){
  var next=s.Copy();
  int i=Enumerable.Range(0,s.Dpi.Length/2).FirstOrDefault(k=>s.Dpi[2*k]==r.Dpi&&s.Dpi[2*k+1]==r.Dpi);
  if(s.Dpi[2*i]!=r.Dpi||s.Dpi[2*i+1]!=r.Dpi||r.Dpi<1||!Reader.Rates.Contains(r.Rate)||r.Rate>limit)throw new InvalidDataException();
  next.Active=i;next.Rate=r.Rate;return next;
 }
 Gear savedMouse;
 HardwareState savedState,gameState;
 Rule activeRule;
 DateTime nextGame;
 int stableTicks;
 string pending="";
 void GameTick(){
  if(stopping||gameBusy||DateTime.UtcNow<nextGame)return;
  nextGame=DateTime.UtcNow.AddSeconds(1);
  fullscreen=cfg.SilentPlay&&strip.Full();if(Quiet&&floating)Hide();
  NotifyRelease();
  if(optionsLocal.Updates&&!checking&&!Quiet&&DateTime.UtcNow-optionsLocal.Checked>TimeSpan.FromDays(1))CheckVersion(false);
  if(optionsLocal.Games.Count==0&&activeRule==null){game="";return;}
  string path=strip.ActiveApp();
  if(path=="")return;
  Rule rule=optionsLocal.Games.FirstOrDefault(x=>string.Equals(x.Exe,path,StringComparison.OrdinalIgnoreCase));
  game=rule==null?"":rule.Exe;
  if(pending!=game){pending=game;stableTicks=0;return;}
  stableTicks=Math.Min(2,stableTicks+1);
  if(stableTicks<2||rule==activeRule||busy||strip.Locked())return;
  ChangeGame(rule);
 }
 void RestoreMouse(){
  if(savedMouse==null)return;
  if(Conflict())throw new InvalidOperationException();
  var before=Reader.Configure(savedMouse,null,null);
  if(before.Matches(gameState)&&!Reader.Configure(savedMouse,before,savedState).Matches(savedState))throw new IOException();
  savedMouse=null;
 }
 async void ChangeGame(Rule rule){
  gameBusy=true;
  try{
   var snapshot=devices.ToList();
   await Task.Run(()=>{
    if(Conflict())throw new InvalidOperationException("Закройте другие редакторы");
    RestoreMouse();
    if(rule==null)return;
    var mouse=Reader.MatchedGears(snapshot).SingleOrDefault(g=>g.Path==rule.Port&&g.Name==rule.Model);
    if(mouse==null)throw new IOException();
    var s=Reader.Configure(mouse,null,null);
    var target=Target(s,rule,mouse.MaxRate);
    if(!s.Matches(target)){
     if(stopping||Conflict()||!string.Equals(strip.ActiveApp(),rule.Exe,StringComparison.OrdinalIgnoreCase))throw new IOException();
     var actual=Reader.Configure(mouse,s,target);
     if(!actual.Matches(target))throw new IOException();
     savedMouse=mouse;savedState=s;gameState=target;
    }
   });
   activeRule=rule;status=rule==null?"Игра не активна":"Применён "+Path.GetFileName(rule.Exe);
  }catch(Exception ex){
   TraceFault("Игры",ex);status="Профиль пропущен. Проверьте мышь и закройте другие редакторы.";
   nextGame=DateTime.UtcNow.AddSeconds(15);
   if(savedMouse==null)activeRule=rule; // Do not retry writes until focus changes.
  }finally{gameBusy=false;}
 }
 internal static void CheckFrost(){
  var a=Look.Parse("{\"Shape\":6,\"Accents\":{\"a\":\"ABCDEF-FFFFFF\",\"b\":\"?\"}}");
  if(a.Accents.Count!=1||a.Block('B')!=74||IntervalFor(60,true,9,false)!=120||IntervalFor(10,true,9,true)!=10)throw new Exception("Frost config");
  if(!Newer("8.5.1")||Newer("8.5.0")||Newer("8.1.0")||Newer("dev")||Newer(null))throw new Exception("Update policy");
  var seen=new HashSet<string>();var d=new Device{Id="a",Level=10};
  if(ShouldWarn(seen,d,15,false)||!ShouldWarn(seen,d,15,true)||ShouldWarn(seen,d,15,true))throw new Exception("Alert policy");
  d.Charging=true;if(ShouldWarn(seen,d,15,true)||seen.Count!=0)throw new Exception("Reset");
  var s=new HardwareState{Rate=125,Dpi=new[]{400,400,800,800}};
  var r=new Rule{Rate=500,Dpi=800};
  var next=Target(s,r,1000);
  if(next.Active!=1||s.Active!=0||Reader.Plan(s,next,1000).Count!=2)throw new Exception("Profile");
  try{Target(s,r,125);throw new Exception("Rate cap");}catch(InvalidDataException){}
  var h=new History(null);
  for(int i=0;i<7;i++)h.Add(DateTime.UtcNow.AddMinutes(i*10-60),85-i,false);
  if(!h.Summary().Contains("%/ч"))throw new Exception("Drain");
  var history=new History(null);var now=DateTime.UtcNow;
  for(int j=0;j<1000;j++)history.Add(now.AddMinutes(j-1000),j==321?3:75,false);
  var chart=history.Chart(168,212);
  if(chart.Count>852||chart.Min(z=>z.Level)!=3||chart.Last()!=history.Data.Last()||chart!=history.Chart(168,212))throw new Exception("Weekly chart");
  var signal=new Device{Rssi=-67};
  if(!signal.SignalText.Contains("-67")||new Device().SignalText!="")throw new Exception("Signal");
  var options=new JavaScriptSerializer().Deserialize<LocalOptions>("{\"Games\":[]}");
  if(!options.Updates||options.Signal||options.Games.Count!=0)throw new Exception("Optional services");
  if(ValidCommit("main")||!ValidCommit(previous))throw new Exception("Update selection");
  for(int i=0;i<6;i++){a.Atmosphere=i;using(var b=Example(a,"mouse",51,false))if(b.Width<300)throw new Exception("Render");}
 }
}
partial class Reader {
 public static string WlModels(){return string.Join(", ",wlNames.Values.Distinct());}
}

// Shared vector artwork for the effect picker and live overlays.
static class Glacier {
 static Color C(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
 static void Face(Graphics g,Color c,params float[] xy){
  var pts=new PointF[xy.Length/2];
  for(int j=0;j<pts.Length;j++)pts[j]=new PointF(xy[j*2],xy[j*2+1]);
  using(var b=new SolidBrush(c))g.FillPolygon(b,pts);
 }
 static void Star(Graphics g,float x,float y,float r,int alpha,bool snow){
  var st=g.Save();g.TranslateTransform(x,y);
  using(var pen=new Pen(Color.FromArgb(alpha,Color.White),snow?1.4f:1)){
   for(int j=0;j<(snow?6:4);j++){
    g.DrawLine(pen,0,0,r,0);
    if(snow)g.DrawLines(pen,new[]{new PointF(.76f*r,-.23f*r),new PointF(.53f*r,0),new PointF(.76f*r,.23f*r)});
    g.RotateTransform(snow?60:90);
   }
  }
  g.Restore(st);
 }
 public static void Ice(Graphics g,float w,float h,int alpha,double t,bool snow){
  var st=g.Save();g.TranslateTransform(0,h);g.ScaleTransform(w/280f,-Math.Min(h/100f,w/340f));
  for(int j=0;j<19;j++){
   float x=j*16-4,r=12+j%4*3,y=(29+j*31%53)*(.28f+.75f*Math.Abs(x-140)/140),u=x+(j%3-1)*12;
   Face(g,Color.FromArgb(alpha,C(0x3497ee)),x-r,-5,u,y,x+r,-5);
   Face(g,Color.FromArgb(alpha,C(0xbefaff)),u,y,x+2,-5,x+r,-5);
   Face(g,Color.FromArgb(alpha,C(0xefffff)),u,y,x+2,-5,x-r*.42f,y*.35f);
   Face(g,Color.FromArgb(alpha,C(0x62dcef)),x-r,-5,x+6,y*.36f,x+r,-5);
   Star(g,u,y,(float)(3+3*Math.Sin(t+j)),Math.Min(255,alpha*2),false);
  }
  g.Restore(st);
  if(snow)for(int j=0;j<23;j++){
   float x=(float)((j*131+18+13*Math.Sin(t*.32+j))%w),y=(float)((j*37+t*(2+j%3))%(h+36))-18;
   Star(g,x,y,4+j%5*2,Math.Min(255,alpha*2),true);
  }
 }
 public static void Motion(Graphics g,int id,Look look){
  double t=(uint)Environment.TickCount*.001;
  float pan=(float)Math.Sin(t*1.6);
  g.DrawImage(Picture(id),-10+8*pan,-4,300,108);
  look.SkyLight(g,280,100);
  if(id==2||id==3){
   for(int i=0;i<13;i++){
    float r=id==2?2+i%4:8+i%4*4;
    float x=(float)(i*83%280+10*Math.Sin(t+i)),y=124-(float)((i*43+t*(16+i%6*4))%150);
    using(var pen=new Pen(Color.FromArgb(190,Color.White),1.2f))g.DrawEllipse(pen,x-r,y-r,r*2,r*2);
    Star(g,x-r*.6f,y-r*.6f,3,200,false);
   }
  }else if(id==1){
   for(int j=0;j<280;j++){
    float y=(float)(49+17*Math.Sin(j*.031+t*2)+7*Math.Cos(j*.06-t));
    using(var b=new LinearGradientBrush(new PointF(j,y-47),new PointF(j,y+1),Color.Transparent,Color.FromArgb(174,Color.Aquamarine)))
     g.FillRectangle(b,j,y-46,1,46);
   }
  }else if(id>=4){
   for(int j=0;j<11;j++)Star(g,j*27,71+j*53%27,(float)(5+5*Math.Sin(t*4+j)),245,false);
  }
 }
 static readonly Bitmap[] pictures=new Bitmap[6];
 public static Bitmap Picture(int id){
  if(pictures[id]!=null)return pictures[id];
  var pic=new Bitmap(560,200);
  using(var g=Graphics.FromImage(pic)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(2,2);
   var top=new[]{0x62bcf9,0x24307d,0x8650de,0x188ddd,0x2563da,0x447cc9};
   var low=new[]{0xfff1d1,0x65efdf,0xffb49e,0xb6fff9,0x89efff,0xe9fcff};
   using(var b=new LinearGradientBrush(new Rectangle(0,0,280,101),C(top[id]),C(low[id]),90f))g.FillRectangle(b,0,0,280,100);
   var rnd=new Random(56);
   if(id==0)g.FillEllipse(Brushes.Ivory,185,18,33,33);
   if(id==1)for(int j=0;j<280;j++){
    float y=(float)(50+15*Math.Sin(j*.027)-j*.1);
    using(var b=new LinearGradientBrush(new PointF(j,y-47),new PointF(j,y+1),Color.Transparent,j<165?C(0x49ffda):C(0xeab4ff)))
     g.FillRectangle(b,j,y-46,1,46);
   }
   if(id==2||id==3)for(int j=0;j<(id==2?44:9);j++){
    int x=rnd.Next(280),y=rnd.Next(92),r=id==2?rnd.Next(2,16):rnd.Next(14,48);
    var rect=new Rectangle(x-r,y-r,r*2,r*2);
    using(var b=new LinearGradientBrush(rect,Color.FromArgb(8,Color.White),Color.FromArgb(154,Color.White),52f))g.FillEllipse(b,rect);
    if(id==3){g.DrawEllipse(Pens.LightCyan,rect);g.DrawArc(Pens.White,x-r+4,y-r+4,2*r-8,2*r-8,202,48);}
   }
   if(id!=3)for(int j=0;j<7;j++){
    float x=j*52-18,y=31+rnd.Next(37);
    Face(g,C(id==1?0x25538b:0x619cdb),x-74,93,x,y,x+71,93);
    Face(g,C(id==1?0x323d78:0x407cca),x,y,x+71,93,x+14,93);
    Face(g,C(0xeafaff),x-32,y+(93-y)*32/74,x,y,x+21,y+(93-y)*21/71,x+3,y+8,x-4,y+17,x-6,y+11);
   }
   if(id!=3)for(int j=0;j<2;j++){
    var c=C(id==0?(j==0?0x4398b4:0x13668b):(j==0?0x3965a6:0x183e79));
    for(int x=0;x<=285;x+=5){
     float y=(float)(72+14*j+9*Math.Sin(x*.024+j*3));
     Face(g,c,x-5,102,x,y,x+8,102);
     Face(g,c,x-5,y+5,x,y-rnd.Next(3,19),x+6,y+5);
    }
   }
   if(id==1||id==2)for(int i=0;i<38;i++)Star(g,rnd.Next(280),rnd.Next(74),rnd.Next(1,5),230,false);
   if(id>=4)Ice(g,280,100,id==4?255:125,1,id==5);
  }
  return pictures[id]=pic;
 }
}
