using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class Studio{


 [DllImport("user32.dll",EntryPoint="SendMessageW")]static extern IntPtr AudioCommand(IntPtr hwnd,int message,IntPtr source,IntPtr data);
 [StructLayout(LayoutKind.Sequential)]struct PadState{public uint packet;public ushort buttons;public byte lt,rt;public short lx,ly,rx,ry;}
 [DllImport("xinput1_4.dll")]static extern uint XInputGetState(int slot,out PadState state);

 void MediaPage(){
  Box(480,147,440,449,Hex("191D24"),18);
  if(tab==13){AudioMode();return;}
  TextAt("Звук и медиа",505,169,20,bright,true);
  Button("Выбрать устройство",707,162,188,36,()=>{tab=13;ScanSound(0);});
  TextAt("Для активного аудиовыхода Windows",505,204,14,faint);
  for(int j=0;j<6;j++){
   int i=j;
   Button(new[]{"Тише","Без звука","Громче","Назад","Старт / пауза","Вперёд"}[i],505+i%3*133,239+i/3*46,124,37,()=>AudioCommand(Handle,0x319,Handle,new IntPtr(new[]{9,8,10,12,14,11}[i]<<16)));
  }
  TextAt("Геймпад",505,355,20,bright,true);
  Button(tab==12?"Завершить":"Проверить",758,352,139,35,()=>{tab=tab==12?14:12;Invalidate();},tab==12);
  if(tab!=12){
   TextAt("Проверка кнопок, стиков и курков XInput.",505,410,15,faint);
   TextAt("Подключите контроллер и нажмите «Проверить».",505,438,14,faint);
   return;
  }
  PadState pad=new PadState();int slot=0;
  try{while(slot<4&&XInputGetState(slot,out pad)!=0)slot++;}catch(DllNotFoundException){slot=4;}
  if(slot==4){TextAt("Нет подключённых геймпадов XInput",505,411,15,faint);return;}
  TextAt("XInput  ·  "+(slot+1)+"   /   LT  "+pad.lt+"   RT  "+pad.rt,505,404,15,accent,true);
  for(int i=0;i<2;i++){
   int x=551+114*i,y=489;
   Box(x-39,y-39,78,78,tile,39);
   Box(x-7+(i==0?pad.lx:pad.rx)*30/32768,y-7-(i==0?pad.ly:pad.ry)*30/32768,14,14,accent,7);
  }
  for(int i=0;i<4;i++){
   int x=759+i%2*69,y=451+i/2*44;
   bool down=(pad.buttons&(4096<<i))!=0;
   Box(x,y,60,36,down?accent:tile);
   TextAt("ABXY"[i].ToString(),x+30,y+7,15,down?canvas:bright,true,true);
  }
  TextAt("Код кнопок   0x"+pad.buttons.ToString("X4"),505,554,14,faint);
 }
}



