using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
partial class Studio{
 List<Gear> gear=new List<Gear>();
 int selectedGear,pageGear;
 bool loading,writing;
 HardwareState original,edit;
 string message="";
 Gear Target{get{return gear.Count==0?null:gear[selectedGear];}}
 bool Pending{get{return original!=null&&!original.Matches(edit);}}
 bool Discard(){return !Pending||MessageBox.Show(this,"Сбросить изменения параметров мыши?","Volt Studio",MessageBoxButtons.YesNo)==DialogResult.Yes;}
 async void OpenControls(){
  tab=11;focus=hover=-1;
  if(!loading&&!Pending)await ScanGear();
  Invalidate();
 }
 async Task ScanGear(){
  if(loading||!Discard())return;
  var saved=Target;queued=false;loading=true;original=edit=null;gear.Clear();selectedGear=pageGear=0;message="Поиск подключённых устройств…";Invalidate();
  try{gear=await Task.Run(()=>Reader.Available());message=gear.Count==0?"Нет доступных устройств":"";}
  catch{message="Не удалось обновить список";}
  loading=false;if(IsDisposed)return;
  if(gear.Count>0){
   int i=saved==null?0:Math.Max(0,gear.FindIndex(x=>x.Key==saved.Key&&x.Path==saved.Path));pageGear=i/5;
   await LoadGear(i,false);
  }else Invalidate();
 }
 async Task LoadGear(int index,bool write){
  if(loading||index<0||index>=gear.Count||(!write&&!Discard()))return;
  selectedGear=index;var model=Target;
  if(!model.Native){original=edit=null;message="";Invalidate();return;}
  writing=write;loading=true;message=write?"Запись и проверка…":"Чтение профиля…";Invalidate();
  var previous=original;var desired=write?edit.Copy():null;
  original=edit=null;
  try{
   original=await Task.Run(()=>Reader.Configure(model,previous,desired));
   edit=original.Copy();message=write&&model.Driver!=null?"Мышь подтвердила DPI":write?(original.Matches(desired)?"Мышь подтвердила изменения":"Часть значений отличается. Проверьте профиль."):"";
  }catch(InvalidOperationException){message="Профиль изменился. Прочитайте заново.";}
  catch{message=write?"Запись не подтверждена. Перечитайте профиль.":"Нет ответа. Подвигайте мышью и повторите.";}
  finally{writing=false;loading=false;if(!IsDisposed)Invalidate();}
 }
 void DevicesLeft(){
  TextAt("Подключённые устройства",32,157,19,bright,true);
  Button(queued?"Изменения":"Обновить",331,150,119,36,async()=>await ScanGear());
  for(int j=0;j<5;j++){
   int i=pageGear*5+j;if(i>=gear.Count)break;
   var device=gear[i];int y=204+j*66;
   bool hot=Zone(32,y,418,58,async()=>{if(loading||i>=gear.Count)return;tab=11;Invalidate();if(i!=selectedGear||edit==null)await LoadGear(i,false);});
   Box(32,y,418,58,hot?Hex("272B32"):tile,12);
   if(i==selectedGear)Box(32,y,418,58,accent,12,true);
   Volt.DeviceIcon(g,device.Kind,i==selectedGear?accent:faint,59,y+29);
   ShortText(device.Name,86,y+6,345,16,bright);
   ShortText((device.Link??"")+"   ·   "+(device.Native?"Профиль мыши":device.Kind=="keyboard"?"Клавиатура":device.Kind=="pad"?"Геймпад":device.Kind=="audio"?"Звук":device.Kind=="mic"?"Микрофон":"Устройство"),86,y+30,341,13,faint);
  }
  if(gear.Count==0)TextAt(message,34,226,15,faint);
  if(gear.Count>5){
   Button("‹",32,548,52,36,()=>{pageGear=Math.Max(0,pageGear-1);Invalidate();});
   TextAt((pageGear+1)+" / "+((gear.Count+4)/5),124,555,14,faint,false,true);
   Button("›",164,548,52,36,()=>{pageGear=Math.Min((gear.Count-1)/5,pageGear+1);Invalidate();});
  }
  Button("Звук и геймпад",251,548,199,36,()=>{tab=14;Invalidate();});
 }
 void ShortText(string value,int x,int y,int w,int size,Color color){
  using(var font=new Font("Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(color))
  using(var fmt=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
   g.DrawString(value,font,b,new RectangleF(x,y,w,size+9),fmt);
 }
 void GearRight(){
  Box(480,147,440,449,Hex("191D24"),18);
  var device=Target;
  if(device==null){TextAt(loading?"Поиск устройств…":"Выберите устройство",505,176,19,bright,true);return;}
  ShortText(device.Name,503,162,394,20,bright);
  if(!device.Native){BasicGear(device);return;}
  if(edit==null){
   TextAt(message,504,237,14,faint);
   if(!loading)Button("Прочитать профиль",504,282,390,40,async()=>{if(device.Driver!=null)await ScanGear();else await LoadGear(selectedGear,false);},true);
   return;
  }
  if(device.Driver!=null){DpiPage(device);return;}
  int slot=edit.Active*2,dpi=edit.Dpi[slot];
  TextAt("Профиль "+edit.Profile+"    /    Уровни DPI",504,199,14,faint);
  int n=edit.Dpi.Length/2,w=396/n;
  for(int j=0;j<n;j++){
   int i=j;
   Button(edit.Dpi[2*i].ToString(),504+i*w,224,w-5,33,()=>{if(edit.Dpi[2*i]>0)edit.Active=i;Invalidate();},i==edit.Active);
  }
  Button("−",504,267,50,36,()=>ChangeDpi(dpi-50));
  Button("+",844,267,50,36,()=>ChangeDpi(dpi+50));
  string label=dpi==edit.Dpi[slot+1]?dpi+" DPI":dpi+" × "+edit.Dpi[slot+1]+" DPI";
  Button(label,563,267,272,36,()=>EnterDpi(dpi));
  TextAt("Частота опроса, Гц",504,315,14,faint);
  var rates=Reader.Rates.Where(x=>x<=device.MaxRate).ToArray();w=396/rates.Length;
  foreach(int rate in rates)Button(rate.ToString(),504+Array.IndexOf(rates,rate)*w,340,w-4,34,()=>{edit.Rate=rate;Invalidate();},edit.Rate==rate);
  if(edit.Debounce>=0){
   TextAt("Задержка клика",504,395,15,bright);
   Button("−",718,387,42,35,()=>{edit.Debounce=Math.Max(0,edit.Debounce-1);Invalidate();});
   TextAt(edit.Debounce+" мс",806,394,15,accent,true,true);
   Button("+",852,387,42,35,()=>{edit.Debounce=Math.Min(20,edit.Debounce+1);Invalidate();});
  }
  if(edit.Lift>0){
   TextAt("Высота отрыва, мм",504,446,15,bright);
   int[] choices={135,1,2};for(int j=0;j<3;j++){
    int v=choices[j];Button(v==135?"0,7":v.ToString(),714+j*62,438,56,35,()=>{edit.Lift=v;Invalidate();},edit.Lift==v);
   }
  }
  TextAt(Pending?"Изменения ещё не записаны":message==""?"Нажмите на число DPI для точного ввода.":message,504,491,14,faint);
  Button("Перечитать",504,536,150,39,async()=>await LoadGear(selectedGear,false));
  Button("Записать в мышь",667,536,227,39,async()=>{if(Pending)await LoadGear(selectedGear,true);},Pending);
 }
 void ChangeDpi(int v){
  v=Math.Max(100,Math.Min(30000,(int)Math.Round(v/50.0)*50));
  edit.Dpi[2*edit.Active]=edit.Dpi[2*edit.Active+1]=v;Invalidate();
 }
 void EnterDpi(int current){
  int max=Target.Driver=="razer"?20000:30000;
  using(var f=new Form{Text="DPI по обеим осям",FormBorderStyle=FormBorderStyle.FixedDialog,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(305,122),BackColor=canvas,MaximizeBox=false,MinimizeBox=false}){
   var input=new NumericUpDown{Minimum=100,Maximum=max,Increment=50,Value=Math.Min(max,Math.Max(100,current)),Location=new Point(18,58),Width=134,Font=new Font("Segoe UI",14)};
   var ok=new Button{Text="Выбрать",DialogResult=DialogResult.OK,Location=new Point(168,56),Size=new Size(120,39),BackColor=accent,FlatStyle=FlatStyle.Flat};
   f.Controls.Add(new Label{Text="100 – "+max+" DPI, шаг 50",ForeColor=bright,Location=new Point(18,18),AutoSize=true});
   f.Controls.Add(input);f.Controls.Add(ok);f.AcceptButton=ok;input.Select(0,input.Text.Length);
   if(f.ShowDialog(this)==DialogResult.OK)ChangeDpi((int)input.Value);
  }
 }
}
partial class Volt{
 public static void DeviceIcon(Graphics g,string type,Color c,float x,float y){Symbol(g,type,c,x,y,23);}
}





