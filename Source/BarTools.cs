using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Threading.Tasks;
public partial class Look{
 public string BarTools="DH";
 public static string ToolLabel(char k){
  return new[]{"Уровень DPI","Частота опроса","Музыка и видео","Громкость Windows","Управление устройствами"}["DHMVS".IndexOf(k)];
 }
}
partial class Volt{
 sealed partial class Strip{
  sealed class Tile{
   public string Id;public int Width;public bool Compact;
   public Tile(string id,int w,bool compact){Id=id;Width=w;Compact=compact;}
  }
  List<Tile> tiles=new List<Tile>();
  int offset,hotTool=-1;
  static List<Tile> MakeTiles(int h,int space){
   float s=h/36f*cfg.Zoom/100;
   for(int mode=0;mode<3;mode++){
    var list=new List<Tile>();
    foreach(char key in cfg.BarTools){
     if(mode==2&&key!='D'&&key!='H')continue;
     int count=(key=='V'||key=='M')?3:1;
     int size=key=='D'?(mode==0?92:58):key=='H'?(mode==0?82:54):mode==0?32:27;
     for(int i=0;i<count;i++)list.Add(new Tile(key.ToString()+(count==1?"":i.ToString()),(int)Math.Ceiling(size*s),mode!=0));
    }
    if(mode==2&&cfg.BarTools.Any(k=>k!='D'&&k!='H'))list.Add(new Tile("+",(int)(30*s),true));
    if(list.Sum(t=>t.Width)<=space)return list;
   }
   return space>=25?new List<Tile>{new Tile("+",Math.Min(space,(int)(32*s)),true)}:new List<Tile>();
  }
  int TileAt(int x){
   if(x<0||x>=offset)return -1;
   for(int i=0;i<tiles.Count;i++){x-=tiles[i].Width;if(x<0)return i;}
   return -1;
  }
  static string Number(HardwareState state,string id,bool busy){
   if(state==null)return busy?"…":"—";
   if(id=="H")return state.Rate>0?state.Rate.ToString():"—";
   return state.Dpi[state.Active*2].ToString();
  }
  static string IconKey(string id){
   switch(id){
    case "M0":return "@\uE892";case "M1":return "@\uE768";case "M2":return "@\uE893";
    case "V0":return "@\uE993";case "V1":return "@\uE74F";case "V2":return "@\uE995";
    case "S":return "@\uE713";default:return "@\uE712";
   }
  }
  static void Center(Graphics g,string value,Color color,float x,float y,float size,float width){
   using(var font=new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var ink=new SolidBrush(color))
   using(var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
    float factor=Math.Min(1,width/Math.Max(1,g.MeasureString(value,font,1000,fmt).Width));
    var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(factor,factor);
    g.DrawString(value,font,ink,PointF.Empty,fmt);g.Restore(st);
   }
  }
  static Bitmap Combined(List<Device> devices,int unit,int h,bool light,int hover,List<Tile> layout,HardwareState state,int hot,bool busy){
   var battery=Render(devices,unit,h,light,hover);
   if(layout.Count==0)return battery;
   int edge=layout.Sum(t=>t.Width);
   var frame=new Bitmap(edge+battery.Width,h,PixelFormat.Format32bppPArgb);
   using(battery)using(var g=Graphics.FromImage(frame)){
    g.Clear(Color.FromArgb(2,0,0,0));g.DrawImageUnscaled(battery,edge,0);
    g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
    float s=h/36f*cfg.Zoom/100;
    Color ink=cfg.AutoText?(light?Color.Black:Color.White):cfg.Get(1);
    using(var p=Frost.Path(1,1.5f,edge-2,h-3,cfg.Round*h/36f)){
     if(!cfg.NoWidgetBase&&cfg.Glass&&cfg.WidgetClear<100)Frost.Pane(g,p,light?Color.White:Color.FromArgb(12,18,30),cfg.WidgetClear,cfg);
     if(!cfg.NoWidgetBase&&cfg.FxBar)Prism.Wash(g,cfg,p,cfg.Intensity);
    }
    int x=0;
    for(int i=0;i<layout.Count;i++){
     var t=layout[i];float cx=x+t.Width/2f,cy=h/2f;
     if(hot==i)Fill(g,Color.FromArgb(36,ink),x+1,2,t.Width-2,h-4,7*s);
     if(t.Id=="D"||t.Id=="H"){
      string number=Number(state,t.Id,busy),suffix=t.Id=="D"?"DPI":"Гц";
      if(t.Compact){
       Center(g,number,ink,cx,h*.32f,15*s,t.Width-3);
       Center(g,suffix,Color.FromArgb(202,ink),cx,h*.745f,10*s,t.Width-3);
      }else{
       float label=(t.Id=="D"?27:20)*s;
       Center(g,number,ink,cx-label/2,cy,17*s,t.Width-label-7*s);
       Center(g,suffix,Color.FromArgb(205,ink),x+t.Width-label/2-4*s,cy+1*s,12*s,label);
      }
     }else Symbol(g,IconKey(t.Id),ink,cx,cy,16*s);
     x+=t.Width;
     if(i+1==layout.Count||layout[i+1].Id[0]!=t.Id[0])
      using(var line=new Pen(Color.FromArgb(62,ink)))g.DrawLine(line,x-1,h*.28f,x-1,h*.72f);
    }
   }
   return frame;
  }
  public static Bitmap PreviewBar(List<Device> list){
   var layout=MakeTiles(36,408-WidgetWidth());
   int count=Math.Max(1,(408-layout.Sum(t=>t.Width))/WidgetWidth());
   return Combined(list.Take(count).ToList(),WidgetWidth(),36,Light(),-1,layout,new HardwareState{Dpi=new[]{1600,1600},Rate=1000},-1,false);
  }
  readonly System.Threading.EventWaitHandle profileChanged=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\VoltProfile74");
  HardwareState liveState;
  Gear currentGear;
  List<Gear> choices=new List<Gear>();
  bool reading,writingProfile;
  DateTime lastRead=DateTime.MinValue;
  string preferred;
  ContextMenuStrip actions;
  bool MenuOpen{get{return actions!=null&&actions.Visible;}}
  void RedrawTools(){if(!IsDisposed&&!Disposing&&!host.IsDisposed)RefreshStyle();}
  public void ClearReadings(){liveState=null;currentGear=null;choices.Clear();RedrawTools();}
  public async void UpdateReadings(List<Device> data,bool explicitRead){
   if(host.stopping||host.gameBusy||reading||writingProfile||IsDisposed||(!explicitRead&&MenuOpen))return;
   if(!cfg.BarTools.Contains("D")&&!cfg.BarTools.Contains("H")){liveState=null;currentGear=null;return;}
   reading=true;lastRead=DateTime.UtcNow;
   try{
    var reuse=data==null&&currentGear!=null&&currentGear.Path!=null;
    var list=reuse?choices:await Task.Run(()=>Reader.MatchedGears(data??Reader.Scan()).Where(x=>x.Native).OrderByDescending(x=>x.Track!=null).ToList());
    if(IsDisposed)return;
    choices=list;
    var pick=list.FirstOrDefault(x=>Identity(x)==preferred)??list.FirstOrDefault();
    if(pick==null||pick.Track==null&&!explicitRead){liveState=null;currentGear=pick;return;}
    if(currentGear==null||Identity(currentGear)!=Identity(pick))liveState=null;
    currentGear=pick;
    liveState=await Task.Run(()=>Reader.Configure(pick,null,null));
   }catch{liveState=null;}
   finally{reading=false;RedrawTools();if(MenuOpen&&waitingMenu)Populate();}
  }
  static string Identity(Gear g){return g.Path??g.Track??g.Key;}
  void RefreshIfOld(){
   if((DateTime.UtcNow-lastRead).TotalSeconds>5&&!host.busy&&!MenuOpen)UpdateReadings(null,true);
  }
  void RefreshProfile(){
   if(!writingProfile&&!reading&&!MenuOpen&&profileChanged.WaitOne(0))UpdateReadings(null,true);
  }
  bool waitingMenu;
  string openId;
  void RunTool(string id){
   if(id=="S"){try{System.Diagnostics.Process.Start(Path.Combine(Application.StartupPath,"VoltStudio.exe"),"--controls");}catch(Exception e){MessageBox.Show(e.Message,"Volt");}return;}
   if(id.Length==2){
    int cmd=(id[0]=='M'?new[]{12,14,11}:new[]{9,8,10})[id[1]-'0'];
    QuickAudio(host.Handle,0x319,host.Handle,new IntPtr(cmd<<16));return;
   }
   if(actions!=null)actions.Dispose();
   actions=new ContextMenuStrip{ShowImageMargin=false,ShowCheckMargin=true};
   openId=id;
   if(id!="+"&&(liveState==null||(DateTime.UtcNow-lastRead).TotalSeconds>5))UpdateReadings(null,true);
   Populate();
   var pt=Cursor.Position;
   var screen=Screen.FromPoint(pt).Bounds;
   actions.Show(new Point(pt.X,actual.Top<screen.Top+screen.Height/2?actual.Bottom+4:actual.Top-4),actual.Top<screen.Top+screen.Height/2?ToolStripDropDownDirection.BelowLeft:ToolStripDropDownDirection.AboveLeft);
  }
  void Populate(){
   if(actions==null||actions.IsDisposed)return;
   actions.Items.Clear();waitingMenu=false;
   if(openId=="+"){
    foreach(char c in cfg.BarTools){
     string k=c.ToString();
     if(c=='M'||c=='V')for(int i=0;i<3;i++){string sub=k+i;actions.Items.Add(Captions(c)[i],null,delegate{BeginInvoke((Action)(()=>RunTool(sub)));});}
     else actions.Items.Add(Look.ToolLabel(c),null,delegate{BeginInvoke((Action)(()=>RunTool(k)));});
    }
    return;
   }
   var gear=currentGear;var state=liveState;
   bool dpi=openId=="D";
   if(reading||writingProfile){
    actions.Items.Add(reading?"Чтение профиля…":"Запись и проверка…").Enabled=false;
    waitingMenu=true;return;
   }
   if(choices.Count>1){
    var pick=new ToolStripMenuItem("Выбрать мышь");
    foreach(var item in choices){
     var option=new ToolStripMenuItem(item.Name+" · "+item.Link){Checked=item==gear};
     option.Click+=delegate{preferred=Identity(item);liveState=null;UpdateReadings(null,true);};
     pick.DropDownItems.Add(option);
    }
    actions.Items.Add(pick);
   }
   if(gear!=null)actions.Items.Add(gear.Name).Enabled=false;
   if(state==null||gear==null)actions.Items.Add(gear==null?"Нет совместимой мыши":"Нет ответа. Подвигайте мышью.").Enabled=false;
   else if(!dpi&&state.Rate<=0)actions.Items.Add("Частота недоступна для этой мыши").Enabled=false;
   else{
    int n=dpi?state.Dpi.Length/2:Reader.Rates.Length;
    for(int j=0;j<n;j++){
     int i=j,value=dpi?state.Dpi[2*i]:Reader.Rates[i];
     if(value<=0||!dpi&&value>gear.MaxRate)continue;
     string label=value+(dpi?" DPI":" Гц");
     bool active=dpi?i==state.Active:value==state.Rate;
     var option=new ToolStripMenuItem(label){Checked=active};
     if(active)option.Enabled=false;
     if(!active)option.DropDownItems.Add("Применить "+label,null,async delegate{
      if(host.stopping||host.gameBusy||writingProfile||reading||gear!=currentGear||liveState!=state)return;
      var next=state.Copy();if(dpi)next.Active=i;else next.Rate=value;
      writingProfile=true;
      try{
       var actualValue=await Task.Run(()=>Reader.Configure(gear,state,next));
       liveState=actualValue;lastRead=DateTime.UtcNow;if(!IsDisposed)profileChanged.WaitOne(0);
       if((dpi?actualValue.Dpi[2*actualValue.Active]:actualValue.Rate)!=value)throw new IOException();
      }catch{liveState=null;if(!IsDisposed)MessageBox.Show("Мышь не подтвердила настройку. Обновите показания.","Volt");}
      finally{writingProfile=false;RedrawTools();if(MenuOpen&&waitingMenu)Populate();}
     });
     actions.Items.Add(option);
    }
   }
   actions.Items.Add(new ToolStripSeparator());
   actions.Items.Add("Обновить показания",null,delegate{UpdateReadings(null,true);});
   actions.Items.Add("Управление устройствами…",null,delegate{RunTool("S");});
   if(actions.Visible){
    var bounds=Screen.FromRectangle(actual).Bounds;
    actions.Top=actual.Top<bounds.Top+bounds.Height/2?actual.Bottom+4:Math.Max(bounds.Top,actual.Top-4-actions.Height);
   }
  }
 }
}



