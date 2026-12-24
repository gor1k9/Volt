using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
public partial class Look{
 public bool Winter,Reverse,Gradient,CustomRail;
 public int Shape,Length=100,Align=1,Digits,Steps=20,Spacing=3;
 public string[] Ui={"85E8C3","101114","1B1D22","393E49","90DFFF","F4F5F7","A1A7B3"};
 public Color UiColor(int i){return ColorTranslator.FromHtml("#"+Ui[i]);}
 void ValidateDesign(){
  if(Ui==null||Ui.Length!=7||Ui.Any(c=>c==null||!System.Text.RegularExpressions.Regex.IsMatch(c,"^[0-9a-fA-F]{6}$")))Ui=new Look().Ui;
  Shape=Limit(Shape,0,6);Length=Limit(Length,30,100);Align=Limit(Align,0,2);
  Digits=Limit(Digits,0,2);Steps=Limit(Steps,3,36);Spacing=Limit(Spacing,0,8);
  if(Shape==0&&Segments)Shape=1;Segments=Shape==1;
 }
}
static class Flurry{
 static readonly System.Diagnostics.Stopwatch watch=System.Diagnostics.Stopwatch.StartNew();
 public static void Draw(Graphics g,float w,float h,int count,float radius){
  double t=watch.Elapsed.TotalSeconds;
  var state=g.Save();
  if(radius>0)using(var mask=Frost.Path(1,1,w-2,h-2,radius))g.SetClip(mask,CombineMode.Intersect);
  if(radius>0)IceFrame.Draw(g,w,h,67);
  using(var b=new SolidBrush(Color.White))using(var p=new Pen(Color.White,1)){
   for(int i=0;i<count;i++){
    double z=(i*73%97)/97.0;
    float y=(float)((i*139.7+t*(14+28*z))%(h+16))-8;
    float x=(float)((i*71.44+w+17*Math.Sin(i+t*.82)+9*Math.Cos(i*2+t*.4))%w);
    float r=(float)(.65+1.35*z);
    b.Color=Color.FromArgb((int)(55+94*z),201,235,255);
    if(i%11!=0){g.FillEllipse(b,x-r,y-r,2*r,2*r);continue;}
    p.Color=b.Color;
    for(int k=0;k<3;k++){
     double a=t*.46+k*Math.PI/3+i;
     float dx=(float)Math.Cos(a)*(3+r),dy=(float)Math.Sin(a)*(3+r);
     g.DrawLine(p,x-dx,y-dy,x+dx,y+dy);
    }
   }
  }
  g.Restore(state);
 }
}
partial class Volt{
 readonly Timer snowClock=new Timer{Interval=50};
 void DrawPercent(Graphics g,Device d){
  float size=cfg.NumberSize;
  using(var font=new Font("Segoe UI",size,GraphicsUnit.Pixel)){
   float w=g.MeasureString(d.Percent,font).Width;
   if(w>196){size*=196/w;w=196;}
   float x=15+(346-w)*cfg.Digits/2;
   Color color=cfg.AccentNumber&&d.Level>=0?cfg.DeviceInk(d):cfg.Winter&&night?cfg.UiColor(4):Ink;
   LabelAt(g,d.Percent,x,48+(42-size)/2,size,color,w+6);
   if(!cfg.Stamp&&!misses.ContainsKey(d.Id))return;
   string stamp=misses.ContainsKey(d.Id)?"нет ответа":(DateTime.UtcNow-updated).TotalSeconds<60?"только что":updated.ToLocalTime().ToString("HH:mm");
   if(cfg.Digits==1)LabelAt(g,stamp,252,90,12,Sub,106,false,true);
   else LabelAt(g,stamp,cfg.Digits==2?18:x+w+4,68,14,Sub,342-w);
  }
 }
 void DrawMeter(Graphics g,Device d,int y){
  int shape=cfg.Shape==0&&cfg.Segments?1:cfg.Shape;
  float width=336*cfg.Length/100f,th=cfg.BarSize;
  float x=20+(336-width)*cfg.Align/2f,cy=y+10;
  var rail=cfg.CustomRail?cfg.UiColor(3):Mix(cfg.Get(0),Ink,13);
  var color=cfg.DeviceInk(d);
  if(cfg.DrawPersonal(g,d,y,rail))return;
  if(shape==5){
   float diam=36+cfg.Length*.19f,center=28+diam/2+(320-diam)*cfg.Align/2f;
   var rect=new RectangleF(center-diam/2,y+36-diam/2,diam,diam);
   float pen=Math.Min(th,16);
   using(var b=new Pen(rail,pen))g.DrawEllipse(b,rect);
   using(Brush tint=cfg.MeterBrush(d,rect,false))
   using(var b=new Pen(tint,pen){StartCap=LineCap.Round,EndCap=LineCap.Round})
    if(d.Level>0)g.DrawArc(b,rect,-90,(cfg.Reverse?-1:1)*3.6f*d.Level);
   Symbol(g,d.Charging?"@\uE945":d.Kind,Ink,center,y+36,20);return;
  }
  var s=g.Save();g.TranslateTransform(cfg.Reverse?x+width:x,cy);if(cfg.Reverse)g.ScaleTransform(-1,1);
  int n=shape==1||shape==2||shape==4?cfg.Steps:1;
  float gap=n==1?0:Math.Min(cfg.Spacing,width/n*.65f),pitch=(width+gap)/n,bw=pitch-gap;
  using(var path=new GraphicsPath()){
   for(int i=0;i<n;i++){
    float left=i*pitch;
    if(shape==2){float r=Math.Min(th,bw);path.AddEllipse(left+(bw-r)/2,-r/2,r,r);}
    else if(shape==3||shape==4)path.AddRectangle(new RectangleF(left,-th/2,bw,th));
    else using(var piece=Frost.Path(left,-th/2,bw,th,th/2))path.AddPath(piece,false);
   }
   using(var b=new SolidBrush(rail))g.FillPath(b,path);
   if(d.Level>0){
    float progress=d.Level*n/100f;
    int index=Math.Min(n-1,(int)progress);
    float end=index*pitch+(progress-index)*bw;
    if(shape==2){float dot=Math.Min(th,bw);end=index*pitch+(bw-dot)/2+(progress-index)*dot;}
    g.SetClip(new RectangleF(-1,-12,end+1,24),CombineMode.Intersect);
    using(Brush b=cfg.MeterBrush(d,new RectangleF(0,-th/2,Math.Max(1,end),th),false))g.FillPath(b,path);
   }
  }
  g.Restore(s);
 }
}
partial class Studio{
 readonly Timer frames=new Timer{Interval=50};
 Bitmap sky;string skyKey;
 void SetTheme(){
  if(a.Daylight){
   canvas=Hex("E5F4FF");tile=Hex("FBFDFF");bright=Hex("112D49");faint=Hex("43617E");
   accent=Hex("0364C5");stroke=Hex("BCD6EA");return;
  }
  stroke=Hex("31353B");
  canvas=a.UiColor(1);tile=a.UiColor(2);bright=a.UiColor(5);faint=a.UiColor(6);
  accent=a.Winter?a.UiColor(4):a.UiColor(0);
 }
 void Sky(){
  string key=(a.Atmosphere>=4)+"-"+a.Daylight+"-"+zoom+"-"+a.Glass+"-"+a.Ice+"-"+a.Glow+"-"+a.Winter+"-"+a.Ui[4];
  if(sky==null||key!=skyKey){
   if(sky!=null)sky.Dispose();
   sky=new Bitmap((int)Math.Ceiling(948*zoom),ClientSize.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
   using(var bg=Graphics.FromImage(sky)){
    bg.ScaleTransform(zoom,zoom);
    if(a.Daylight){
     bg.SmoothingMode=SmoothingMode.AntiAlias;
     using(var b=new LinearGradientBrush(new Rectangle(0,0,948,StudioHeight),Hex("C5E7FF"),Hex("F3FAFF"),55f))
      bg.FillRectangle(b,0,0,948,StudioHeight);
     if(a.Atmosphere<4)Glacier.Ice(bg,948,StudioHeight,54,0,false);
    }
    else if(a.Glass)Frost.Aurora(bg,new Rectangle(0,0,948,StudioHeight),a,a.Glow);
    if(a.Winter)IceFrame.Draw(bg,948,StudioHeight,130);
    if(a.Winter&&!a.Daylight)using(var veil=new LinearGradientBrush(new Rectangle(0,0,948,StudioHeight),Color.FromArgb(72,22,76,137),Color.FromArgb(12,accent),65))bg.FillRectangle(veil,0,0,948,StudioHeight);
   }
   skyKey=key;
  }
  g.TranslateTransform(0,-TopInset);g.DrawImage(sky,new Rectangle(0,0,948,StudioHeight));
  a.SkyLight(g,948,StudioHeight);
  if(a.Winter)Flurry.Draw(g,948,StudioHeight,136,0);g.TranslateTransform(0,TopInset);
 }
 void Choice(string[] labels,int y,int selected,Action<int> set){
  int w=(418+8)/labels.Length;
  for(int j=0;j<labels.Length;j++){int i=j;Button(labels[i],32+i*w,y,w-8,35,()=>{set(i);Changed();},i==selected);}
 }
 void MeterPage(){
  TextAt("Форма индикатора",32,151,19,bright,true);
  Button("Вертикаль",217,146,122,35,()=>{a.Shape=6;a.Hidden=a.Hidden.Replace("B","");a.Segments=false;Changed();},a.Shape==6);
  Button("К стилю",346,146,104,35,()=>{tab=4;Invalidate();});
  for(int j=0;j<6;j++){
   int i=j;Button(new[]{"Линия","Сегменты","Точки","Полоса","Деления","Кольцо"}[i],32+i%3*142,192+i/3*42,134,35,()=>{a.Shape=i;a.Hidden=a.Hidden.Replace("B","");a.Segments=i==1;Changed();},a.Shape==i);
  }
  Step(a.Shape==5?"Диаметр кольца":a.Shape==6?"Высота":"Длина индикатора",281,a.Length,30,100,5,v=>a.Length=v,"%");
  Step("Толщина",324,a.BarSize,4,16,1,v=>a.BarSize=v," пкс");
  if(a.Shape==1||a.Shape==2||a.Shape==4){
   Step("Количество",367,a.Steps,3,36,1,v=>a.Steps=v,"");
   Step("Расстояние",410,a.Spacing,0,8,1,v=>a.Spacing=v," пкс");
  }else{
   TextAt("Порядок блоков меняется во вкладке «Карточка».",32,376,14,faint);
   Button(a.Has('B')?"Скрыть индикатор":"Показать индикатор",32,410,418,35,()=>{a.Hidden=a.Has('B')?a.Hidden+"B":a.Hidden.Replace("B","");Changed();});
  }
  Choice(new[]{"Слева","По центру","Справа"},459,a.Align,i=>a.Align=i);
  Choice(new[]{"% слева","% в центре","% справа"},502,a.Digits,i=>a.Digits=i);
  Check("Обратный ход",32,550,204,a.Reverse,()=>a.Reverse=!a.Reverse);
  if(a.Shape!=5)Check("Градиент заряда",246,550,204,a.Gradient&&!a.FxMeter,()=>{a.Gradient=!a.Gradient||a.FxMeter;a.FxMeter=false;});
  else Button("Эффекты",246,550,204,42,()=>{tab=-1;Invalidate();},a.FxMeter);
 }
 void ThemePage(){
  TextAt("Цвета интерфейса",32,151,20,bright,true);
  Button("К палитре",326,146,124,35,()=>{tab=0;Invalidate();});
  string[] labels={"Акцент","Фон редактора","Панели","Фон шкалы","Лёд и градиент","Текст","Подписи"};
  for(int j=0;j<labels.Length;j++){
   int i=j,x=32+i%2*214,y=202+i/2*70;
   bool hot=Zone(x,y,204,59,()=>{using(var dlg=new ColorDialog{FullOpen=true,Color=a.UiColor(i)})if(dlg.ShowDialog(this)==DialogResult.OK){
    a.Ui[i]=(dlg.Color.ToArgb()&0xffffff).ToString("X6");if(i==3)a.CustomRail=true;Changed();
   }});
   Box(x,y,204,59,hot?Hex("272B32"):tile);Box(x+12,y+13,32,32,a.UiColor(i),9);
   TextAt(labels[i],x+54,y+8,14,bright);TextAt("#"+a.Ui[i],x+54,y+30,13,faint);
  }
  Check("Свой фон шкалы",246,420,204,a.CustomRail,()=>a.CustomRail=!a.CustomRail);
  Button("Сбросить цвета интерфейса",32,494,418,40,()=>{a.Ui=new Look().Ui;a.CustomRail=false;Changed();});
  TextAt("Темы сохраняются во вкладке «Профили».",32,554,14,faint);
 }
}




