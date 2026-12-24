using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
partial class Studio:Form{
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int size);
 static Color Hex(string v){return ColorTranslator.FromHtml("#"+v);}
 static Color canvas=Hex("101114"),tile=Hex("1B1D22"),faint=Hex("A1A7B3"),bright=Hex("F4F5F7"),accent=Hex("85E8C3"),stroke=Hex("31353B");
 Look a=Look.Load();int tab=Home,example,hover=-1,focus=-1;
 float zoom;bool modified;string note="";
 string[] types={"mouse","audio","pad","keyboard","buds","phone","mic","speaker","watch","pen","bt","battery"};
 string[] names={"Мыши","Наушники","Геймпады","Клавиатуры","Вкладыши","Телефоны","Микрофоны","Колонки","Часы","Стилусы","Bluetooth","Другие"};
 string[] samples={"mouse","audio","pad","keyboard","buds"};
 class Hit{public Rectangle Box;public Action Do;}
 List<Hit> zones=new List<Hit>();
 Graphics g;
 Studio(bool test){
  frames.Tick+=delegate{if(WindowState!=FormWindowState.Minimized&&Visible)Invalidate();};
  serviceClock.Tick+=delegate{if(Visible&&WindowState!=FormWindowState.Minimized){string oldState=services.Available;ReadServices();if(serviceStatus!=""||oldState!=services.Available||tab==UpgradePage||tab==RadioPage||tab==GamesPage){serviceStatus="";Invalidate();}}};
  if(!test){InitOverview();ReadServices();Activated+=delegate{ReadServices();Invalidate();};serviceClock.Start();}
  MonitorDevices();LoadProfiles();SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque,true);
  Text="Volt Studio 8.5   •   Настройки интерфейса";BackColor=canvas;DoubleBuffered=false;StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  using(var painter=CreateGraphics())zoom=test?1:Math.Min(painter.DpiX/96f,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-72)/(float)StudioHeight,(Screen.PrimaryScreen.WorkingArea.Width-24)/(float)StudioWidth));
  ClientSize=new Size((int)Math.Ceiling(StudioWidth*zoom),(int)Math.Ceiling(StudioHeight*zoom));
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  FormClosing+=(s,e)=>{if(writing&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;return;}if(e.CloseReason==CloseReason.UserClosing&&!Discard()){e.Cancel=true;return;}if(modified&&e.CloseReason==CloseReason.UserClosing&&MessageBox.Show("Закрыть без сохранения изменений?","Volt Studio",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)e.Cancel=true;};
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);int on=a.Daylight?0:1;DwmSetWindowAttribute(Handle,20,ref on,4);UpdateSurface();}
 readonly Frost surface=new Frost();
 int glassTab;
 void UpdateSurface(){
  if(IsHandleCreated){int dark=a.Daylight?0:1;DwmSetWindowAttribute(Handle,20,ref dark,4);}
  if(IsHandleCreated)surface.Apply(Handle,a.EditorClear==0?1:a.Backdrop(),true);
 }
 void SelectGlass(int n){
  a.Glass=true;a.Material=3;
  a.EditorClear=new[]{23,45,70}[n];a.TileClear=new[]{30,55,80}[n];
  a.CardClear=new[]{20,45,70}[n];a.WidgetClear=new[]{45,70,88}[n];
  a.Sheen=new[]{14,26,34}[n];a.Rim=new[]{15,32,55}[n];a.Glow=new[]{26,50,68}[n];
  Changed();
 }
 void GlassPage(){
  Check("Эффект стекла",32,150,418,a.Glass,()=>a.Glass=!a.Glass);
  for(int j=0;j<3;j++){
   int i=j;Button(new[]{"Матовый","Баланс","Лёгкий"}[j],32+142*j,203,134,35,()=>SelectGlass(i));
   Button(new[]{"Прозрачность","Виджеты","Блики и цвет"}[j],32+142*j,254,134,36,()=>{glassTab=i;Invalidate();},i==glassTab);
  }
  if(glassTab==0){
   Step("Фон редактора",311,a.EditorClear,0,90,5,v=>a.EditorClear=v,"%");
   Step("Внутренние панели",362,a.TileClear,0,100,5,v=>a.TileClear=v,"%");
   Step("Карточка устройства",413,a.CardClear,0,90,5,v=>a.CardClear=v,"%");
   Button("Акрил",32,474,202,36,()=>{a.Material=3;Changed();},a.Material==3);
   Button("Слюда  ·  Mica",246,474,204,36,()=>{a.Material=2;Changed();},a.Material==2);
   Check("Убрать подложку карточки",32,521,418,a.NoCardBase,()=>a.NoCardBase=!a.NoCardBase);
   TextAt("Акрил и Mica меняют только фон редактора.",32,572,14,faint);
  }else if(glassTab==1){
   Step("Прозрачность подложки",311,a.WidgetClear,0,100,5,v=>a.WidgetClear=v,"%");
   Step("Скругление подложки",364,a.Round,2,18,1,v=>a.Round=v," пкс");
   Step("Непрозрачность виджетов",417,a.Alpha,50,100,5,v=>a.Alpha=v,"%");
   Check("Общая подложка для всех устройств",32,473,418,a.PanelGroup,()=>a.PanelGroup=!a.PanelGroup);
   Check("Убрать подложку виджетов",32,525,418,a.NoWidgetBase,()=>a.NoWidgetBase=!a.NoWidgetBase);

  }else{
   Step("Блик",311,a.Sheen,0,100,5,v=>a.Sheen=v,"%");
   Step("Яркость кромки",362,a.Rim,0,100,5,v=>a.Rim=v,"%");
   Step("Свечение редактора",413,a.Glow,0,100,5,v=>a.Glow=v,"%");
   bool hot=Zone(32,475,418,58,()=>{using(var dlg=new ColorDialog{FullOpen=true,Color=a.GlassColor()})if(dlg.ShowDialog(this)==DialogResult.OK){a.Ice=(dlg.Color.ToArgb()&0xffffff).ToString("X6");Changed();}});
   Box(32,475,418,58,hot?Hex("272B32"):tile);Box(47,488,32,32,a.GlassColor(),9);
   TextAt("Оттенок стекла",91,492,15,bright,true);TextAt("#"+a.Ice,355,494,13,faint);
   TextAt("Нажмите на образец, чтобы выбрать цвет.",32,553,14,faint);
  }
 }
 void TextAt(string text,float x,float y,float size,Color color,bool bold=false,bool center=false){
  using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(color))
  using(var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=center?StringAlignment.Center:StringAlignment.Near,FormatFlags=StringFormatFlags.NoWrap|StringFormatFlags.NoClip})
   g.DrawString(text,f,b,new PointF(x,y),fmt);
 }
 void Box(int x,int y,int w,int h,Color c,int r=10,bool outline=false){
  if(a.Daylight&&!outline){
   if(c==Hex("191D24")||c==Hex("25282E")||c==Hex("32363F"))c=tile;
   if(c==Hex("272B32"))c=Hex("D2EAFE");
   if(c==Hex("454A55"))c=Hex("9BB8CE");
  }
  if(!a.Daylight&&a.Glass&&!outline&&w>60&&h>25&&(c==tile||c==Hex("191D24")||c==Hex("25282E")||c==Hex("32363F")||c==Hex("272B32"))){
   using(var pane=Frost.Path(x,y,w,h,r))Frost.Pane(g,pane,c,a.TileClear,a);return;
  }
  int d=Math.Min(Math.Min(w,h),r*2);
  using(var p=new GraphicsPath()){
   p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
   if(outline){using(var pen=new Pen(c,1.5f))g.DrawPath(pen,p);}else using(var b=new SolidBrush(c))g.FillPath(b,p);
  }
 }
 bool Zone(int x,int y,int w,int h,Action action){zones.Add(new Hit{Box=new Rectangle(x,y,w,h),Do=action});return zones.Count-1==hover;}
 static double LightChannel(byte component){
  double c=component/255d;
  return c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4);
 }
 static Color ButtonInk(Color fill){
  double y=.2126*LightChannel(fill.R)+.7152*LightChannel(fill.G)+.0722*LightChannel(fill.B);
  return y>.18?Hex("080D13"):Color.White;
 }
 void Button(string text,int x,int y,int w,int h,Action action,bool on=false){
  bool hot=Zone(x,y,w,h,action);var fill=on?(hot?BlendInk(accent,Color.White,16):accent):Surface(hot?16:9);Box(x,y,w,h,fill,10);
  TextAt(text,x+w/2,y+(h-20)/2,14,on?ButtonInk(fill):bright,true,true);
 }
 void Check(string label,int x,int y,int w,bool value,Action toggle){
  bool hot=Zone(x,y,w,42,()=>{toggle();Changed();});
  Box(x,y,w,42,hot?Hex("272B32"):tile,9);TextAt(label,x+12,y+10,14,bright);
  Box(x+w-50,y+11,37,20,value?accent:Hex("454A55"),10);
  Box(x+w-(value?33:47),y+14,14,14,a.Daylight?Color.White:value?canvas:bright,7);
 }
 void Changed(){UpdateSurface();dirty=true;modified=true;note="Есть изменения";Invalidate();}
 void Preset(int i){a.Paint=Look.Palettes[i].Split(' ');Changed();}
 void Pick(int i){
  using(var dlg=new ColorDialog{FullOpen=true,Color=a.Get(i)}){
   if(dlg.ShowDialog(this)!=DialogResult.OK)return;
   a.Paint[i]=(dlg.Color.ToArgb()&0xffffff).ToString("X6");Changed();
  }
 }
 void Step(string label,int y,int val,int min,int max,int step,Action<int> change,string unit){
  TextAt(label,32,y+7,15,bright);
  Button("−",280,y,36,35,()=>{change(Math.Max(min,val-step));Changed();});
  TextAt(val+unit,365,y+6,15,accent,true,true);
  Button("+",414,y,36,35,()=>{change(Math.Min(max,val+step));Changed();});
 }
 void Palette(){
  TextAt("Палитра",32,155,21,bright,true);
  Button("Цвета интерфейса",264,148,186,36,()=>{tab=10;Invalidate();});
  string[] titles={"Графит","Снег","Ирис","Океан"};
  for(int j=0;j<4;j++){
   int i=j,x=32+i*107;var colors=Look.Palettes[i].Split(' ');
   bool active=a.Paint.SequenceEqual(colors);bool hot=Zone(x,197,97,76,()=>Preset(i));
   Box(x,197,97,76,Hex(colors[0]),12);
   for(int k=0;k<3;k++)Box(x+13+k*18,211,12,12,Hex(colors[k+2]),6);
   TextAt(titles[i],x+13,235,14,Hex(colors[1]),true);
   Box(x,197,97,76,active?accent:hot?faint:stroke,12,true);
  }
  TextAt("Нажмите на цвет, чтобы изменить его",32,292,14,faint);
  string[] labels={"Фон карточки","Текст карточки","Высокий заряд","Средний заряд","Низкий заряд","Зарядка"};
  for(int j=0;j<6;j++){
   int i=j,x=32+(j%2)*214,y=324+(j/2)*64;
   bool hot=Zone(x,y,204,56,()=>Pick(i));Box(x,y,204,56,hot?Hex("272B32"):tile);
   Box(x+13,y+12,32,32,a.Get(i),9);Box(x+13,y+12,32,32,stroke,9,true);
   TextAt(labels[i],x+57,y+6,14,bright);TextAt("#"+a.Paint[i],x+57,y+27,12,faint);
  }
  Step("Порог низкого заряда",529,a.Threshold,5,35,5,v=>a.Threshold=v,"%");
  TextAt("Средний заряд — до "+(a.Threshold*2)+"%. Выше — высокий.",32,573,13,faint);
 }
 void Blocks(){
  TextAt("Состав карточки",32,155,21,bright,true);
  TextAt("Перетащите строку или используйте стрелки.",32,191,14,faint);
  string[] captions={"Оставшееся время","Полоска заряда","Подключение","График и прогноз"};
  for(int j=0;j<4;j++){
   int i=j,y=228+54*i;char key=a.Order[i];
   Check(captions["TBIG".IndexOf(key)],32,y,317,a.Has(key),()=>a.Hidden=a.Has(key)?a.Hidden+key:a.Hidden.Replace(key.ToString(),""));
   if(i>0)Button("↑",358,y,42,42,()=>Swap(i,i-1));
   if(i<3)Button("↓",408,y,42,42,()=>Swap(i,i+1));
  }
  Check("Время обновления рядом с процентом",32,449,418,a.Stamp,()=>a.Stamp=!a.Stamp);
  Button("Кнопки периода",32,498,199,34,()=>{a.PeriodButtons=!a.PeriodButtons;Changed();},a.PeriodButtons);
  Button(a.Forecast?"Прогноз включён":"Прогноз выключен",240,498,210,34,()=>{a.Forecast=!a.Forecast;Changed();},a.Forecast);
  for(int j=0;j<4;j++){int i=j;Button(new[]{"±12 ч","1 час","24 часа","7 дней"}[i],32+107*i,536,97,40,()=>{a.Period=i;Changed();},a.Period==i);}
 }
 void Swap(int i,int j){var arr=a.Order.ToCharArray();var tmp=arr[i];arr[i]=arr[j];arr[j]=tmp;a.Order=new string(arr);focus=-1;Changed();}
 void Widgets(){
  Button("Frost · эффекты",32,149,204,36,()=>{tab=-3;Invalidate();});
  Button("+ Управление",245,149,205,36,()=>{tab=-2;Invalidate();},true);
  Check("Цвет процентов по уровню заряда",32,202,418,a.Colors,()=>a.Colors=!a.Colors);
  Check("Кольцо заряда вокруг значка",32,252,418,a.Rings,()=>{a.Rings=!a.Rings;if(!a.Rings)a.ShowPercent=true;});
  Check("Значок типа подключения",32,302,418,a.Links,()=>a.Links=!a.Links);
  Check("Карточка при наведении",32,352,418,a.CardHover,()=>a.CardHover=!a.CardHover);
  Check("Цвет значков по теме Windows",32,402,418,a.AutoText,()=>a.AutoText=!a.AutoText);
  Step("Размер виджетов",472,a.Zoom,80,115,5,v=>a.Zoom=v,"%");
  Step("Сдвиг влево",523,a.Offset,0,160,10,v=>a.Offset=v," пкс");
 }
 void Devices(){
  TextAt("Устройства на панели",32,155,21,bright,true);
  TextAt("Скрытые устройства останутся в меню Volt.",32,191,14,faint);
  for(int j=0;j<types.Length;j++){
   int i=j;string id=types[i];
   Check(names[i],32+(j%2)*214,224+48*(j/2),204,a.Allows(id),()=>{
    var set=new HashSet<string>(a.Disabled.Split(',').Where(x=>x!=""));
    if(!set.Add(id))set.Remove(id);a.Disabled=string.Join(",",set);
   });
  }
  Check("Показывать устройства без данных о заряде",32,527,418,a.Usb,()=>a.Usb=!a.Usb);
 }


 Volt exampleCard;
 Bitmap cardCache,barCache;
 bool dirty=true,lightBar;
 int renders;
 string[] slots={"Основной","Игры","Работа"};
 Look[] saved=new Look[3];
 string ProfileFile(int n){return Path.Combine(Look.Root,"preset-"+n+".json");}
 void LoadProfiles(){
  for(int i=0;i<3;i++)try{saved[i]=Look.Parse(File.ReadAllText(ProfileFile(i)));}catch{saved[i]=null;}
 }
 Look previewLook;
 int cacheEffect=-2;
 void Cache(int effect=-1){
  if(!dirty&&cardCache!=null&&effect==cacheEffect){
   if(previewLook.Atmosphere!=0||a.Motion!=0&&(a.FxMeter||a.FxCard))exampleCard.RepaintExample(cardCache);
   if(effect<0&&a.Motion!=0&&a.FxBar){if(barCache!=null)barCache.Dispose();barCache=Volt.SampleBar(a);}
   return;
  }
  if(exampleCard!=null)exampleCard.Dispose();
  cacheEffect=effect;
  previewLook=effect<0?a:a.ForEffect(effect);
  exampleCard=Volt.MakeExample(previewLook,samples[example],new[]{73,28,9,47,82}[example],example==3);
  var card=exampleCard.ExampleBitmap();
  var bar=effect<0?Volt.SampleBar(a):null;
  lightBar=Volt.IsLight();
  if(cardCache!=null)cardCache.Dispose();
  if(barCache!=null)barCache.Dispose();
  cardCache=card;barCache=bar;dirty=false;renders++;
 }
 protected override void Dispose(bool disposing){
  if(disposing){if(exampleCard!=null)exampleCard.Dispose();serviceClock.Dispose();overviewClock.Dispose();changes.Dispose();frames.Dispose();if(sky!=null)sky.Dispose();surface.Dispose();if(cardCache!=null)cardCache.Dispose();if(barCache!=null)barCache.Dispose();}
  base.Dispose(disposing);
 }
 void HoverAt(int next){
  if(next==hover)return;
  int old=hover;hover=next;
  if(tab==-3)Invalidate();
  Cursor=next<0?Cursors.Default:Cursors.Hand;
  foreach(int i in new[]{old,next})if(i>=0&&i<zones.Count){
   Rectangle r=zones[i].Box;
   Invalidate(new Rectangle((int)((r.X+Rail)*zoom)-5,(int)((r.Y+TopInset)*zoom)-5,(int)(r.Width*zoom)+12,(int)(r.Height*zoom)+12));
  }
 }
 void Details(){
  Button("Эффекты",32,148,202,38,()=>{tab=-1;Invalidate();});
  Button("Индикатор заряда",244,148,206,38,()=>{tab=9;Invalidate();},true);
  Check("Цветной процент",32,203,204,a.AccentNumber,()=>a.AccentNumber=!a.AccentNumber);
  Check("Иконка в заголовке",246,203,204,a.LabelIcon,()=>a.LabelIcon=!a.LabelIcon);
  Check("Сегменты полоски",32,254,204,a.Segments,()=>{a.Segments=!a.Segments;a.Shape=a.Segments?1:0;});
  Check("Сетка графика",246,254,204,a.Grid,()=>a.Grid=!a.Grid);
  Check("Рамка карточки",32,305,204,a.Border,()=>a.Border=!a.Border);
  Check("Без подложки",246,305,204,a.NoCardBase,()=>a.NoCardBase=!a.NoCardBase);
  Step("Размер процента",367,a.NumberSize,30,50,2,v=>a.NumberSize=v," пкс");
  Step("Толщина полоски",421,a.BarSize,4,16,2,v=>a.BarSize=v," пкс");
  Step("Толщина линии графика",475,a.LineSize,1,5,1,v=>a.LineSize=v," пкс");
  Step("Скругление углов",529,a.Radius,2,30,2,v=>a.Radius=v," пкс");
 }
 void BarOptions(){
  TextAt("Стиль панели",32,155,21,bright,true);
  Check("Только значки с кольцом заряда",32,201,418,!a.ShowPercent,()=>{a.ShowPercent=!a.ShowPercent;if(!a.ShowPercent)a.Rings=true;});
  Check("Жирные цифры",32,253,418,a.Strong,()=>a.Strong=!a.Strong);
  Check("Разделители между устройствами",32,305,418,a.Separators,()=>a.Separators=!a.Separators);
  Check("Сначала устройства с низким зарядом",32,357,418,a.SortLow,()=>a.SortLow=!a.SortLow);
  Step("Расстояние между значками",425,a.Gap,0,24,2,v=>a.Gap=v," пкс");
  Step("Непрозрачность панели",480,a.Alpha,50,100,5,v=>a.Alpha=v,"%");
  TextAt("При наведении доступна полная карточка,",32,539,14,faint);
  TextAt("если эта функция включена во вкладке «Виджеты».",32,561,14,faint);
 }
 void Motion(){
  TextAt("Поведение",32,155,21,bright,true);
  Check("Скрывать в полноэкранном режиме",32,204,418,a.HideFull,()=>a.HideFull=!a.HideFull);
  Check("Карточка при наведении",32,257,418,a.CardHover,()=>a.CardHover=!a.CardHover);
  Step("Задержка при наведении",325,a.Delay,100,1500,50,v=>a.Delay=v," мс");
  Step("Интервал проверки заряда",387,a.Seconds,5,120,5,v=>a.Seconds=v," с");
  Step("Допустимые пропуски",449,a.Grace,0,3,1,v=>a.Grace=v,"");
  TextAt("Если устройство не ответило, Volt сохраняет последнее",32,510,14,faint);
  TextAt("показание до "+(a.Grace*a.Seconds)+" с после пропуска. Новые точки",32,534,14,faint);
  TextAt("графика появятся только после ответа устройства.",32,558,14,faint);
 }
 void StoreProfile(int i){
  if(saved[i]!=null&&MessageBox.Show("Заменить профиль «"+slots[i]+"» текущими настройками?","Volt Studio",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  try{
   string json=new JavaScriptSerializer().Serialize(a);Directory.CreateDirectory(Look.Root);
   File.WriteAllText(ProfileFile(i),json);saved[i]=Look.Parse(json);
   note="Профиль «"+slots[i]+"» сохранён";Invalidate();
  }catch(Exception ex){MessageBox.Show(ex.Message,"Volt Studio");}
 }
 void Transfer(bool write){
  using(FileDialog dlg=write?(FileDialog)new SaveFileDialog():new OpenFileDialog()){
   dlg.Filter="Профиль Volt (*.json)|*.json";dlg.DefaultExt="json";dlg.RestoreDirectory=true;
   if(write)dlg.FileName="Volt-style.json";
   if(dlg.ShowDialog(this)!=DialogResult.OK)return;
   try{
    if(write){File.WriteAllText(dlg.FileName,new JavaScriptSerializer().Serialize(a));note="Профиль экспортирован";Invalidate();}
    else{
     if(new FileInfo(dlg.FileName).Length>65536)throw new FormatException();
     a=Look.Parse(File.ReadAllText(dlg.FileName));Changed();
    }
   }catch(Exception ex){MessageBox.Show(write?ex.Message:"Не удалось открыть профиль. Выберите JSON-файл Volt Studio.","Volt Studio");}
  }
 }
 void Profiles(){
  TextAt("Профили",32,155,21,bright,true);
  TextAt("Сохраните несколько вариантов настроек.",32,191,14,faint);
  for(int j=0;j<3;j++){
   int i=j,y=229+i*78;var p=saved[i];
   Box(32,y,418,67,tile);
   TextAt(slots[i],46,y+9,15,bright,true);
   if(p==null)TextAt("Пусто",46,y+33,13,faint);
   else{
    for(int k=0;k<6;k++)Box(46+k*18,y+37,13,13,p.Get(k),7);
    Button("Выбрать",210,y+15,98,36,()=>{a=Look.Parse(new JavaScriptSerializer().Serialize(p));Changed();});
   }
   Button("Сохранить",318,y+15,119,36,()=>StoreProfile(i));
  }
  Button("Импорт из JSON",32,481,202,42,()=>Transfer(false));
  Button("Экспорт в JSON",246,481,204,42,()=>Transfer(true));
  TextAt("После выбора профиля нажмите «Применить».",32,546,14,faint);
 }
 void Preview(){
  Cache();
  Box(480,147,440,449,Hex("191D24"),18);
  TextAt("ПРЕДПРОСМОТР",502,164,12,faint,true);
  Button(new[]{"Мышь","Наушники","Геймпад","Клавиатура","Вкладыши"}[example]+"  ›",751,155,146,32,()=>{example=(example+1)%5;dirty=true;Invalidate();});
  var b=cardCache;
  float k=Math.Min(1,305f/b.Height);
  int w=(int)(b.Width*k),h=(int)(b.Height*k);
  g.DrawImage(b,700-w/2,195+(305-h)/2,w,h);
  Box(492,511,416,46,lightBar?Hex("F4F4F4"):Hex("0B0D10"),10);
  if(barCache==null)TextAt("Примеры виджетов скрыты",700,524,14,lightBar?canvas:faint,false,true);
  else{
   int bw=Math.Min(barCache.Width,408);
   using(var attr=new System.Drawing.Imaging.ImageAttributes()){
    var m=new System.Drawing.Imaging.ColorMatrix();m.Matrix33=a.Alpha/100f;attr.SetColorMatrix(m);
    g.DrawImage(barCache,new Rectangle(700-bw/2,516,bw,36),0,0,barCache.Width,36,GraphicsUnit.Pixel,attr);
   }
  }
  TextAt("Демонстрационные данные",700,566,13,faint,false,true);
 }
 void Apply(){
  try{
   if(Math.Abs(a.Get(0).GetBrightness()-a.Get(1).GetBrightness())<.2f&&MessageBox.Show("Текст сливается с фоном. Сохранить эти цвета?","Volt Studio",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   a.Save();modified=false;note="Настройки сохранены";Invalidate();
  }catch(Exception e){MessageBox.Show(e.Message,"Volt Studio");}
 }

 void MouseGuide(){tab=6;focus=hover=-1;Invalidate();}
 void PowerPage(){
  Box(480,147,440,449,Hex("191D24"),18);
  TextAt("Проверка заряда мыши",504,169,22,bright,true);
  TextAt("Рекомендуемые настройки Volt",504,205,15,faint);
  string[] titles={"Интервал проверки заряда","Допустимые пропуски","Задержка при наведении"};
  string[] values={"60 с","2","350 мс"};
  for(int i=0;i<3;i++){
   int y=244+i*47;
   TextAt(titles[i],504,y,15,bright);
   TextAt(values[i],856,y-1,16,accent,true,true);
   using(var pen=new Pen(stroke))g.DrawLine(pen,504,y+33,894,y+33);
  }
  Button("Подставить рекомендации",504,397,392,40,()=>{a.Seconds=60;a.Grace=2;a.Delay=350;Changed();note="Проверьте значения слева и нажмите «Применить».";},true);
  TextAt("Нужны более редкие проверки?",504,462,15,bright,true);
  TextAt("Выберите 120 с — Volt будет запрашивать заряд",504,490,14,faint);
  TextAt("раз в две минуты для всех устройств.",504,512,14,faint);
  Button("Выбрать 120 с",504,545,183,34,()=>{a.Seconds=120;Changed();});
 }
 void PaintStudio(Graphics graph){
  zones.Clear();g=graph;SetTheme();
  overviewClock.Enabled=liveEnabled&&Visible&&(tab==Home||tab==PerDevice);
  frames.Enabled=Visible&&(HoveringEffect()&&!SystemInformation.HighContrast||a.Atmosphere!=0||a.Winter||tab==12||a.Moving()||tab==-1&&a.Motion!=0);
  bool active=a.Glass&&surface.Enabled;
  g.Clear(active?Color.FromArgb(255*(100-a.EditorClear)/100,canvas):canvas);
  g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=a.Glass?TextRenderingHint.AntiAliasGridFit:TextRenderingHint.ClearTypeGridFit;
  g.ScaleTransform(zoom,zoom);g.TranslateTransform(Rail,TopInset);
  if(a.Daylight||a.Glass||a.Winter||a.Atmosphere!=0)Sky();
  if(a.FxStudio)using(var wash=Frost.Path(0,-TopInset,948,StudioHeight,3))Prism.Wash(g,a,wash,a.Intensity);

  DrawSidebar();
  bool service=tab==GamesPage||tab==RadioPage||tab==UpgradePage;
  if(service)ServicesPage();else if(tab==PerDevice)DeviceColors();else if(tab==Home)Overview();else if(tab==-3)FrostPage();else if(tab==-1)FxPage();else if(tab==-2)QuickPage();else if(tab==0)Palette();else if(tab==1)Blocks();else if(tab==2)Widgets();else if(tab==3)Devices();else if(tab==4)Details();else if(tab==5)BarOptions();else if(tab==6)Motion();else if(tab==7)Profiles();else if(tab==9)MeterPage();else if(tab==10)ThemePage();else if(tab>=11)DevicesLeft();else GlassPage();
  if(tab!=Home&&tab!=-3&&!service){if(tab==6)PowerPage();else if(tab==11)GearRight();else if(tab>=12)MediaPage();else Preview();}
  using(var pen=new Pen(Color.FromArgb(32,bright)))g.DrawLine(pen,32,624,916,624);
  Button("Сброс темы",32,654,132,44,()=>{
   if(MessageBox.Show(this,"Вернуть исходное оформление? Для сохранения нажмите «Применить».","Volt",MessageBoxButtons.YesNo)==DialogResult.Yes){a=new Look();Changed();}
  });
  OverviewText(tab>=11?"Параметры мыши сохраняются отдельно.":note==""?"Изменения сохраняются по кнопке «Применить».":note,184,666,440,14,modified?accent:faint);
  Button(tab>=11?"Отмена темы":"Отменить",637,654,118,44,()=>{a=Look.Load();UpdateSurface();dirty=true;modified=false;note="";Invalidate();});
  Button(tab>=11?"Сохранить тему":"Применить",767,654,153,44,Apply,true);
  if(focus>=0&&focus<zones.Count){var r=zones[focus].Box;Box(r.X-3,r.Y-3,r.Width+6,r.Height+6,bright,11,true);}
 }
 protected override void OnPaint(PaintEventArgs e){surface.Paint(e,ClientSize,PaintStudio);}
 int At(MouseEventArgs e){return zones.FindIndex(z=>z.Box.Contains((int)(e.X/zoom)-Rail,(int)(e.Y/zoom)-TopInset));}
 protected override void OnMouseMove(MouseEventArgs e){HoverAt(At(e));DragHint(e);}
 protected override void OnMouseLeave(EventArgs e){HoverAt(-1);}
 int pressed=-1;
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left)return;
  Update();
  dragRow=RowAt(e);pressed=At(e);HoverAt(pressed);
 }
 protected override void OnDeactivate(EventArgs e){EndDrag();pressed=-1;base.OnDeactivate(e);}
 protected override void OnMouseUp(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left)return;
  int i=pressed;pressed=-1;
  int from=dragRow,to=RowAt(e);EndDrag();
  if(from>=0&&to>=0&&from!=to){
   if(tab==1)a.Order=Reorder(a.Order,from,to);
   else if(onBar)a.BarTools=Reorder(a.BarTools,from,to);
   else a.Tools=Reorder(a.Tools,from,to);
   focus=-1;Changed();return;
  }
  if(i<0||At(e)!=i)return;
  focus=-1;
  zones[i].Do();
  if(!IsDisposed){Update();HoverAt(At(e));}
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys k){
  if(k==(Keys.Control|Keys.Down)||k==(Keys.Control|Keys.Up)){
   Navigate(Routes[(SideIndex()+Routes.Length+(k==(Keys.Control|Keys.Down)?1:-1))%Routes.Length]);return true;
  }
  if(k==Keys.Escape){Close();return true;}
  if(k==(Keys.Control|Keys.S)){Apply();return true;}
  if((k==Keys.Tab||k==(Keys.Shift|Keys.Tab))&&zones.Count>0){focus=(focus+(k==Keys.Tab?1:-1)+zones.Count)%zones.Count;Invalidate();return true;}
  if((k==Keys.Enter||k==Keys.Space)&&focus>=0&&focus<zones.Count){zones[focus].Do();Update();return true;}
  return base.ProcessCmdKey(ref msg,k);
 }
 [STAThread] static void Main(string[] args){
  SetProcessDPIAware();Application.EnableVisualStyles();
  if(args.Contains("--test")){
   var legacy=Look.Parse("{\"Hover\":true}");
   if(legacy.UseHover(true)||!legacy.UseHover(false))throw new Exception("Legacy hover defaults");
   legacy.HoverWin10=true;
   if(!legacy.UseHover(true))throw new Exception("Windows 10 hover opt-in");
   Volt.CheckPopupPolicy();Volt.CheckFrost();if(Reorder("DHM",0,2)!="HMD")throw new Exception("Drag");
   using(var f=new Studio(true)){
    if(ButtonInk(Color.Cyan).R>32||ButtonInk(Color.Navy).R<224)throw new Exception("Button contrast");
    f.live=Volt.TestOverview();
    var demo=f.live.Items[0];
    demo.Minutes=Enumerable.Range(0,481).Select(k=>1440-k*3).ToArray();
    demo.Levels=Enumerable.Range(0,481).Select(k=>100-(int)(k*.09+Math.Min(k,48)*.1)).ToArray();
    f.live.Items.Add(OverviewItem.From(new Device{Id="keyboard",Name="YING 75",Kind="keyboard",Link="2,4 ГГц",Level=84},null));
    f.live.Items.Add(OverviewItem.From(new Device{Id="headset",Name="Наушники",Kind="audio",Link="Bluetooth",Level=16},null));
    f.TestSidebar();
    using(var bitmap=new Bitmap(StudioWidth,StudioHeight))using(var graphics=Graphics.FromImage(bitmap)){
     f.PaintStudio(graphics);
     f.zones.First(z=>z.Box.X==502&&z.Box.Y==481).Do();
     if(f.a.FirstDevice!="test")throw new Exception("Pin");
     f.PaintStudio(graphics);
     f.zones.First(z=>z.Box.X==702&&z.Box.Y==481).Do();
     if(!f.a.Excluded.Contains("test")||f.a.FirstDevice!="")throw new Exception("Hide");
     f.live=null;f.PaintStudio(graphics);f.a=new Look();f.dirty=true;
    }
    for(int i=0;i<8;i++){f.tab=i;f.example=i%5;f.dirty=true;if(i==4){f.a.Segments=true;f.a.Grid=true;f.a.AccentNumber=true;}if(i==5){f.a.Rings=true;f.a.Separators=true;f.a.Strong=true;}using(var b=new Bitmap(StudioWidth,StudioHeight))using(var g=Graphics.FromImage(b)){f.PaintStudio(g);b.Save("Studio"+i+".png");}}
    f.tab=8;f.example=0;f.dirty=true;
    for(int i=0;i<3;i++){f.glassTab=i;using(var b=new Bitmap(StudioWidth,StudioHeight))using(var g=Graphics.FromImage(b)){f.PaintStudio(g);b.Save("Glass"+i+".png");}}
    f.a=new Look();f.a.Glass=true;f.a.CardClear=24;f.a.Glow=24;f.a.TileClear=30;f.a.Winter=true;f.a.Shape=2;f.a.Gradient=true;f.a.Segments=false;f.a.Hidden="";f.a.Digits=2;
    f.message="Подключите устройство";
    foreach(int page in new[]{-3,-2,9,10,11,12}){f.tab=page;f.dirty=true;using(var b=new Bitmap(StudioWidth,StudioHeight))using(var g=Graphics.FromImage(b)){f.PaintStudio(g);b.Save("New"+page+".png");}}
    f.a.Winter=false;f.a.Shape=0;f.a.Digits=0;
    f.MouseGuide();
    using(var b=new Bitmap(StudioWidth,StudioHeight))using(var g=Graphics.FromImage(b)){f.PaintStudio(g);}
    f.zones.First(z=>z.Box.X==504&&z.Box.Y==397).Do();
    if(f.a.Seconds!=60||f.a.Grace!=2||f.a.Delay!=350||!f.modified)throw new Exception("Recommendation");
    f.zones.First(z=>z.Box.X==504&&z.Box.Y==545).Do();
    if(f.a.Seconds!=120||f.a.Grace!=2||f.a.Delay!=350)throw new Exception("Interval");
    Console.WriteLine("Both suggestions OK");f.tab=7;f.dirty=false;
    int was=f.renders;
    using(var buffer=new Bitmap(StudioWidth,StudioHeight))for(int j=0;j<100;j++){f.hover=j%8;using(var g=Graphics.FromImage(buffer))f.PaintStudio(g);}
    if(was!=f.renders)throw new Exception("Cache missed");
    Console.WriteLine("100 redraws, 0 preview rebuilds");
    f.a.PeriodButtons=true;f.a.Order="GITB";f.a.Hidden="BT";f.a.Links=true;f.a.Rings=true;f.a.Zoom=115;
    using(var b=Volt.Example(f.a,"pad",9,false)){if(b.Height!=359)throw new Exception();b.Save("Order.png");}
    for(int i=0;i<16;i++){f.a.Hidden=new string("TBIG".Where((c,j)=>(i&(1<<j))!=0).ToArray());using(var b=Volt.Example(f.a,"audio",83,true)){if(b.Height!=f.a.Height())throw new Exception();}}
   }return;
  }
  bool first;
  using(var ev=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\VoltStudio4",out first)){
   bool tips=args.Contains("--mouse"),controls=args.Contains("--controls");
   using(var gearEvent=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\VoltGear73"))
   using(var guide=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\VoltMouseGuide51")){
   if(!first){if(tips)guide.Set();else if(controls)gearEvent.Set();else ev.Set();return;}
   using(var f=new Studio(false)){
    if(tips)f.MouseGuide();else if(args.Contains("--glass"))f.tab=8;
    var handle=f.Handle;
    var toGuide=System.Threading.ThreadPool.RegisterWaitForSingleObject(guide,(s,t)=>{if(!f.IsDisposed)f.BeginInvoke((Action)(()=>{f.MouseGuide();f.WindowState=FormWindowState.Normal;f.Activate();}));},null,-1,false);
    var watch=System.Threading.ThreadPool.RegisterWaitForSingleObject(ev,(s,t)=>{if(!f.IsDisposed)f.BeginInvoke((Action)(()=>{f.WindowState=FormWindowState.Normal;f.Activate();}));},null,-1,false);
    Action openGear=()=>{f.WindowState=FormWindowState.Normal;f.Activate();f.OpenControls();};
    if(controls)f.Shown+=delegate{openGear();};
    var toGear=System.Threading.ThreadPool.RegisterWaitForSingleObject(gearEvent,(s,t)=>{if(!f.IsDisposed)f.BeginInvoke(openGear);},null,-1,false);
    Application.Run(f);toGear.Unregister(null);watch.Unregister(null);toGuide.Unregister(null);
    }
   }
  }
 }
}


















