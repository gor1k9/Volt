using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
public partial class Look{
 public bool Forecast=true,FxCard,FxStudio,FxBar,FxMeter;
 public int Motion,Speed=45,Intensity=42;
 public string[] Stops={"60EBD0","5B96FF","BC82FF"};
 public string Tools="";
 public bool Moving(){return Motion>0&&(FxCard||FxMeter||FxBar||FxStudio);}
 public bool AnimateCard(){return Atmosphere!=0||Winter||Motion>0&&(FxMeter||FxCard&&!NoCardBase);}
 public void CheckEffects(){
  Speed=Limit(Speed,5,100);Intensity=Limit(Intensity,5,100);Motion=Limit(Motion,0,3);
  if(Stops==null||Stops.Length!=3||Stops.Any(x=>x==null||!System.Text.RegularExpressions.Regex.IsMatch(x,"^[0-9A-Fa-f]{6}$")))Stops=new Look().Stops;
  BarTools=new string((BarTools??"").Where(x=>"DHMVS".Contains(x)).Distinct().ToArray());
  Tools=new string((Tools??"").Where(x=>"DHMVS".Contains(x)).Distinct().ToArray());
 }
}
static class Prism{
 static readonly System.Diagnostics.Stopwatch time=System.Diagnostics.Stopwatch.StartNew();
 public static Color Stop(Look a,int i){return ColorTranslator.FromHtml("#"+a.Stops[i]);}
 public static LinearGradientBrush BrushFor(Look a,RectangleF rect,int alpha){
  double t=time.Elapsed.TotalSeconds*(.25+a.Speed*.022);
  float angle=a.Motion==3?(float)(25+24*Math.Sin(t)):12;
  var b=new LinearGradientBrush(rect,Color.White,Color.Black,angle);
  const int count=25;var blend=new ColorBlend(count);
  var colors=new[]{Stop(a,0),Stop(a,1),Stop(a,2)};
  for(int j=0;j<count;j++){
   float pos=j/(float)(count-1);double phase=pos*2;
   if(a.Motion==1)phase=(1-Math.Cos(pos*4.2-t))*1.0;
   if(a.Motion==3)phase=(1-Math.Cos(pos*5.7+t))*1.0;
   int k=Math.Min(1,(int)phase);double f=phase-k;
   var l=colors[k];var r=colors[k+1];
   double shine=a.Motion==2?.74*Math.Exp(-Math.Pow((pos-(t*.27%1.6-.3))/.105,2)):0;
   Func<int,int,int> mix=(m,n)=>(int)Math.Min(255,(m+(n-m)*f)*(1-shine)+255*shine);
   blend.Colors[j]=Color.FromArgb(alpha,mix(l.R,r.R),mix(l.G,r.G),mix(l.B,r.B));
   blend.Positions[j]=pos;
  }
  b.InterpolationColors=blend;return b;
 }
 public static void Wash(Graphics g,Look a,GraphicsPath p,int alpha){
  if(SystemInformation.HighContrast)return;
  using(var b=BrushFor(a,p.GetBounds(),alpha))g.FillPath(b,p);
 }
}
partial class Studio{
 void FxPage(){
  TextAt("Эффекты",32,155,21,bright,true);
  Button("К стилю",332,148,118,36,()=>{tab=4;Invalidate();});
  Choice(new[]{"Градиент","Волна","Блик","Сияние"},201,a.Motion,i=>{a.Motion=i;if(!(a.FxCard||a.FxMeter||a.FxStudio||a.FxBar)){a.FxMeter=true;a.FxCard=!a.NoCardBase;}});
  using(var p=Frost.Path(32,251,418,34,10))Prism.Wash(g,a,p,255);
  for(int j=0;j<3;j++){
   int i=j,x=32+j*142;
   bool hot=Zone(x,295,134,37,()=>{using(var dlg=new ColorDialog{FullOpen=true,Color=Prism.Stop(a,i)})if(dlg.ShowDialog(this)==DialogResult.OK){a.Stops[i]=(dlg.Color.ToArgb()&0xffffff).ToString("X6");Changed();}});
   Box(x,295,134,37,hot?Hex("272B32"):tile);Box(x+11,304,19,19,Prism.Stop(a,i),7);
   TextAt("#"+a.Stops[i],x+41,303,14,bright,true);
  }
  Check("Индикатор",32,351,204,a.FxMeter,()=>{a.FxMeter=!a.FxMeter;if(a.FxMeter)a.Gradient=false;});
  Check("Фон карточки",246,351,204,a.FxCard,()=>{a.FxCard=!a.FxCard;if(a.FxCard)a.NoCardBase=false;});
  Check("Панель задач",32,403,204,a.FxBar,()=>{a.FxBar=!a.FxBar;if(a.FxBar)a.NoWidgetBase=false;});
  Check("Фон редактора",246,403,204,a.FxStudio,()=>a.FxStudio=!a.FxStudio);
  Step("Насыщенность фона",462,a.Intensity,5,100,5,v=>a.Intensity=v,"%");
  if(a.Motion!=0)Step("Скорость переливания",511,a.Speed,5,100,5,v=>a.Speed=v,"%");
  TextAt("Нажмите на образец, чтобы изменить цвет.",32,566,14,faint);
 }
 bool onBar=true;
 void QuickPage(){
  Button("Панель задач",32,150,144,36,()=>{onBar=true;Invalidate();},onBar);
  Button("Карточка",184,150,127,36,()=>{onBar=false;Invalidate();},!onBar);
  Button("К виджетам",319,150,131,36,()=>{tab=2;Invalidate();});
  string keys="DHMVS",value=onBar?a.BarTools:a.Tools;
  string order=value+new string(keys.Where(c=>!value.Contains(c)).ToArray());
  for(int j=0;j<5;j++){
   int i=j,y=207+i*56;char key=order[i];bool on=i<value.Length;
   Check(Look.ToolLabel(key),32,y,317,on,()=>{
    string next=on?value.Replace(key.ToString(),""):value+key;
    if(onBar)a.BarTools=next;else a.Tools=next;
    if(key=='D'||key=='H')example=0;
   });
   if(on&&i>0)Button("↑",358,y,42,42,()=>ToolSwap(i,i-1));
   if(on&&i+1<value.Length)Button("↓",408,y,42,42,()=>ToolSwap(i,i+1));
  }
  TextAt(onBar?"Перетаскивайте активные строки для смены порядка.":"Перетащите строку на другую для смены порядка.",32,500,14,faint);
  TextAt(onBar?"Прочерк означает, что мышь не передала данные.":"DPI и частота доступны для совместимых мышей.",32,527,14,faint);
  TextAt("Изменение профиля мыши требует подтверждения.",32,554,14,faint);
 }
 void ToolSwap(int i,int j){
  var s=(onBar?a.BarTools:a.Tools).ToCharArray();var t=s[i];s[i]=s[j];s[j]=t;
  if(onBar)a.BarTools=new string(s);else a.Tools=new string(s);Changed();
 }
}
