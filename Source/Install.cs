using System;
using System.IO;
using Microsoft.Win32;
using System.Windows.Forms;
using System.Threading;
using System.Diagnostics;
using System.Reflection;
partial class Volt{
 static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","VoltTray");
 static string exe=Path.Combine(folder,"Volt.exe");
 static string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Volt.lnk");
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string entry=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\VoltTray";
 static string Quoted(string path){return "\""+path+"\"";}
 static string studioLink=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Volt Studio.lnk");
 static readonly string[] extras={"VoltStudio.exe","batteryhub-json.exe","BatteryHub-LICENSE.txt","Notices.txt"};
 static void CloseInstalled(){
  foreach(var editor in Process.GetProcessesByName("VoltStudio")){
   try{if(string.Equals(editor.MainModule.FileName,Path.Combine(folder,"VoltStudio.exe"),StringComparison.OrdinalIgnoreCase)){editor.CloseMainWindow();if(!editor.WaitForExit(8000))throw new IOException("Сохраните изменения и закройте Volt Studio.");}}catch(InvalidOperationException){}
  }
  EventWaitHandle evt;
  if(EventWaitHandle.TryOpenExisting(@"Local\VoltTrayQuitV4",out evt))using(evt)evt.Set();
  foreach(var p in Process.GetProcessesByName("Volt")){
   if(p.Id==Process.GetCurrentProcess().Id)continue;
   try{if(string.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase)&&!p.WaitForExit(5000))throw new IOException("Закройте Volt и повторите попытку.");}catch(InvalidOperationException){}
  }
 }

 static void RemoveInstall(){
  if(!string.Equals(Application.ExecutablePath,exe,StringComparison.OrdinalIgnoreCase))return;
  if(MessageBox.Show("Удалить Volt и отключить автозапуск? История заряда сохранится.","Volt",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  try{
   CloseInstalled();
   using(var k=Registry.CurrentUser.CreateSubKey(run))k.DeleteValue("VoltTray",false);

   if(File.Exists(link))File.Delete(link);if(File.Exists(studioLink))File.Delete(studioLink);
   foreach(var filename in extras){string path=Path.Combine(folder,filename);if(File.Exists(path))File.Delete(path);}
   File.Move(exe,Path.Combine(Path.GetTempPath(),"Volt-uninstall-"+Guid.NewGuid()+".exe"));
   Registry.CurrentUser.DeleteSubKey(entry,false);
   if(Directory.GetFileSystemEntries(folder).Length==0)Directory.Delete(folder);
  }catch(Exception e){MessageBox.Show(e.Message,"Удаление Volt");}
 }

}

















