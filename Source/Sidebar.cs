using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Collections.Generic;

enum StudioAction { Diagnose, SaveGame, RemoveGame, Ble, G435, Daily, Check, Back, Refresh }
partial class Volt {
 internal static string SignalName(StudioAction key){return @"Local\VoltStudio82-"+key;}
 EventWaitHandle[] signals;
 ToolStripMenuItem signalItem,skipItem,dailyItem;
 bool servicing;
 void ListenStudio(){
  signals=Enum.GetValues(typeof(StudioAction)).Cast<StudioAction>().Select(k=>new EventWaitHandle(false,EventResetMode.AutoReset,SignalName(k))).ToArray();
 }
 void ServiceStudio(){
  if(signals==null||servicing||menu.Visible||stopping)return;
  int i=WaitHandle.WaitAny(signals,0);
  if(i==WaitHandle.WaitTimeout)return;
  servicing=true;
  try{
   switch((StudioAction)i){
    case StudioAction.Diagnose:Diagnostics();break;
    case StudioAction.SaveGame:strip.SaveRule();break;
    case StudioAction.RemoveGame:
     if(optionsLocal.Games.Count==0){MessageBox.Show("Нет сохранённых профилей игр.","Volt");break;}
     var list=new ContextMenuStrip();
     foreach(var game in optionsLocal.Games){
      var rule=game;
      string label=Path.GetFileName(rule.Exe)+" · "+rule.Model+" · "+rule.Dpi+" DPI / "+rule.Rate+" Гц";
      list.Items.Add(label.Replace("&","&&"),null,delegate{
       if(MessageBox.Show("Удалить профиль "+label+"?","Volt",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){
        optionsLocal.Games.Remove(rule);SaveLocal();
       }
      });
     }
     list.Closed+=delegate{BeginInvoke((Action)list.Dispose);};
     list.Show(Cursor.Position);break;
    case StudioAction.Ble:signalItem.PerformClick();break;
    case StudioAction.G435:skipItem.PerformClick();break;
    case StudioAction.Daily:dailyItem.PerformClick();break;
    case StudioAction.Check:CheckVersion(true);break;
    case StudioAction.Back:Rollback();break;
    case StudioAction.Refresh:rescan=true;break;
   }
  }catch(Exception e){TraceFault("Studio",e);MessageBox.Show(e.Message,"Volt");}
  finally{servicing=false;}
 }
}
partial class Studio {
 const int Rail=226,StudioWidth=948+Rail;
 const int PerDevice=-5,GamesPage=-6,RadioPage=-7,UpgradePage=-8;
 static readonly int[] Routes={Home,11,14,3,PerDevice,GamesPage,RadioPage,1,2,-2,5,6,0,10,4,9,8,-1,-3,7,UpgradePage};
 static readonly string[] Titles={
  "Обзор","Управление · DPI и Гц","Звук и геймпад","Фильтры устройств","Цвет устройства","Игровые профили","Сигнал и диагностика",
  "Карточка и график","Виджеты","Кнопки управления","Панель задач","Опрос и поведение",
  "Цвета заряда","Цвета интерфейса","Стиль","Индикатор заряда","Стекло","Градиенты","Эффекты Frost","Профили и экспорт","Обновления"};
 static readonly string[] Marks={
  "\uE80F","\uE962","\uE995","\uE71C","\uE790","\uE7FC","\uE701",
  "\uE9D2","\uECAA","\uE765","\uE7F4","\uE823",
  "\uE83F","\uE771","\uE790","\uE9D9","\uE81E","\uE8A9","\uE945","\uE74E","\uE72C"};
 int SideIndex(){return Math.Max(0,Array.IndexOf(Routes,tab==12||tab==13?14:tab));}
 async void Navigate(int route){
  focus=hover=-1;pressed=-1;EndDrag();
  if(route==11){OpenControls();Invalidate();return;}
  tab=route;
  if(tab==Home||tab==PerDevice)RefreshOverview();
  if(tab==-2)onBar=true;
  ReadServices();Invalidate();
  if(tab==14&&!loading&&!Pending&&gear.Count==0)await ScanGear();
 }
 void DrawSidebar(){
  int index=SideIndex();
  using(var bg=new SolidBrush(Color.FromArgb(245,tile)))g.FillRectangle(bg,-Rail,0,Rail,666);
  using(var pen=new Pen(stroke))g.DrawLine(pen,0,0,0,666);
  Box(16-Rail,12,30,30,accent,9);
  using(var pen=new Pen(canvas,2.5f))g.DrawLines(pen,new[]{new Point(34-Rail,18),new Point(25-Rail,28),new Point(36-Rail,28),new Point(28-Rail,37)});
  TextAt("Volt",56-Rail,10,22,bright,true);
  TextAt("FROST   8.2",120-Rail,18,12,accent,true);
  int y=47;
  using(var icon=new Font("Segoe MDL2 Assets",14,GraphicsUnit.Pixel))
  for(int j=0;j<Routes.Length;j++){
   if(j==0||j==7||j==12){
    TextAt(j==0?"УСТРОЙСТВА":j==7?"ПАНЕЛЬ И КАРТОЧКА":"ОФОРМЛЕНИЕ И СИСТЕМА",18-Rail,y+3,11,faint,true);y+=21;
   }
   int i=j;
   bool hot=Zone(9-Rail,y,Rail-18,25,()=>Navigate(Routes[i]));
   bool active=index==i;
   if(active||hot){
    Box(9-Rail,y,Rail-18,25,Color.FromArgb(active?49:26,accent),7);
    if(active)Box(10-Rail,y+5,3,15,accent,1);
   }
   using(var ink=new SolidBrush(active?accent:faint))g.DrawString(Marks[i],icon,ink,20-Rail,y+5);
   TextAt(Titles[i],43-Rail,y+3,14,active?accent:bright,active);
   y+=26;
  }
  TextAt(Titles[index],32,20,25,bright,true);
  bool available=Volt.Newer(services.Available);
  Button(available?"Обновить до "+services.Available:"Обновить Volt",465,19,195,36,()=>Request(StudioAction.Check),available);
  Button("Вернуть исходные",673,19,154,36,()=>{a=new Look();Changed();});
  Button("❄ Снег",839,19,81,36,()=>{a.Winter=!a.Winter;Changed();},a.Winter);
  Box(32,73,888,49,Color.FromArgb(175,tile),12);
  TextAt("БЫСТРО",49,89,12,faint,true);
  Button("Опрос батареи",128,80,141,35,()=>Navigate(6),tab==6);
  Button("DPI и Гц",278,80,113,35,()=>Navigate(11),tab==11);
  Button("Уведомления",400,80,140,35,()=>Navigate(-3),tab==-3);
  Button("Режим игры",549,80,134,35,()=>Navigate(GamesPage),tab==GamesPage);
  Button("Обновить показания",692,80,216,35,()=>Request(StudioAction.Refresh));
 }
 Volt.LocalOptions services=new Volt.LocalOptions();
 bool skipUsb;
 string serviceStatus="";
 readonly System.Windows.Forms.Timer serviceClock=new System.Windows.Forms.Timer{Interval=1600};
 void ReadServices(){
  services=Volt.ReadLocal();skipUsb=File.Exists(Path.Combine(Look.Root,"skip-g435"));
 }
 void Request(StudioAction request){
  try{
   EventWaitHandle signal;
   if(!EventWaitHandle.TryOpenExisting(Volt.SignalName(request),out signal)){
    MessageBox.Show(this,"Откройте «Пуск → Volt» версии 8.2 и повторите действие.","Volt Studio");return;
   }
   using(signal)signal.Set();
   serviceStatus="Запрос передан в Volt";
   serviceClock.Stop();serviceClock.Start();Invalidate();
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"Volt Studio");}
 }
 void ServicesPage(){
  Box(480,147,440,449,tile,16);
  TextAt("Volt  /  8.2 Frost",503,169,21,bright,true);
  string[] body;
  if(tab==GamesPage){
   TextAt("Автоматическое переключение",32,157,20,bright,true);
   Check("Тихий режим в играх",32,205,418,a.SilentPlay,()=>a.SilentPlay=!a.SilentPlay);
   Button("Запомнить текущие DPI и Гц для игры…",32,268,418,43,()=>Request(StudioAction.SaveGame),true);
   Button("Удалить профиль игры…",32,323,418,43,()=>Request(StudioAction.RemoveGame));
   Button("Настроить кнопки DPI и Гц",32,378,418,43,()=>Navigate(-2));
   TextAt("Правила для игр сохраняются отдельно от темы.",32,446,14,faint);
   body=new[]{"Профилей игр: "+services.Games.Count,"1. Подключите совместимую WLmouse.","2. Включите DPI и Гц на панели задач.","3. Выберите игровые значения на панели.","4. Запомните их для EXE игры.","5. Верните обычные значения вручную.","Для автопереключения закройте Studio","и другие редакторы профилей мыши."};
  }else if(tab==RadioPage){
   TextAt("Подключение и проверка",32,157,20,bright,true);
   Button("Сигнал BLE   ·   "+(services.Signal?"включён":"выключен"),32,204,418,43,()=>Request(StudioAction.Ble),services.Signal);
   Button("Опрос USB G435   ·   "+(skipUsb?"выключен":"включён"),32,261,418,43,()=>Request(StudioAction.G435));
   Button("Совместимость и диагностика…",32,318,418,43,()=>Request(StudioAction.Diagnose),true);
   Check("Совместимость · только по щелчку",32,376,418,a.SafeTray,()=>a.SafeTray=!a.SafeTray);
   TextAt("BLE и опрос G435 переключаются сразу.",32,444,15,faint);
   body=new[]{"Сигнал Bluetooth LE","Если адрес совпадает, в карточке появится","значение в дБм. Проверка занимает ≈ 1 с.","","Logitech G435","При отключении опроса оба USB-приёмника","G435 исключаются из новых проверок.","Заряд гарнитуры может исчезнуть с панели."};
  }else{
   TextAt("Обновления через GitHub",32,157,20,bright,true);
   Button("Проверка и уведомления   ·   "+(services.Updates?"вкл.":"выкл."),32,205,418,43,()=>Request(StudioAction.Daily),services.Updates);
   Button("Проверить GitHub сейчас…",32,262,418,43,()=>Request(StudioAction.Check),true);
   Button("Вернуться к Volt 8.1…",32,319,418,43,()=>Request(StudioAction.Back));
   TextAt("Проверка раз в сутки. Изменение действует сразу.",32,399,15,faint);
   body=new[]{Volt.Newer(services.Available)?"Доступна версия "+services.Available:"Установлена версия 8.2.0","Сохраните изменения и экспортируйте тему.","Подтвердите версию в окне Volt и выберите","папку для исходников и сборки.","Закройте Studio до завершения сборки.","При предупреждении антивируса остановитесь."};
  }
  for(int i=0;i<body.Length;i++)OverviewText(body[i],503,222+42*i,397,15,i==0?accent:bright,i==0);
  TextAt(serviceStatus,32,550,14,accent);
 }
 void DeviceColors(){
  var items=live==null?new List<OverviewItem>():live.Items;
  TextAt("Выберите устройство",32,151,20,bright,true);
  if(items.Count==0){TextAt("Нет данных. Запустите Volt и обновите показания.",32,211,15,faint);return;}
  int pages=(items.Count+3)/4;sheet=Math.Min(sheet,pages-1);
  var visible=items.Skip(sheet*4).Take(4).ToList();
  var chosen=visible.FirstOrDefault(x=>x.Id==selectedLive)??visible.First();
  for(int i=0;i<visible.Count;i++){
   var d=visible[i];int y=206+65*i;
   bool hot=Zone(32,y,418,54,()=>{selectedLive=d.Id;Invalidate();});
   Box(32,y,418,54,hot?Hex("32363F"):tile,11);
   if(d==chosen)Box(32,y,418,54,accent,11,true);
   OverviewText(d.Name,45,y+15,326,16,bright,true);
   string code;
   if(a.Accents.TryGetValue(d.Id,out code)){
    Box(384,y+16,22,22,Hex(code.Substring(0,6)),10);
    Box(410,y+16,22,22,Hex(code.Substring(code.Length-6)),10);
   }
  }
  if(pages>1){
   Button("‹",326,149,53,34,()=>{sheet=(sheet+pages-1)%pages;Invalidate();});
   Button("›",397,149,53,34,()=>{sheet=(sheet+1)%pages;Invalidate();});
  }
  Button("Один цвет…",32,478,202,39,()=>ChooseAccent(chosen,false));
  Button("Градиент…",246,478,204,39,()=>ChooseAccent(chosen,true));
  Button("Вернуть цвета темы",32,531,418,39,()=>{a.Accents.Remove(chosen.Id);Changed();});
 }
 void ChooseAccent(OverviewItem item,bool pair){
  using(var pick=new ColorDialog{FullOpen=true,Color=a.Get(2)}){
   if(pick.ShowDialog(this)!=DialogResult.OK)return;
   string value=(pick.Color.ToArgb()&0xffffff).ToString("X6");
   if(pair){
    pick.Color=a.GlassColor();
    if(pick.ShowDialog(this)!=DialogResult.OK)return;
    value+="-"+(pick.Color.ToArgb()&0xffffff).ToString("X6");
   }
   a.Accents[item.Id]=value;Changed();
  }
 }
 void TestSidebar(){
  if(Routes.Length!=21||Routes.Distinct().Count()!=Routes.Length)throw new Exception("Sidebar count");
  using(var b=new Bitmap(StudioWidth,666)){
   for(int i=0;i<Routes.Length;i++){
    tab=Routes[i];
    using(var graphics=Graphics.FromImage(b))PaintStudio(graphics);
    if(SideIndex()!=i)throw new Exception("Route");
    var hit=zones[i].Box;
    if(hit.Right>=0||hit.Bottom>666||hit.X+Rail<0)throw new Exception("Sidebar bounds");
    foreach(var scale in new[]{.75f,1f,1.25f}){
     zoom=scale;
     if(At(new MouseEventArgs(MouseButtons.Left,1,(int)((hit.X+Rail+25)*zoom),(int)((hit.Y+12)*zoom),0))!=i)throw new Exception("Sidebar hit");
    }
    zoom=1;
    if(tab==Home)b.Save("Sidebar.png");
   }
   tab=1;
   if(RowAt(new MouseEventArgs(MouseButtons.Left,1,Rail+45,239,0))!=0||RowAt(new MouseEventArgs(MouseButtons.Left,1,45,239,0))!=-1)throw new Exception("Drag offset");
   tab=Home;dirty=true;
  }
 }
}
