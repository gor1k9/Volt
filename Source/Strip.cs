using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;
partial class Volt {
 internal static bool CanPreview(string armed,string current,bool enabled,bool blocked,bool moved){
  return enabled&&!blocked&&moved&&!string.IsNullOrEmpty(armed)&&armed==current;
 }
 internal static void CheckPopupPolicy(){
  if(CanPreview("a","a",false,false,true)||CanPreview("a","b",true,false,true)||
     CanPreview("a","a",true,true,true)||CanPreview("a","a",true,false,false)||
     CanPreview("","",true,false,true)||!CanPreview("a","a",true,false,true))
   throw new Exception("Card hover policy");
 }
 sealed partial class Strip:Form {
  [StructLayout(LayoutKind.Sequential)] struct Rect {public int L,T,R,B;}
  [StructLayout(LayoutKind.Sequential,Pack=1)] struct Blend {public byte op,flags,alpha,format;}
  [DllImport("user32.dll")] static extern IntPtr FindWindow(string cls,string title);
  [DllImport("user32.dll")] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);

  [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point zero,int key,ref Blend blend,int flags);
  [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
  [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
  [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr h);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr order,int x,int y,int w,int height,uint flags);
  [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
  [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,int flag);
  [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder text,int n);
  static bool CoversScreen(IntPtr fg,IntPtr bar,Rectangle screen){
   Rect f;
   if(fg==IntPtr.Zero||fg==bar||IsZoomed(fg)||!GetWindowRect(fg,out f)||f.L>screen.Left||f.T>screen.Top||f.B<screen.Bottom||f.R<screen.Right)return false;
   var name=new System.Text.StringBuilder(128);GetClassName(fg,name,128);
   return !new[]{"WorkerW","Progman","Shell_TrayWnd","Shell_SecondaryTrayWnd"}.Contains(name.ToString());
  }
  void EnsureAbove(IntPtr bar){
   if(!Visible||host.menu.Visible||MenuOpen||actual.IsEmpty)return;
   var p=new Point(actual.Left+actual.Width/2,actual.Top+actual.Height/2);
   var other=WindowFromPoint(p);
   if(other==bar||GetAncestor(other,2)==bar)
    SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);
  }
  protected override void OnVisibleChanged(EventArgs e){
   base.OnVisibleChanged(e);
   if(!Visible){last="";over=-1;CancelPreview();}
  }
  string pendingDevice;
  bool pointerMoved;
  Point lastPointer=Cursor.Position;
  void CancelPreview(){
   peek.Stop();pendingDevice=null;pointerMoved=false;lastPointer=Cursor.Position;
  }
  void PreviewTick(object sender,EventArgs e){
   peek.Stop();
   var id=pendingDevice;pendingDevice=null;
   var p=Cursor.Position;
   if(!Visible||!actual.Contains(p)||WindowFromPoint(p)!=Handle)return;
   int x=p.X-actual.Left;
   int slot=x<offset?-1:(x-offset)/Math.Max(1,unit);
   if(slot<0||slot!=over||slot>=slots||first+slot>=items.Count)return;
   if(CanPreview(id,items[first+slot].Id,flyby,MenuOpen||host.menu.Visible||Capture||Control.MouseButtons!=MouseButtons.None,pointerMoved))host.Peek(id);
  }
  readonly Volt host;
  readonly Timer ripple=new Timer{Interval=100};
  readonly Timer tick=new Timer{Interval=400};
  readonly Timer peek=new Timer{Interval=330}; public void RefreshStyle(){last="";Place();}
  List<Device> items=new List<Device>();
  int unit,first,slots,over=-1;
  bool light;
  IntPtr oldBar;string last="";Rectangle actual;
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x80000|0x08000000|0x80;return c;}}
  public Strip(Volt v){
   host=v;peek.Tick+=PreviewTick;Text="Volt • Заряд";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
   ripple.Tick+=delegate{if(Visible&&cfg.Motion!=0&&cfg.FxBar&&!cfg.NoWidgetBase)RefreshStyle();else ripple.Stop();};
   tick.Tick+=delegate{if(host.stopping)return;if(tick.Interval!=(cfg.SafeTray?900:500))tick.Interval=cfg.SafeTray?900:500;host.Reload();host.ServiceStudio();host.GameTick();RefreshProfile();if(host.rescan&&!host.busy)host.Poll();Place();};tick.Start();
  }
  protected override void Dispose(bool disposing){if(disposing){profileChanged.Dispose();if(actions!=null)actions.Dispose();ripple.Dispose();tick.Dispose();peek.Dispose();}base.Dispose(disposing);}
  public void Sync(){
   items=host.devices.Where(x=>x.Online&&!cfg.Excluded.Contains(x.Id)&&cfg.Allows(x.Kind)&&(showUsb||x.Level>=0)).ToList();
   if(host.floating&&(!flyby||!items.Any(x=>x.Id==host.selected)))host.Hide();
   if(cfg.SortLow)items=items.OrderBy(x=>x.Level<0?101:x.Level).ToList();
   if(!string.IsNullOrEmpty(cfg.FirstDevice))items=items.OrderByDescending(d=>d.Id==cfg.FirstDevice).ToList();
   if(items.Count==0)items.Add(new Device{Id="",Name="Volt",Kind="volt",Link=""});
   first=Math.Min(first,Math.Max(0,items.Count-slots));Place();
  }
  public bool Near(Point p){return Visible&&Rectangle.Inflate(actual,4,12).Contains(p);}
  void Place(){
   if(Capture&&Control.MouseButtons!=MouseButtons.None)return;
   var bar=FindWindow("Shell_TrayWnd",null);
   var tray=FindWindowEx(bar,IntPtr.Zero,"TrayNotifyWnd",null);
   Rect r,t;
   if(bar!=oldBar){oldBar=bar;last="";CancelPreview();host.idle.Visible=true;}
   if(items.Count==0||bar==IntPtr.Zero||!IsWindowVisible(bar)||!GetWindowRect(bar,out r)){Hide();return;}
   var screen=Screen.FromHandle(bar).Bounds;var fg=GetForegroundWindow();
   if(cfg.HideFull&&CoversScreen(fg,bar,screen)){Hide();return;}
   float s=GetDpiForWindow(bar)/96f;if(s<1)s=1;
   int h=(int)(36*s);unit=(int)((items[0].Kind=="volt"?44:WidgetWidth())*s);
   if(r.T>screen.Bottom-h/2||r.B<screen.Top+h/2){Hide();return;}
   int right=(tray!=IntPtr.Zero&&GetWindowRect(tray,out t)&&t.L>r.L?t.L:r.R-(int)(310*s))-(int)((6+cfg.Offset)*s);
   int top=r.T+(r.B-r.T-h)/2;
   int free=right-(r.L+(r.R-r.L)*2/3);
   if(r.B-r.T>r.R-r.L||free<unit){var area=Screen.FromHandle(bar).WorkingArea;right=area.Right-10;top=area.Bottom-h-8;free=area.Width/2;}
   tiles=MakeTiles(h,Math.Max(0,free-unit));
   offset=tiles.Sum(z=>z.Width);
   slots=Math.Min(items.Count,Math.Max(1,(free-offset)/unit));first=Math.Max(0,Math.Min(first,items.Count-slots));
   int w=slots*unit+offset,x=right-w;
   light=Light();
   string key=string.Join("|",items.Select(d=>d.Id+":"+d.Level+":"+d.Charging))+"-"+first+"-"+over+"-"+light+"-"+x+"-"+top+"-"+w+"-"+hotTool+"-"+cfg.BarTools+"-"+offset;
   Rect live;if(!Visible||last!=key||!GetWindowRect(Handle,out live)||live.L!=x||live.T!=top||live.R!=right||live.B!=top+h){
    var target=new Rectangle(x,top,w,h);
    if(actual!=target){CancelPreview();over=hotTool=-1;}
    if(Bounds!=target)Bounds=target;
    if(!Visible)Show();
    using(var bmp=Combined(items.Skip(first).Take(slots).ToList(),unit,h,light,over,tiles,liveState,hotTool,reading||writingProfile)){
     var pos=new Point(x,top);var zero=Point.Empty;var size=bmp.Size;
     var dc=CreateCompatibleDC(IntPtr.Zero);var hb=bmp.GetHbitmap(Color.FromArgb(0));var old=SelectObject(dc,hb);
     try{var blend=new Blend{alpha=(byte)(255*cfg.Alpha/100),format=1};if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref zero,0,ref blend,2)){last="";host.idle.Visible=true;return;}}
     finally{SelectObject(dc,old);DeleteObject(hb);DeleteDC(dc);}
    }
    actual=new Rectangle(x,top,w,h);last=key;
    if(host.idle.Visible)host.idle.Visible=false;
   }
   ripple.Enabled=!cfg.SafeTray&&cfg.Motion!=0&&cfg.FxBar&&!cfg.NoWidgetBase;
   EnsureAbove(bar);

  }
  public static Bitmap Render(List<Device> list,int width,int h,bool light,int hover){
   var b=new Bitmap(list.Count*width,h,PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(b)){
    g.Clear(Color.FromArgb(2,0,0,0));g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.SmoothingMode=SmoothingMode.AntiAlias;
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    float s=h/36f*cfg.Zoom/100;
    if(!cfg.NoWidgetBase&&cfg.Glass&&cfg.WidgetClear<100){
     int n=cfg.PanelGroup?1:list.Count;float pitch=(float)b.Width/n;
     for(int j=0;j<n;j++)using(var pane=Frost.Path(j*pitch+2,1.5f,pitch-4,h-3,cfg.Round*h/36f))
      Frost.Pane(g,pane,light?Color.FromArgb(245,248,255):Color.FromArgb(12,18,30),cfg.WidgetClear,cfg);
    }
    if(cfg.FxBar&&!cfg.NoWidgetBase)using(var tint=Frost.Path(2,1.5f,b.Width-4,h-3,cfg.Round*h/36f))Prism.Wash(g,cfg,tint,cfg.Intensity);
    using(var font=new Font("Segoe UI Semibold",17*s,cfg.Strong?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
    using(var brush=new SolidBrush(cfg.AutoText?(light?Color.Black:Color.White):cfg.Get(1)))
    using(var sf=new StringFormat(StringFormat.GenericTypographic){LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
     for(int i=0;i<list.Count;i++){
      var d=list[i];int x=i*width;cfg.AccentTile(g,d,x,width,h);
      if(i==hover&&!cfg.NoWidgetBase)Fill(g,Color.FromArgb(28,brush.Color),x+2,2,width-4,h-4,cfg.Glass?cfg.Round*s:7*s);
      if(cfg.Separators&&i>0)using(var line=new Pen(Color.FromArgb(68,brush.Color),1))g.DrawLine(line,x,h*.26f,x,h*.74f);
      if(d.Kind=="volt"){Symbol(g,"@\uE945",brush.Color,x+width/2f,h/2f,20*h/36f);continue;}
      string txt=cfg.ShowPercent?d.Percent:"";
      float iw=(rings?35:25)*s;
      float origin=x+(width-g.MeasureString(txt,font,200,sf).Width-iw-(links?17*s:0))/2;
      Color tint=Tint(d,light);
      float cx=origin+(rings?15:10)*s;
      if(rings&&d.Level>=0){
       using(var track=new Pen(Color.FromArgb(52,brush.Color),2*s))g.DrawEllipse(track,cx-14*s,h/2f-14*s,28*s,28*s);
       if(d.Level>0)using(var arc=new Pen(tint,2.4f*s){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawArc(arc,cx-14*s,h/2f-14*s,28*s,28*s,-90,3.6f*d.Level);
      }
      Symbol(g,d.Kind,brush.Color,cx,h/2f,(rings?16:19)*s);
      if(cfg.ShowPercent)using(var number=new SolidBrush(colors||d.Charging||cfg.Personal(d)!=null?tint:brush.Color))g.DrawString(txt,font,number,new PointF(origin+iw,h/2f),sf);
      if(links)Symbol(g,(d.Link??"").ToLowerInvariant().Contains("bluetooth")?"@\uE702":(d.Link??"").Contains("USB")?"@\uE88E":"@\uE701",Color.FromArgb(175,brush.Color),x+width-(10+cfg.Gap/2)*s,h/2f,12*s);
      if(d.Charging)Symbol(g,"@\uE945",tint,cx+7*s,h/2f+8*s,10*s);     }
    }
   }return b;
  }
  static Color LevelColorStatic(int n){return n<=15?Color.OrangeRed:Color.MediumSeaGreen;}
  protected override void OnMouseMove(MouseEventArgs e){
   int tool=TileAt(e.X);
   int i=e.X<offset?-1:(e.X-offset)/Math.Max(1,unit);
   if(i>=slots)i=-1;
   var p=Cursor.Position;bool moved=p!=lastPointer;lastPointer=p;
   if(i==over&&tool==hotTool&&(!moved||peek.Enabled||i<0||!flyby||host.Visible||first+i>=items.Count||items[first+i].Id==""))return;
   hotTool=tool;over=i;peek.Stop();pendingDevice=null;
   Cursor=tool>=0?Cursors.Hand:Cursors.Default;
   if(tool>=0){
    if(host.floating)host.Hide();
    if(tiles[tool].Id=="D"||tiles[tool].Id=="H")RefreshIfOld();
   }else if(i>=0&&first+i<items.Count&&flyby&&moved&&!Capture&&Control.MouseButtons==MouseButtons.None&&!MenuOpen&&!host.menu.Visible){
    pointerMoved=moved;pendingDevice=items[first+i].Id;peek.Interval=cfg.Delay;peek.Start();
   }
   Place();
  }
  protected override void OnMouseLeave(EventArgs e){over=hotTool=-1;peek.Stop();Place();}
  protected override void OnMouseWheel(MouseEventArgs e){CancelPreview();over=-1;first-=Math.Sign(e.Delta);Place();}
  string PressedId(int x){
   int n=TileAt(x);
   if(n>=0)return "tool:"+tiles[n].Id;
   int i=first+(x-offset)/Math.Max(1,unit);
   return x>=offset&&i>=0&&i<items.Count?"device:"+items[i].Id:null;
  }
  string down;
  protected override void OnMouseDown(MouseEventArgs e){CancelPreview();down=PressedId(e.X);Capture=true;}
  protected override void OnMouseUp(MouseEventArgs e){
   Capture=false;CancelPreview();
   string id=down;down=null;
   if(id==null||id!=PressedId(e.X)||!new Rectangle(Point.Empty,actual.Size).Contains(e.Location))return;
   if(e.Button==MouseButtons.Right){
    if(host.Visible)host.Hide();
    host.menu.Show(Cursor.Position);return;
   }
   if(e.Button!=MouseButtons.Left)return;
   int tool=TileAt(e.X);
   if(tool>=0){if(host.Visible)host.Hide();RunTool(tiles[tool].Id);return;}
   int i=first+(e.X-offset)/Math.Max(1,unit);
   host.Open(items[i].Id);
  }
 }
}


