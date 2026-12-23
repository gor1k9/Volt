using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Collections.Generic;
public partial class Look {
 public List<string> Excluded=new List<string>();
 public static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VoltTray");
 public static readonly string FileName=Path.Combine(Root,"interface.json");
 public static readonly string[] Palettes={"0A0B0D F3F6FB 55DE99 FFC052 FF697C 79C5FF","FAFBFA 16191E 008445 A96600 C92946 116ABB","141228 F5EFFF B7A1FF F8CC72 FF7696 72D8FF","0B1C26 E4F8FF 40D7D1 F6C96D FF7469 64ABFF"};
 public string[] Paint=Palettes[0].Split(' ');
 public bool Rings,Links,Usb,Colors=true,Hover=true,Stamp=true,AutoText=true;
 // Old profiles contain Hover=true even when the user never opted in.
 public bool HoverWin10=false;
 internal static readonly bool Windows10=DetectWindows10();
 static bool DetectWindows10(){
  try{
   int build;
   return int.TryParse(Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuildNumber","")),out build)&&build>=10240&&build<22000;
  }catch{return false;}
 }
 internal bool UseHover(bool win10){return win10?HoverWin10:Hover;}
 internal bool CardHover{
  get{return UseHover(Windows10);}
  set{if(Windows10)HoverWin10=value;else Hover=value;}
 }
 public bool Glass=true,PanelGroup=true,NoCardBase,NoWidgetBase;
 public string Ice="8BCBFF";
 public int Material=3,EditorClear=45,CardClear=45,WidgetClear=70,TileClear=55,Sheen=26,Rim=32,Round=13,Glow=50;
 public Color GlassColor(){return ColorTranslator.FromHtml("#"+Ice);}
 public int Backdrop(){return Glass?Material:1;}
 public int Radius=16,NumberSize=42,BarSize=8,LineSize=2,Gap=0,Delay=350,Seconds=10,Grace=1,Alpha=100;
 public bool Segments,Grid,AccentNumber,Border=true,Strong,ShowPercent=true,LabelIcon=true,HideFull=true,SortLow,Separators;
 public int Zoom=100,Offset,Period,Threshold=15;
 public string Order="TBIG",Hidden="",Disabled="";
 public static Look Parse(string data){
   var a=new JavaScriptSerializer().Deserialize<Look>(data);
   if(a.Paint.Length!=6||a.Paint.Any(x=>!System.Text.RegularExpressions.Regex.IsMatch(x,"^[0-9a-fA-F]{6}$"))||a.Order.Length!=4||!"TBIG".All(x=>a.Order.Contains(x))||a.Hidden==null||a.Disabled==null)throw new FormatException();
   a.ValidateFrost();a.ValidateDesign();a.CheckEffects();if(a.Excluded==null)a.Excluded=new List<string>();
   a.Material=Limit(a.Material,2,3);
   if(a.Ice==null||!System.Text.RegularExpressions.Regex.IsMatch(a.Ice,"^[0-9a-fA-F]{6}$"))a.Ice="8BCBFF";
   a.EditorClear=Limit(a.EditorClear,0,90);a.CardClear=Limit(a.CardClear,0,90);a.WidgetClear=Limit(a.WidgetClear,0,100);a.TileClear=Limit(a.TileClear,0,100);
   a.Sheen=Limit(a.Sheen,0,100);a.Rim=Limit(a.Rim,0,100);a.Round=Limit(a.Round,2,18);a.Glow=Limit(a.Glow,0,110);
   a.Radius=Limit(a.Radius,2,30);a.NumberSize=Limit(a.NumberSize,30,50);a.BarSize=Limit(a.BarSize,4,16);
   a.LineSize=Limit(a.LineSize,1,5);a.Gap=Limit(a.Gap,0,24);a.Delay=Limit(a.Delay,100,1500);
   a.Seconds=Limit(a.Seconds,5,120);a.Grace=Limit(a.Grace,0,3);a.Alpha=Limit(a.Alpha,50,100);
   a.Period=Limit(a.Period,0,3);a.Zoom=Limit(a.Zoom,80,115);a.Threshold=Limit(a.Threshold,5,35);a.Offset=Limit(a.Offset,0,160);
   if(!a.ShowPercent)a.Rings=true;
   return a;
 }
 static int Limit(int n,int min,int max){return Math.Max(min,Math.Min(max,n));}
 public static Look Load(){
  try{
   if(File.Exists(FileName))return Parse(File.ReadAllText(FileName));
   var t=new Look();
   if(!File.Exists(Path.Combine(Root,"dark")))t.Paint=Palettes[1].Split(' ');
   string old=Path.Combine(Root,"style.txt");
   if(File.Exists(old)){var s=File.ReadAllText(old);t.Rings=s.Contains("R");t.Links=s.Contains("L");t.Hover=s.Contains("H");t.Colors=s.Contains("C");t.Usb=s.Contains("U");}
   return t;
  }catch{return new Look();}
 }
 public void Save(){
  Directory.CreateDirectory(Root);string tmp=FileName+"."+Guid.NewGuid()+".tmp";
  File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this));
  if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);
 }
 public Color Get(int i){return ColorTranslator.FromHtml("#"+Paint[i]);}
 public bool Has(char k){return !Hidden.Contains(k);}
 public bool Allows(string k){return !Disabled.Split(',').Contains(k);}
 public int Block(char k){return !Has(k)?0:k=='G'?(PeriodButtons?210:176):k=='B'?(Shape>=5?74:26):31;}
 public int Height(){return 118+Order.Sum(k=>Block(k));}
 public int GraphShift(){return 108+Order.TakeWhile(k=>k!='G').Sum(k=>Block(k))-198;}
 public Color Power(int n,bool charging){return Get(charging?5:n<=Threshold?4:n<=Threshold*2?3:2);}
}
partial class Volt{
 static Look cfg=Look.Load();
 DateTime applied;
 void Assign(Look a){
  timer.Interval=a.Seconds*1000;cfg=a;night=a.Get(0).GetBrightness()<.5;range=a.Period;
  rings=a.Rings;links=a.Links;showUsb=a.Usb;flyby=a.CardHover&&!a.SafeTray;colors=a.Colors;
  snowClock.Enabled=a.AnimateCard()&&Visible;FitCard();PaintCard();
 }

