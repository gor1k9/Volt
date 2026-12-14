using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading.Tasks;
partial class Volt{
 [DllImport("user32.dll",EntryPoint="SendMessageW")]static extern IntPtr QuickAudio(IntPtr h,int id,IntPtr from,IntPtr data);
 static string ToolsFor(Device d){
  if(d==null)return "";
  bool mouse=d.Kind=="mouse";
  bool wl=mouse&&Reader.WlControls(d);
  return new string(cfg.Tools.Where(x=>x=='H'?wl:x=='D'?wl||mouse&&Reader.Capable(d.Source):true).ToArray());
 }
 int ToolsTop(Device d){return d.Level<0?262:cfg.Height()-5;}
 bool toolsBusy;
 ContextMenuStrip chooser;
 static string[] Captions(char key){
  switch(key){
   case 'M':return new[]{"Назад","Пуск / пауза","Далее"};
   case 'V':return new[]{"Тише","Без звука","Громче"};
   default:return new[]{""};
  }
 }
 void QuickDraw(Graphics g,Device d){
  int y=ToolsTop(d);
  foreach(char key in ToolsFor(d)){
   var labels=Captions(key);int pitch=348/labels.Length;
   for(int i=0;i<labels.Length;i++){
    int x=18+i*pitch;
    Fill(g,Color.FromArgb(224,Mix(cfg.Get(0),Ink,13)),x,y,pitch-8,34,10);
    if(labels.Length==1){
     string text=key=='S'?"Управление устройствами":key=='D'?"Уровень DPI":"Частота опроса";
     LabelAt(g,toolsBusy&&key!='S'?"Чтение профиля…":text,x+12,y+6,14,Ink,282,true);
     LabelAt(g,"›",x+306,y+1,21,Ink,20,false,true);
    }else{
     using(var f=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel))
     using(var b=new SolidBrush(Ink))
     using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
      g.DrawString(labels[i],f,b,new RectangleF(x,y,pitch-8,34),sf);
    }
   }
   y+=42;
  }
 }
 bool QuickHit(MouseEventArgs e,bool run){
  var d=Current();if(d==null)return false;
  float x=e.X/scale-18,y=e.Y/scale-ToolsTop(d);
  string keys=ToolsFor(d);
  if(x<0||x>=340||y<0||y>=keys.Length*42||y%42>=34)return false;
  char key=keys[(int)y/42];int pitch=348/Captions(key).Length;
  if(x%pitch>=pitch-8)return false;
  if(!run)return true;
  if(key=='S'){
   Hide();try{System.Diagnostics.Process.Start(Path.Combine(Application.StartupPath,"VoltStudio.exe"),"--controls");}
   catch(Exception ex){MessageBox.Show(ex.Message,"Volt");}
  }else if(key=='M'||key=='V'){
   int cmd=(key=='M'?new[]{12,14,11}:new[]{9,8,10})[(int)x/pitch];
   QuickAudio(Handle,0x319,Handle,new IntPtr(cmd<<16));
  }else if(!toolsBusy)QuickOptions(d,key);
  return true;
 }
 async void QuickOptions(Device device,char key){
  toolsBusy=true;dismiss.Stop();floating=false;Activate();PaintCard();
  try{
   var id=device.Id;
   var gear=await Task.Run(()=>Reader.Available().SingleOrDefault(x=>x.Native&&x.Track==id));
   if(!Visible||IsDisposed||Current()==null||Current().Id!=id)return;
   if(gear==null)throw new IOException();
   var state=await Task.Run(()=>Reader.Configure(gear,null,null));
   if(!Visible||IsDisposed||Current()==null||Current().Id!=id)return;
   if(chooser!=null)chooser.Dispose();
   chooser=new ContextMenuStrip();
   int n=key=='D'?state.Dpi.Length/2:Reader.Rates.Length;
   for(int j=0;j<n;j++){
    int i=j;int value=key=='D'?state.Dpi[2*i]:Reader.Rates[i];
    if(value<=0||key=='H'&&value>gear.MaxRate)continue;
    bool active=key=='D'?i==state.Active:value==state.Rate;
    var opt=new ToolStripMenuItem(value+(key=='D'?" DPI":" Гц")){Checked=active,Enabled=!active};
    opt.Click+=async delegate{
     var next=state.Copy();if(key=='D')next.Active=i;else next.Rate=value;
     if(MessageBox.Show("Записать "+opt.Text+" в профиль "+gear.Name+"?","Volt",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
     try{
      var actual=await Task.Run(()=>Reader.Configure(gear,state,next));
      bool ok=key=='D'?actual.Dpi[actual.Active*2]==value:actual.Rate==value;
      MessageBox.Show(ok?"Устройство подтвердило "+opt.Text:"Значение не подтверждено.","Volt");
     }catch{MessageBox.Show("Запись не подтверждена. Проверьте профиль в Volt Studio.","Volt");}
    };
    chooser.Items.Add(opt);
   }
   var pt=PointToScreen(new Point((int)(24*scale),(int)((ToolsTop(device)+42*ToolsFor(device).IndexOf(key))*scale)));
   Hide();chooser.Show(pt);
  }catch{if(Visible&&!IsDisposed)MessageBox.Show("Не удалось прочитать профиль. Проверьте подключение и повторите.","Volt");}
  finally{toolsBusy=false;if(!IsDisposed)PaintCard();}
 }
}

