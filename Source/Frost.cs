using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
sealed class Frost:IDisposable {
 [StructLayout(LayoutKind.Sequential)]struct Margins{public int l,r,t,b;}
 [StructLayout(LayoutKind.Sequential)]struct Header{public uint size;public int w,h;public ushort planes,bits;public uint comp,bytes;public int x,y;public uint used,important;}
 [DllImport("dwmapi.dll")]static extern int DwmExtendFrameIntoClientArea(IntPtr h,ref Margins m);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int size);
 [DllImport("gdi32.dll")]static extern IntPtr CreateDIBSection(IntPtr dc,ref Header format,uint usage,out IntPtr pixels,IntPtr section,uint offset);
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr h);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr h);
 [DllImport("gdi32.dll")]static extern bool BitBlt(IntPtr dest,int x,int y,int w,int h,IntPtr source,int sx,int sy,uint op);
 [DllImport("gdi32.dll")]static extern bool GdiFlush();
 IntPtr dc,dib,old,window;
 Bitmap buffer;
 int mode=-1;
 public bool Enabled;
 public void Apply(IntPtr hwnd,int material,bool dark){
  int state=SystemInformation.HighContrast?1:material;
  int key=state+(dark?10:0);
  if(hwnd==window&&key==mode)return;
  mode=key;window=hwnd;
  int v=dark?1:0;DwmSetWindowAttribute(hwnd,20,ref v,4);
  Enabled=DwmSetWindowAttribute(hwnd,38,ref state,4)==0&&state!=1;
  int ext=Enabled?-1:0;
  var m=new Margins{l=ext,r=ext,t=ext,b=ext};
  if(DwmExtendFrameIntoClientArea(hwnd,ref m)!=0)Enabled=false;
 }
 void Free(){
  if(buffer!=null){buffer.Dispose();buffer=null;}
  if(dc!=IntPtr.Zero){if(old!=IntPtr.Zero)SelectObject(dc,old);if(dib!=IntPtr.Zero)DeleteObject(dib);DeleteDC(dc);dc=old=dib=IntPtr.Zero;}
 }
 public void Dispose(){Free();}
 bool Prepare(Size size,Action<Graphics> draw){
  if(size.Width<1||size.Height<1)return false;
  if(buffer==null||buffer.Size!=size){
   Free();
   dc=CreateCompatibleDC(IntPtr.Zero);
   if(dc==IntPtr.Zero)return false;
   Header header=new Header{size=40,w=size.Width,h=-size.Height,planes=1,bits=32};
   IntPtr pixels;dib=CreateDIBSection(dc,ref header,0,out pixels,IntPtr.Zero,0);
   if(dib==IntPtr.Zero){Free();return false;}
   old=SelectObject(dc,dib);
   buffer=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppPArgb,pixels);
  }
  GdiFlush();
  using(var g=Graphics.FromImage(buffer)){g.Clear(Color.Transparent);draw(g);}
  return true;
 }
 [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend{public byte op,flags,alpha,format;}
 [DllImport("user32.dll")]static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point zero,int key,ref Blend blend,int flags);
 public bool Present(Form form,Action<Graphics> draw){
  var size=form.ClientSize;
  if(!Prepare(size,draw))return false;
  Point pos=form.Location,zero=Point.Empty;
  Blend blend=new Blend{alpha=255,format=1};
  return UpdateLayeredWindow(form.Handle,IntPtr.Zero,ref pos,ref size,dc,ref zero,0,ref blend,2);
 }
 public void Paint(PaintEventArgs e,Size size,Action<Graphics> draw){
  if(!Prepare(size,draw)){draw(e.Graphics);return;}
  var r=Rectangle.Intersect(e.ClipRectangle,new Rectangle(Point.Empty,size));
  if(r.Width<=0||r.Height<=0)return;
  var target=e.Graphics.GetHdc();try{BitBlt(target,r.X,r.Y,r.Width,r.Height,dc,r.X,r.Y,0xCC0020);}finally{e.Graphics.ReleaseHdc(target);}
 }
 public static GraphicsPath Path(float x,float y,float w,float h,float r){
  float d=Math.Max(1,Math.Min(2*r,Math.Min(w,h)));var p=new GraphicsPath();
  p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
 }
 public static void Pane(Graphics g,GraphicsPath p,Color baseColor,int transparency,Look a){
  var rect=p.GetBounds();
  using(var fill=new SolidBrush(Color.FromArgb((100-transparency)*255/100,baseColor)))g.FillPath(fill,p);
  if(a.Sheen>0){
   var glow=Color.FromArgb(a.Sheen,a.GlassColor());
   using(var gloss=new LinearGradientBrush(rect,glow,Color.FromArgb(0,glow),62f))g.FillPath(gloss,p);
  }
  if(a.Rim>0)using(var b=new LinearGradientBrush(rect,Color.FromArgb(a.Rim*2,Color.White),Color.FromArgb(a.Rim/3,a.GlassColor()),75f))
  using(var line=new Pen(b,1.15f))g.DrawPath(line,p);
 }
 public static void Aurora(Graphics g,Rectangle bounds,Look a,int power){
  if(power==0)return;
  var clip=g.Save();g.SetClip(bounds,CombineMode.Intersect);
  for(int i=0;i<3;i++){
   float w=bounds.Width,h=bounds.Height;
   var c=i==0?a.GlassColor():i==1?Color.FromArgb(113,104,235):Color.FromArgb(31,177,200);
   using(var path=new GraphicsPath()){
    path.AddEllipse(bounds.X+w*(i==0?-.44f:i==1?.18f:-.2f),bounds.Y+h*(i==0?-.62f:i==1?-.22f:.25f),w*1.12f,h*1.32f);
    using(var glow=new PathGradientBrush(path)){glow.CenterColor=Color.FromArgb(power,c);glow.SurroundColors=new[]{Color.FromArgb(0,c)};g.FillPath(glow,path);}
   }
  }
  g.Restore(clip);
 }
}


