using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
partial class Volt{
 static bool showUsb,rings,colors=true,flyby=true,links;
 static readonly string options=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VoltTray","style.txt");
 static string Glyph(string kind){
  switch(kind){
   case "keyboard":return "\uE765";case "audio":return "\uE7F6";case "mouse":return "\uE962";
   case "pad":return "\uE7FC";case "mic":return "\uE720";case "phone":return "\uE8EA";
   case "speaker":return "\uE7F5";case "buds":return "\uE95A";case "watch":return "\uE823";
   case "pen":return "\uED63";case "battery":return "\uE83F";default:return "\uE702";
  }
 }
 static void Symbol(Graphics g,string type,Color color,float x,float y,float size){
  if(type=="buds"){
   var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/24,size/24);
   Fill(g,color,-11,-9,9,10,4);Fill(g,color,-6,-5,4,15,2);
   Fill(g,color,2,-9,9,10,4);Fill(g,color,2,-5,4,15,2);g.Restore(st);return;
  }
  using(var f=new Font("Segoe Fluent Icons",size,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(color))
  using(var sf=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoClip|StringFormatFlags.NoWrap}){
   g.DrawString(type.StartsWith("@")?type.Substring(1):Glyph(type),f,b,new PointF(x,y),sf);
  }
 }
 static Color Tint(Device d,bool light){
  if(d.Level<0)return light?C("50555D"):C("BBC0C8");
  Color c=cfg.DeviceInk(d);
  if(light&&c.GetBrightness()>.53f)c=Mix(c,Color.Black,36);
  return c;
 }
 void SaveOptions(){
  Persist();
  if(strip!=null)strip.RefreshStyle();
 }
 ToolStripMenuItem Toggle(string label,bool value,Action<bool> apply){
  var opt=new ToolStripMenuItem(label){CheckOnClick=true,Checked=value};
  opt.CheckedChanged+=delegate{apply(opt.Checked);SaveOptions();};return opt;
 }
 void Appearance(){
  var devicesMenu=new ToolStripMenuItem("Устройства");
  menu.Items.Add(devicesMenu);
  menu.Opening+=delegate{
   devicesMenu.DropDownItems.Clear();
   foreach(var d in devices){
    var id=d.Id;var entry=new ToolStripMenuItem(d.Name+"    "+d.Percent){Checked=Current()==d};
    entry.Click+=delegate{Open(id);};devicesMenu.DropDownItems.Add(entry);
   }
   devicesMenu.Enabled=devices.Count>0;
  };
  var style=new ToolStripMenuItem("Вид панели");
  style.DropDownItems.Add(Toggle("Показывать устройства без заряда",showUsb,v=>{showUsb=v;strip.Sync();}));style.DropDownItems.Add(Toggle("Цвет по уровню заряда",colors,v=>colors=v));
  style.DropDownItems.Add(Toggle("Кольцо вокруг значка",rings,v=>{rings=v;if(!v)cfg.ShowPercent=true;}));
  style.DropDownItems.Add(Toggle("Тип подключения",links,v=>links=v));
  style.DropDownItems.Add(Toggle("Карточка при наведении",flyby,v=>flyby=v&&!cfg.SafeTray));
  style.DropDownItems.Add(Toggle("Без подложки на панели",cfg.NoWidgetBase,v=>cfg.NoWidgetBase=v));
  menu.Items.Add(style);
  var tools=new ToolStripMenuItem("Виджеты панели задач");
  foreach(char code in "DHMVS"){
   char key=code;
   tools.DropDownItems.Add(Toggle(Look.ToolLabel(key),cfg.BarTools.Contains(key),on=>{
    cfg.BarTools=on?cfg.BarTools+key:cfg.BarTools.Replace(key.ToString(),"");
    if(on&&(key=='D'||key=='H'))rescan=true;
   }));
  }
  menu.Items.Add(tools);
  menu.Items.Add(Toggle("Без подложки карточки",cfg.NoCardBase,v=>{cfg.NoCardBase=v;PaintCard();}));
 }
 bool floating;
 protected override bool ShowWithoutActivation{get{return floating;}}
 void Peek(string id){
  if(cfg.SafeTray||Quiet||menu.Visible||(Visible&&!floating))return;
  floating=true;selected=id;hover=-1;FitCard();
  var pt=Cursor.Position;var a=Screen.FromPoint(pt).WorkingArea;
  Location=new Point(Math.Max(a.Left+4,Math.Min(pt.X-Width/2,a.Right-Width-10)),pt.Y<a.Top+Height?Math.Max(a.Top,pt.Y+20):Math.Min(a.Bottom-Height-8,pt.Y-Height-12));
  outside=0;if(!Visible)Show();else PaintCard();if(Visible)dismiss.Start();
 }
}