 void FitCard(){
  int height=Current()==null?184:Current().Level<0?270:cfg.Height();
  height+=ToolsFor(Current()).Length*42;
  if(Current()!=null&&Current().Id=="beast")height+=37;
  int h=(int)Math.Ceiling(height*scale);
  if(h==Height)return;
  int bottom=Bottom;
  ClientSize=new Size((int)Math.Ceiling(376*scale),h);

  if(Visible){var area=Screen.FromControl(this).WorkingArea;Top=Math.Max(area.Top,Math.Min(bottom,area.Bottom)-Height);}
 }
 void Reload(){
  if(menu.Visible)return;
  var stamp=File.GetLastWriteTimeUtc(Look.FileName);
  if(applied==stamp)return;
  applied=stamp;Assign(Look.Load());
  if(cfg.BarTools.IndexOfAny(new[]{'D','H'})>=0)rescan=true;
  var old=menu;SetupMenu();idle.ContextMenuStrip=menu;old.Dispose();strip.Sync();strip.RefreshStyle();
 }
 void Persist(){
  cfg.Colors=colors;cfg.Rings=rings;cfg.Links=links;cfg.Usb=showUsb;if(!cfg.SafeTray)cfg.CardHover=flyby;cfg.Period=range;
  try{cfg.Save();}catch(Exception e){MessageBox.Show(e.Message,"Volt");}
 }
 static int WidgetWidth(){return ((cfg.ShowPercent?(rings?98:87):40)+(links?18:0)+cfg.Gap)*cfg.Zoom/100;}
 static Color Mix(Color a,Color b,int amount){
  return Color.FromArgb((a.R*(100-amount)+b.R*amount)/100,(a.G*(100-amount)+b.G*amount)/100,(a.B*(100-amount)+b.B*amount)/100);
 }
 public static Bitmap Example(Look a,string kind,int level,bool charging){
  using(var v=MakeExample(a,kind,level,charging))return v.ExampleBitmap();
 }
 public static Volt MakeExample(Look a,string kind,int level,bool charging){
  var v=new Volt(true);
   v.updated=DateTime.UtcNow;
   var d=new Device{Id="sample",Name=SampleName(kind),Kind=kind,Level=level,Online=true,Link=kind=="mouse"?"2,4 ГГц":"Bluetooth",Charging=charging};
   v.devices.Add(d);v.Assign(a);
   var hist=v.logs[d.Id]=new History(null);
   for(int i=720;i>=0;i--)hist.Add(DateTime.UtcNow.AddMinutes(-i),Math.Max(0,Math.Min(100,level+(charging?-1:1)*(i/24+i/90))),charging);
   return v;
 }
 public Bitmap ExampleBitmap(){
  var b=new Bitmap(376,Height);RepaintExample(b);return b;
 }
 public void RepaintExample(Bitmap b){
  using(var g=Graphics.FromImage(b)){g.Clear(Color.Transparent);Draw(g);}
 }
 public static string SampleName(string k){
  switch(k){case "mouse":return "WLmouse Beast MAX";case "pad":return "DualSense";case "audio":return "HyperX Cloud";case "keyboard":return "Беспроводная клавиатура";case "buds":return "Galaxy Buds";default:return "Устройство";}
 }
 public static Bitmap SampleBar(Look a){
  cfg=a;rings=a.Rings;colors=a.Colors;links=a.Links;
  var l=new List<Device>{new Device{Kind="mouse",Level=73,Link="2,4"},new Device{Kind="audio",Level=28,Link="Bluetooth"},new Device{Kind="pad",Level=9,Link="USB"}};
  l=l.Where(d=>a.Allows(d.Kind)).ToList();
  if(a.SortLow)l=l.OrderBy(d=>d.Level).ToList();if(l.Count==0)return null;
  return Strip.PreviewBar(l);
 }
 public static bool IsLight(){return Light();}
}













