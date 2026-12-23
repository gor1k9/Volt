using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
class History {
 public class Sample {
  public DateTime Time; public int Level; public bool Power;
  public override string ToString(){return Time.Ticks+","+Level+","+(Power?1:0);}
 }
 public readonly List<Sample> Data=new List<Sample>();
 readonly string file;
 public bool Failed;
 public History(string id){
  if(id==null)return;
  string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VoltTray");
  file=Path.Combine(folder,new string(id.Where(char.IsLetterOrDigit).ToArray())+".csv");
  try{
   Directory.CreateDirectory(folder);
   if(File.Exists(file))foreach(string line in File.ReadLines(file)){
    string[] p=line.Split(',');long t;int n;
    if(p.Length!=3||!long.TryParse(p[0],out t)||!int.TryParse(p[1],out n)||n<0||n>100||t<DateTime.UtcNow.AddDays(-7).Ticks||t>DateTime.UtcNow.Ticks)continue;
    Data.Add(new Sample{Time=new DateTime(t,DateTimeKind.Utc),Level=n,Power=p[2]=="1"});
   }
   Compact();
  }catch{Failed=true;}
 }
 void Compact(){
  if(file==null)return;
  File.WriteAllLines(file+".tmp",Data.Select(x=>x.ToString()));
  if(File.Exists(file))File.Replace(file+".tmp",file,null);else File.Move(file+".tmp",file);
 }
 Sample rendered;
 int renderedHours,renderedWidth;
 List<Sample> line;
 // Cache the first and last sample in each screen column, plus extrema.
 public List<Sample> Chart(int hours,int width){
  if(Data.Count==0)return Data;
  var end=Data.Last();
  if(rendered==end&&hours==renderedHours&&width==renderedWidth)return line;
  var start=end.Time.AddHours(-hours);
  var result=new List<Sample>();
  foreach(var bucket in Data.Where(x=>x.Time>=start).GroupBy(x=>(int)((x.Time-start).TotalHours*width/hours))){
   var lo=bucket.First();var hi=lo;
   foreach(var x in bucket){if(x.Level<lo.Level)lo=x;if(x.Level>hi.Level)hi=x;}
   result.AddRange(new[]{bucket.First(),lo,hi,bucket.Last()}.Distinct().OrderBy(x=>x.Time));
  }
  rendered=end;renderedHours=hours;renderedWidth=width;
  return line=result;
 }
 public void Add(DateTime time,int level,bool charging){
  var prev=Data.LastOrDefault();
  if(prev!=null&&prev.Level==level&&prev.Power==charging&&(time-prev.Time).TotalSeconds<58)return;
  var s=new Sample{Time=time,Level=level,Power=charging};
  Data.Add(s);
  if(Data.Count>0&&Data[0].Time<time.AddDays(-7))Data.RemoveAll(x=>x.Time<time.AddDays(-7));
  if(file==null)return;
  try{
   if(Failed||prev==null||prev.Time.Date!=time.Date){Data.RemoveAll(x=>x.Time<time.AddDays(-7));Compact();}
   else File.AppendAllText(file,s+Environment.NewLine);
   Failed=false;
  }catch{Failed=true;}
 }
 Sample cached;
 double estimate=-1;
 public double Minutes(){
  if(Data.Count==0)return -1;
  var last=Data.Last();
  if(last==cached)return estimate;
  cached=last;estimate=-1;
  if(last.Power)return -1;
  if(last.Level==0)return estimate=0;
  // A short positive jump is common after a wireless mouse wakes up.
  int first=Data.Count-1,high=last.Level;
  for(int i=first-1;i>=0;i--){
   var s=Data[i];
   double gap=(Data[i+1].Time-s.Time).TotalMinutes;
   if(s.Power||gap>90||gap<0||(last.Time-s.Time).TotalHours>24||high-s.Level>=4)break;
   first=i;high=Math.Max(high,s.Level);
  }
  int n=Data.Count-first;
  double span=(last.Time-Data[first].Time).TotalMinutes;
  if(n<4||span<10)return -1;
  // Use median slopes between well separated samples. Limit work per new reading.
  var slopes=new List<double>();
  int step=Math.Max(1,n/90);
  for(int i=Data.Count-1;i>first;i-=step)
   for(int j=first;j<i;j+=step){
    double t=(Data[i].Time-Data[j].Time).TotalMinutes;
    if(t>=span*.45)slopes.Add((Data[j].Level-Data[i].Level)/t);
   }
  if(slopes.Count==0)return -1;
  slopes.Sort();
  double rate=slopes[slopes.Count/2];
  if(rate<=0||rate*span<1.5||Data[first].Level-last.Level<1)return -1;
  return estimate=last.Level/rate;
 }
 public string Summary(){
  double m=Minutes();
  if(m<=0||Data.Count==0)return Estimate();
  return Estimate()+"  ·  "+(Data.Last().Level*60/m).ToString("0.##")+" %/ч";
 }
 public string Estimate(){
  if(Data.Count>0&&Data.Last().Power)return Data.Last().Level==100?"Полностью заряжено":"Идёт зарядка";
  double m=Minutes();
  if(m<0)return "Прогноз появится после снижения заряда";
  if(m==0)return "Батарея разряжена";
  int left=Math.Max(1,(int)Math.Round(m));
  if(left>=4320)return "До разрядки ≈ "+left/1440+" дн. "+left/60%24+" ч";
  if(left>=600)return "До разрядки ≈ "+Math.Round(m/60)+" ч";
  return "До разрядки ≈ "+(left>=60?left/60+" ч ":"")+(left%60>0?left%60+" мин":"");
 }
}

