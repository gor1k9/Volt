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
 static Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
 static Color bg=C("050506"),panel=C("101113"),white=C("F3F5FF"),muted=C("A5A6AD"),mint=C("53E497"),iris=C("B7ABFF"),dark=C("22273C");
 static Color Tone(int n){return n<0?muted:n<=15?C("FF5264"):n<=30?C("FF924B"):n<=50?C("FBD45D"):n<=75?C("8EE56F"):mint;}
 static GraphicsPath Box(float x,float y,float w,float h,float r){
  var p=new GraphicsPath();float a=Math.Min(Math.Min(w,h),r*2);
  p.AddArc(x,y,a,a,180,90);p.AddArc(x+w-a,y,a,a,270,90);p.AddArc(x+w-a,y+h-a,a,a,0,90);p.AddArc(x,y+h-a,a,a,90,90);p.CloseFigure();return p;
 }
 static void Fill(Graphics g,Color c,float x,float y,float w,float h,float r){
  using(var b=new SolidBrush(c))using(var p=Box(x,y,w,h,r))g.FillPath(b,p);
 }
 static void Line(Graphics g,Color c,float w,params Point[] pts){
  using(var p=new Pen(c,w){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})g.DrawLines(p,pts);
 }
 static Point P(int x,int y){return new Point(x,y);}
 static void LabelAt(Graphics g,string s,float x,float y,float size,Color c,float width,bool bold=false,bool right=false){
  using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var brush=new SolidBrush(c))
  using(var sf=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap,Alignment=right?StringAlignment.Far:StringAlignment.Near})
  g.DrawString(s,f,brush,new RectangleF(x,y,width,size*1.65f),sf);
 }
 static void Art(Graphics g,string kind,Color a,bool tiny){
  Color l=tiny?white:C("E2E5FF"),d=C("343957");
  var state=g.Save();
  if(kind=="mouse"){
   if(!tiny)g.RotateTransform(-24);
   Fill(g,a,-20,-28,40,59,20);Fill(g,l,-20,-30,40,57,20);
   Line(g,d,3,P(0,-29),P(0,-5));Fill(g,d,-5,-22,10,16,5);Fill(g,a,-2,-19,4,10,2);
   if(!tiny)for(int i=-1;i<=1;i++)for(int j=0;j<3;j++)Fill(g,d,i*10-3,-2+j*8,6,6,2);
  }else if(kind=="phone"){
   if(!tiny)g.RotateTransform(13);
   Fill(g,l,-17,-28,35,57,7);Fill(g,d,-14,-25,29,51,5);
   Fill(g,a,-12,-23,25,46,4);Fill(g,d,-5,-22,11,4,2);Fill(g,l,-6,19,13,2,1);
  }else if(kind=="speaker"){
   if(!tiny)g.RotateTransform(-26);
   Fill(g,l,-30,-16,60,35,11);Fill(g,d,-26,-16,52,35,9);
   if(!tiny)for(int x=-21;x<=21;x+=4)for(int y=-11;y<=13;y+=4)Fill(g,a,x,y,2,2,1);
   Fill(g,a,-10,-6,20,14,3);Line(g,d,2,P(-5,1),P(5,1));Line(g,d,2,P(0,-3),P(0,5));
  }else if(kind=="pad"){
   using(var p=new GraphicsPath()){
    p.AddBezier(-30,20,-36,12,-26,-20,-18,-20);p.AddLine(-18,-20,18,-20);p.AddBezier(18,-20,26,-20,36,12,30,20);p.AddBezier(30,20,22,25,17,8,11,8);p.AddLine(11,8,-11,8);p.AddBezier(-11,8,-17,8,-22,25,-30,20);
    using(var b=new SolidBrush(l))g.FillPath(b,p);
   }
   Fill(g,d,-23,-9,13,4,2);Fill(g,d,-19,-14,5,14,2);
   Fill(g,d,-12,0,24,10,5);Fill(g,a,-10,2,6,6,3);Fill(g,a,4,2,6,6,3);
   foreach(var pt in new[]{P(16,-12),P(16,-2),P(11,-7),P(21,-7)})Fill(g,d,pt.X-2,pt.Y-2,4,4,2);
  }else if(kind=="keyboard"){
   Fill(g,l,-30,-17,60,34,5);
   for(int x=-26;x<26;x+=9)for(int y=-13;y<9;y+=8)Fill(g,d,x,y,7,6,1);
   Fill(g,a,-17,11,34,4,2);
  }else if(kind=="audio"){
   using(var p=new Pen(l,6))g.DrawArc(p,-23,-24,46,50,175,190);
   foreach(int x in new[]{-26,12})Fill(g,a,x,0,14,24,6);
  }else Line(g,a,5,P(-17,-15),P(17,14),P(0,28),P(0,-28),P(-17,15));
  g.Restore(state);
 }
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();

 static bool Light(){
  try{return Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","SystemUsesLightTheme",0))==1;}catch{return false;}
 }
 [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
 // At 100% scaling Windows gives the entire percentage just 16 pixels.
 static readonly string[] digits={
 "01110 11011 10001 10001 10001 10001 10001 11011 01110",
 "00100 01100 10100 00100 00100 00100 00100 00100 11111",
 "01110 10001 00001 00001 00010 00100 01000 10000 11111",
 "11110 00001 00001 00001 01110 00001 00001 00001 11110",
 "00010 00110 00110 01010 01010 10010 11111 00010 00010",
 "11111 10000 10000 11110 00001 00001 00001 10001 01110",
 "00110 01000 10000 10000 11110 10001 10001 10001 01110",
 "11111 00001 00010 00010 00100 00100 01000 01000 01000",
 "01110 10001 10001 10001 01110 10001 10001 10001 01110",
 "01110 10001 10001 10001 01111 00001 00001 00010 01100"};
 static void PixelText(Graphics g,Color ink,int n){
  string pct="1100 1101 0001 0010 0010 0100 0100 1011 0011";
  string zero="010 101 101 101 101 101 101 101 010";
  string[] parts=n==100?new[]{"01 11 01 01 01 01 01 01 01",zero,zero,pct}:n>=10?new[]{digits[n/10],digits[n%10],pct}:new[]{digits[n],pct};
  int x=n<10?3:0;
  g.SmoothingMode=SmoothingMode.None;
  using(var brush=new SolidBrush(ink))foreach(string part in parts){
   var rows=part.Split(' ');
   for(int y=0;y<rows.Length;y++)for(int j=0;j<rows[y].Length;j++)if(rows[y][j]=='1')g.FillRectangle(brush,x+j,3+y,1,1);
   x+=rows[0].Length+1;
  }
 }

 static Icon Badge(string kind,int n,bool number,bool light){
  int size=number?Math.Max(16,GetSystemMetrics(49)):64; using(var bmp=new Bitmap(size,size))using(var g=Graphics.FromImage(bmp)){
   Color ink=light?Color.Black:Color.White;
   g.SmoothingMode=SmoothingMode.AntiAlias;
   if(number&&size==16)PixelText(g,ink,n);else if(number){
    using(var path=new GraphicsPath())using(var font=new FontFamily("Arial"))using(var brush=new SolidBrush(ink)){
     path.AddString(n+"%",font,(int)FontStyle.Bold,50,Point.Empty,StringFormat.GenericTypographic);
     var r=path.GetBounds();float sy=(float)Math.Round(size*0.57)/r.Height,sx=Math.Min(sy,(size-0.5f)/r.Width);
     using(var matrix=new Matrix(sx,0,0,sy,size/2f-sx*(r.X+r.Width/2),size/2f-sy*(r.Y+r.Height/2)))path.Transform(matrix);
     g.FillPath(brush,path);
    }
   }else{
    using(var pen=new Pen(ink,5){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
     if(kind=="mouse"){
      using(var p=Box(13,4,38,56,19))g.DrawPath(pen,p);
      g.DrawLine(pen,32,14,32,24);
     }else if(kind=="phone"){
      using(var p=Box(14,4,36,56,7))g.DrawPath(pen,p);
      g.DrawLine(pen,28,51,36,51);
     }else if(kind=="audio"){
      g.DrawArc(pen,7,7,50,52,180,180);
      Fill(g,ink,5,30,13,25,5);Fill(g,ink,46,30,13,25,5);
     }else if(kind=="keyboard"){
      using(var p=Box(4,12,56,40,6))g.DrawPath(pen,p);
      for(int x=12;x<56;x+=10)for(int y=20;y<36;y+=9)Fill(g,ink,x,y,5,5,1);
      g.DrawLine(pen,21,42,43,42);
     }else if(kind=="speaker"){
      using(var p=Box(12,4,40,56,6))g.DrawPath(pen,p);
      g.DrawEllipse(pen,21,28,22,22);Fill(g,ink,28,12,8,8,4);
     }else if(kind=="pad"){
      using(var p=Box(4,13,56,38,15))g.DrawPath(pen,p);
      g.DrawLine(pen,13,32,26,32);g.DrawLine(pen,19,25,19,39);
      Fill(g,ink,37,33,7,7,4);Fill(g,ink,45,24,7,7,4);
     }else if(kind=="volt")Line(g,ink,6,P(36,5),P(13,34),P(31,34),P(25,59),P(51,26),P(33,26),P(36,5));
     else Line(g,ink,5,P(15,17),P(49,46),P(32,60),P(32,4),P(49,18),P(15,47));
    }
   }
   IntPtr h=bmp.GetHicon();try{using(var i=Icon.FromHandle(h))return (Icon)i.Clone();}finally{DestroyIcon(h);}
  }
 }
}

