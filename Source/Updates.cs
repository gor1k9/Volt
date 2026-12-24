using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Text.RegularExpressions;

partial class Volt {
 const string previous="e6cc712f9bdb3a294899e09f652c6ccd8809070b";
 const string api="https://api.github.com/repos/gor1k9/Volt/";
 static string ReadText(string url){
  var request=(HttpWebRequest)WebRequest.Create(url);
  request.UserAgent="Volt-Frost/8.3";request.Timeout=15000;request.ReadWriteTimeout=15000;
  using(var response=request.GetResponse())
  using(var reader=new StreamReader(response.GetResponseStream()))return reader.ReadToEnd();
 }
 public class RunInfo { public string head_sha{get;set;}public string conclusion{get;set;}public string head_branch{get;set;} }
 public class CheckList { public RunInfo[] workflow_runs{get;set;} }
 static bool ValidCommit(string sha){return Regex.IsMatch(sha??"",@"\A[a-f0-9]{40}\z");}
 static string TestedHead(){
  string json=ReadText(api+"actions/workflows/windows.yml/runs?branch=main&event=push&status=success&per_page=1");
  var data=new JavaScriptSerializer().Deserialize<CheckList>(json);
  var run=data.workflow_runs.First();
  if(run.conclusion!="success"||run.head_branch!="main"||!ValidCommit(run.head_sha))throw new InvalidDataException();
  return run.head_sha;
 }
 internal static bool Newer(string version){
  Version value;
  return Version.TryParse(version,out value)&&value>new Version("8.3.0");
 }
 void NotifyRelease(){
  if(!optionsLocal.Updates||Quiet||stopping||!Newer(optionsLocal.Available)||optionsLocal.Notified==optionsLocal.Available)return;
  optionsLocal.Notified=optionsLocal.Available;SaveLocal();
  try{
   warning.Icon=idle.Icon;warning.Visible=true;
   warning.ShowBalloonTip(9500,"Доступна Volt "+optionsLocal.Available,"Откройте Volt Studio и нажмите «Обновить Volt». Установка начнётся только после подтверждения.",ToolTipIcon.Info);
   alertClock.Stop();alertClock.Start();
  }catch(Exception e){TraceFault("Уведомление",e);}
 }
 async void CheckVersion(bool manual){
  if(checking&&manual){MessageBox.Show("Проверка уже выполняется.","Volt");return;}
  if(checking||stopping||(!manual&&(!optionsLocal.Updates||Quiet||DateTime.UtcNow-optionsLocal.Checked<TimeSpan.FromDays(1))))return;
  checking=true;
  optionsLocal.Checked=DateTime.UtcNow;SaveLocal();
  try{
   string sha=await Task.Run(()=>TestedHead());
   string version=await Task.Run(()=>ReadText("https://raw.githubusercontent.com/gor1k9/Volt/"+sha+"/Source/VERSION").Trim());
   if(stopping||(!manual&&!optionsLocal.Updates))return;
   Version parsed;if(!Version.TryParse(version,out parsed))throw new InvalidDataException();
   optionsLocal.Available=Newer(version)?version:"";SaveLocal();
   if(!Newer(version)){
    if(manual)MessageBox.Show("Новых проверенных версий нет.","Volt Frost");
    return;
   }
   if(!manual){NotifyRelease();return;}
   optionsLocal.Notified=version;SaveLocal();
   await Offer(sha,"Обновить до "+version);
  }catch(Exception e){TraceFault("GitHub",e);if(manual)MessageBox.Show("Не удалось проверить или собрать обновление.\n"+e.Message,"Volt");}
  finally{checking=false;}
 }
 async void Rollback(){
  if(checking||stopping)return;
  checking=true;
  try{await Offer(previous,"Вернуться к Volt 8.2");}
  catch(Exception e){TraceFault("Откат",e);MessageBox.Show(e.Message,"Volt");}
  finally{checking=false;}
 }
 async Task Offer(string sha,string action){
  if(!ValidCommit(sha))throw new InvalidDataException();
  if(MessageBox.Show(action+"?\n\nGitHub · gor1k9/Volt · "+sha.Substring(0,10)+"\nVolt скачает исходники и запустит Install.cmd для сборки и установки. Закройте Studio. Потребуется место для инструментов сборки. Остановитесь при предупреждении антивируса.","Volt",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  string destination;
  using(var choose=new FolderBrowserDialog{Description="Где собрать Volt? Выберите папку с несколькими ГБ свободного места.",ShowNewFolderButton=true}){
   if(choose.ShowDialog()!=DialogResult.OK)return;
   destination=choose.SelectedPath;
  }
  string dir=await Task.Run(()=>FetchSources(sha,destination));
  if(stopping)return;
  Process.Start(new ProcessStartInfo(Path.Combine(dir,"Install.cmd")){WorkingDirectory=dir,UseShellExecute=true});
 }
 static string FetchSources(string sha,string destination){
  string root=Path.Combine(destination,"Volt-"+Guid.NewGuid().ToString("N").Substring(0,12));
  Directory.CreateDirectory(root);
  string zip=Path.Combine(root,"source.zip");
  using(var web=new WebClient())web.DownloadFile("https://codeload.github.com/gor1k9/Volt/zip/"+sha,zip);
  string dir=Path.Combine(root,"Volt-"+sha);
  if(dir.Length>155)throw new IOException("Выберите более короткий путь для сборки.");
  using(var archive=ZipFile.OpenRead(zip)){
   long size=0;
   foreach(var item in archive.Entries){
    size=checked(size+item.Length);
    if(size>512L*1024*1024||item.FullName.Contains(":")||item.FullName.Contains("\\")||item.FullName.Split('/').Contains("..")||!item.FullName.StartsWith("Volt-"+sha+"/",StringComparison.Ordinal))throw new InvalidDataException();
   }
   archive.ExtractToDirectory(root);
  }
  File.Delete(zip);
  if(!File.Exists(Path.Combine(dir,"Install.cmd")))throw new InvalidDataException();
  return dir;
 }
}
