using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
static class Endpoint{
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class Manager{}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Enumerator{
  void All(int flow,int state,out Collection list);
  void Default(int flow,int role,out Device dev);
  void Find([MarshalAs(UnmanagedType.LPWStr)]string id,out Device dev);
 }
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Collection{
  void Count(out int n);void Item(int i,out Device d);
 }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Device{
  void Activate(ref Guid guid,int context,IntPtr data,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
  void Properties(int mode,out Store store);
  void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);
 }
 [StructLayout(LayoutKind.Sequential)]struct Key{public Guid kind;public int id;}
 [StructLayout(LayoutKind.Explicit,Size=24)]struct Variant{[FieldOffset(0)]public ushort type;[FieldOffset(8)]public IntPtr ptr;}
 [DllImport("ole32.dll")]static extern int PropVariantClear(ref Variant v);
 [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Store{
  void Count(out int c);void At(int i,out Key key);void Get(ref Key key,out Variant value);
 }
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Level{
  void Register(IntPtr p);void Unregister(IntPtr p);void Channels(out uint n);
  void SetDb(float n,IntPtr ctx);void Set(float n,IntPtr ctx);void Db(out float n);void Get(out float n);
  void ChannelDb(uint i,float n,IntPtr ctx);void Channel(uint i,float n,IntPtr ctx);
  void ReadDb(uint i,out float n);void Read(uint i,out float n);
  void Mute(int b,IntPtr ctx);void Muted(out int b);
 }
 public class Entry{public string Id,Name;public int Volume;public bool Silent;}
 static void Free(object o){if(o!=null&&Marshal.IsComObject(o))Marshal.ReleaseComObject(o);}
 static void Read(Device dev,Entry row,int delta,bool mute){
  object obj=null;
  try{
   Guid id=typeof(Level).GUID;dev.Activate(ref id,23,IntPtr.Zero,out obj);
   Level control=(Level)obj;
   float v;int b;control.Get(out v);control.Muted(out b);
   if(delta!=0){control.Set(Math.Max(0f,Math.Min(1f,v+delta/100f)),IntPtr.Zero);control.Get(out v);}
   if(mute){control.Mute(b==0?1:0,IntPtr.Zero);control.Muted(out b);}
   row.Volume=(int)Math.Round(v*100);row.Silent=b!=0;
  }finally{Free(obj);}
 }
 public static List<Entry> List(int flow){
  var rows=new List<Entry>();Enumerator manager=null;Collection all=null;
  try{
   manager=(Enumerator)new Manager();manager.All(flow,1,out all);
   int n;all.Count(out n);
   for(int i=0;i<n;i++){
    Device dev=null;Store store=null;Variant val=new Variant();
    try{
     all.Item(i,out dev);string id;dev.Id(out id);dev.Properties(0,out store);
     Key key=new Key{kind=new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),id=14};
     store.Get(ref key,out val);
     var row=new Entry{Id=id,Name=val.type==31?Marshal.PtrToStringUni(val.ptr):"Аудиоустройство"};
     Read(dev,row,0,false);rows.Add(row);
    }catch(COMException){}catch(InvalidCastException){}finally{PropVariantClear(ref val);Free(store);Free(dev);}
   }
  }catch(COMException){}catch(InvalidCastException){}finally{Free(all);Free(manager);}
  return rows;
 }
 public static bool Change(Entry row,int delta,bool mute){
  Enumerator manager=null;Device dev=null;
  try{manager=(Enumerator)new Manager();manager.Find(row.Id,out dev);Read(dev,row,delta,mute);return true;}
  catch(COMException){return false;}catch(InvalidCastException){return false;}finally{Free(dev);Free(manager);}
 }
}
partial class Studio{
 List<Endpoint.Entry> outputs=new List<Endpoint.Entry>();
 int flow,audioIndex;
 void ScanSound(int type){
  flow=type;audioIndex=0;outputs=Endpoint.List(type);Invalidate();
 }
 void AudioMode(){
  TextAt("Управление звуком",504,166,19,bright,true);
  Button("Обновить",780,161,116,34,()=>ScanSound(flow));
  Button("Наушники и колонки",504,213,202,36,()=>ScanSound(0),flow==0);
  Button("Микрофоны",716,213,180,36,()=>ScanSound(1),flow==1);
  if(outputs.Count==0)TextAt("Нет доступных устройств",504,281,15,faint);
  else{
   var row=outputs[audioIndex];
   Button("‹",504,270,38,38,()=>{audioIndex=(audioIndex+outputs.Count-1)%outputs.Count;Invalidate();});
   Button("›",858,270,38,38,()=>{audioIndex=(audioIndex+1)%outputs.Count;Invalidate();});
   using(var font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var b=new SolidBrush(bright))
   using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter})
    g.DrawString(row.Name,font,b,new RectangleF(546,256,308,64),fmt);
   TextAt((audioIndex+1)+" из "+outputs.Count,700,316,12,faint,false,true);
   TextAt(row.Volume+"%",700,339,29,accent,true,true);
   Box(505,389,390,7,stroke,3);
   if(row.Volume>0)Box(505,389,Math.Max(1,row.Volume*390/100),7,accent,3);
   for(int j=0;j<3;j++){
    int i=j;
    Button(new[]{"− 5%",row.Silent?"Включить":"Отключить","+ 5%"}[i],504+i*134,419,124,40,()=>{
     if(!Endpoint.Change(row,(i-1)*5,i==1)){ScanSound(flow);MessageBox.Show(this,"Устройство отключено.","Volt Studio");}
     Invalidate();
    },i==1&&row.Silent);
   }
  }
  TextAt("Изменения применяются сразу к выбранному",504,494,14,faint);
  TextAt("устройству. Звук по умолчанию не переключается.",504,518,14,faint);
  Button("Назад",504,548,130,34,()=>{tab=14;Invalidate();});
 }
}


