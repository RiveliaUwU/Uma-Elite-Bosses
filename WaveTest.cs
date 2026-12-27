using System;
using System.IO;
using System.Reflection;
using UmaSpacing;
public class W {
 public string BossName{get;set;}public string BossEscortType{get;set;}public string BossEscortAmount{get;set;}public string BossDifficult{get;set;}public string BossEscortDifficult{get;set;}
 public string TriggerName{get;set;}public string TriggerId{get;set;}public string BossZone{get;set;}public bool ShallSpawn{get;set;}public bool ForceSpawn{get;set;}public bool IgnoreMaxBots{get;set;}public float Time{get;set;}public float BossChance{get;set;}
 public void Init(){ShallSpawn=false;}
}
public class A {
 W[] data;public int Length{get{return data.Length;}}
 public W this[int i]{get{return data[i];}set{data[i]=value;}}
 public A(long n){data=new W[n];}
}
public class WaveTest {
 public string Id="Sandbox";public bool IsBosses=true;
 static void Check(bool ok){if(!ok)throw new Exception("Test failed");}
 public static void Main(){
 var tmp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
 string cwd=Environment.CurrentDirectory;
 try{
 Environment.CurrentDirectory=tmp;
 typeof(WaveBridge).GetField("waveType",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,typeof(W));
 var t=new WaveTest(); var a=new A(1);var existing=a[0]=new W{BossName="bosslegion"};
 var p="SPT_Runtime/user/mods/UmaBotAPI/uma-local-wave.txt";
 Directory.CreateDirectory(Path.GetDirectoryName(p));File.WriteAllText(p,"sandbox|bossBully|followerBully|ZoneSandbox");
 t.IsBosses=false;WaveBridge.Begin(t,t);WaveBridge.BeforeScenario(ref a);Check(a.Length==1);
 t.IsBosses=true;t.Id="Woods";WaveBridge.Begin(t,t);WaveBridge.BeforeScenario(ref a);Check(a.Length==1);
 t.Id="Sandbox";WaveBridge.Begin(t,t);WaveBridge.AfterFilter(a,t,ref a);Check(a.Length==2&&a[0]==existing&&a[1].ShallSpawn&&a[1].BossEscortAmount=="3");
 WaveBridge.BeforeScenario(ref a);Check(a.Length==2);
 var empty=new A(0);WaveBridge.Begin(t,t);WaveBridge.BeforeScenario(ref empty);Check(empty.Length==0);
 int k=0;
 foreach(string map in new[]{"sandbox","sandbox_high","woods","factory4_day","factory4_night","bigmap","interchange","shoreline","lighthouse","rezervbase","tarkovstreets","laboratory","labyrinth"}){
  t.Id=map;string zone=map.StartsWith("sandbox")?"ZoneSandbox":"ZoneA,ZoneB";
  File.WriteAllText(p,map+"|bossGluhar|followerGluharAssault|"+zone);
  File.SetLastWriteTimeUtc(p,DateTime.UtcNow.AddSeconds(-500+10*k++));
  typeof(WaveBridge).GetField("seen",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,DateTime.MinValue);
  empty=new A(0);WaveBridge.Begin(t,t);WaveBridge.AfterFilter(empty,t,ref empty);WaveBridge.BeforeScenario(ref empty);
  Check(empty.Length==1&&empty[0].BossZone==zone&&empty[0].ShallSpawn);
  File.WriteAllText(p,"");empty=new A(0);WaveBridge.Begin(t,t);WaveBridge.BeforeScenario(ref empty);Check(empty.Length==0);
 }
 Console.WriteLine("13 map ticket cases OK");
 }finally{Environment.CurrentDirectory=cwd;Directory.Delete(tmp,true);}
 }
}
