using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using BepInEx;
using BepInEx.Unity.IL2CPP;
[assembly:AssemblyVersion("1.6.3.0")]
namespace UmaSpacing {
[BepInPlugin("rivalia.umabotapi","Uma Elite Bosses","1.6.3")]
public sealed class Plugin:BasePlugin {
 internal static Action<string> Note=Console.WriteLine;
 public override void Load(){
  try{
  var logger=typeof(BasePlugin).GetProperty("Log").GetValue(this,null);
  var log=logger.GetType().GetMethod("LogInfo",new Type[]{typeof(object)});
  if(log!=null) Note=s=>log.Invoke(logger,new object[]{s});
  }catch(Exception e){Console.WriteLine(e);}
  try{SpawnMenu.Bind(Config);}catch(Exception e){Note("[UMA] Config binding failed "+e);}
  WaveBridge.Install();Driver.InstallSupply();Driver.InstallFormation();Driver.InstallIntel();
  foreach(var m in typeof(BasePlugin).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)){
   if(m.Name!="AddComponent"||!m.IsGenericMethodDefinition||m.GetParameters().Length!=0)continue;
   m.MakeGenericMethod(typeof(Driver)).Invoke(this,null);
   Note("Uma Elite Bosses 1.6.3 patrol active");return;
  }
  Note("No AddComponent method available");
 }
}
public sealed partial class Driver:MonoBehaviour {
 public Driver(IntPtr p):base(p){}
 static float next;
 static bool warned;
 static string raid="";
 static void Log(string s){Plugin.Note("[UmaPatrol] "+s);}
 sealed class Unit { public EFT.Player bot; public EFT.BotOwner owner; public string id; public Vector3 pos; public bool leader; }
 static int Identify(EFT.ProfileInfo info,string n){
  string r=info.Settings.Role.ToString().ToLowerInvariant();

  if(n is not ("Tamamo Cross" or "Oguri Cap" or "Agnes Tachyon" or "Inari One" or "Symboli Rudolf" or "Gold Ship" or "Stay Gold" or "Orfevre" or
    "Daiwa Scarlet" or "Hishi Amazon" or "T.M. Opera O" or "Tokai Teio" or "Narita Brian" or "Manhattan Cafe" or "Rice Shower" or "Sakura Chiyono O"))return 0;
  if(r is "bossbully" or "bosssanitar" or "bossgluhar" or "bosskolontay" or "bosskojaniy")return 1;
  if(r is "followerbully" or "followersanitar" or "followergluharassault" or "followerkolontayassault" or "followerkojaniy")return 2;
  return 0;
 }
 static float D(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return (float)Math.Sqrt(x*x+z*z);}
 static readonly List<Unit> roster=new();
 static readonly List<EFT.Player> outsiders=new();
 static int population=-1;
 static float diplomacy;
 static bool logged,announced;
 static string banner;
 static float bannerUntil;
 static void Reset(){ClearIntel();ResetPlacement();announced=false;bannerUntil=0;population=-1;roster.Clear();outsiders.Clear();warned=false;raid="";logged=false;diplomacy=0;ResetPatrol();}
 static void Error(Exception e){if(!warned){Log(e.GetBaseException().ToString());warned=true;}}
 static void Rival(BotsGroup team,EFT.IPlayer other){
  if(team==null||other==null)return;
  var h=team.BotGroupHostility;
  if(h==null||h.IsOwnedGroupMember(other)||team.IsEnemy(other))return;
  h.UpdatePlayerHostilityCollection(other,new HostilityEvaluationResult(BotHostilityStatus.Enemy,"UMA"));
 }
 static void Relations(List<Unit> group,List<EFT.Player> others){
  var teams=new Dictionary<IntPtr,BotsGroup>();
  var members=new List<EFT.IPlayer>();
  foreach(var u in group){
   var team=u.owner.BotsGroup;
   if(team!=null)teams[team.Pointer]=team;
   members.Add(u.bot.Cast<EFT.IPlayer>());
  }
  int hostile=0;
  var seen=new HashSet<IntPtr>();
  foreach(var p in others)try{
   var opponent=p.IsAI?p.AIData?.BotOwner?.BotsGroup:null;
   if(opponent!=null&&teams.ContainsKey(opponent.Pointer))continue;
   var target=p.Cast<EFT.IPlayer>();
   foreach(var team in teams.Values){Rival(team,target);if(team.IsEnemy(target))hostile++;}
   if(opponent!=null&&seen.Add(opponent.Pointer))
    foreach(var member in members)Rival(opponent,member);
  }catch(Exception e){Error(e);}
  if(!logged&&teams.Count>0&&others.Count>0){
   Log("Hostile relations "+hostile+" / "+(teams.Count*others.Count));logged=true;
  }
 }
 public void Update(){
  float now=Time.realtimeSinceStartup;
  SpawnMenu.Tick(now);
  if(now<next)return;next=now+.32f;
  try{
   var w=Comfort.Common.Singleton<EFT.GameWorld>.Instance;
   var main=w?.MainPlayer;
   if(main==null||main.GetType().Name=="HideoutPlayer"){if(raid!="")Reset();return;}
   string key=w.Pointer.ToString();
   if(raid!=key){Reset();raid=key;Log("Monitoring UMA");}
   var list=w.AllAlivePlayersList;if(list==null)return;
   var group=roster;var others=outsiders;
   int count=list.Count;
   bool refresh=now>=diplomacy||population!=count;
   if(!refresh){
    // Reuse the identified roster, refreshing positions every AI tick.
    foreach(var u in group){
     if(u.bot==null||u.owner==null||u.owner.IsDead||u.owner.Memory==null){refresh=true;break;}
     u.pos=u.bot.Position;
    }
    if(!refresh){Patrol(group,now);return;}
   }
   population=count;group.Clear();others.Clear();
   for(int i=0;i<count;i++)try{
    var b=list[i];if(b==null)continue;
    var info=b.IsAI&&!b.IsYourPlayer?b.Profile?.Info:null;
    string name=info?.Nickname?.Trim();
    int kind=info?.Settings==null?0:Identify(info,name);
    if(kind==0&&info?.Settings!=null){
     var role=info.Settings.Role.ToString();
     if((role.StartsWith("boss")||role.StartsWith("follower"))&&b.Profile.Customization is {} parts&&parts.TryGetValue(EFT.EBodyModelPart.Head,out var head)){
      name=head.ToString() switch{
       "705487c735bab57a8a108f9e"=>"Sakura Chiyono O",
       "227b521cd0138582d0fab9e6"=>"Rice Shower",
       "6e17b5d3307cd65aa88d9fc9"=>"Manhattan Cafe",
       "7b6f01c6de926026cb8ccffa"=>"Orfevre",
       "0875e2157bb9c70ce7d53c4d"=>"Gold Ship",
       "0929b08a16d5320e318e4f0f"=>"Tokai Teio",
       "173839ae0fa3251d33482fac"=>"Agnes Tachyon",
       "1fc3c98d23fcac2a6dc8754f"=>"Daiwa Scarlet",
       "3a0ebb58e92ce2da44e392a6"=>"Stay Gold",
       "682d9af2bf78e98dc216fa55"=>"Symboli Rudolf",
       "7500ed2c69f5b2cbabcde9f7"=>"Oguri Cap",
       "b67fe0de3d494f9b33cd8944"=>"Hishi Amazon",
       "cbd7ab41438eab595ceb18af"=>"Tamamo Cross",
       "ec4c4f79fcef1fe876e90450"=>"Narita Brian",
       "ecf19b0014e40f3e6a608097"=>"Inari One",
       "edc9e8ca9b3fa4df1ad04729"=>"T.M. Opera O",
       _=>null};
      if(name!=null)kind=Identify(info,name);
     }
    }
    if(kind==0){if(refresh)others.Add(b);continue;}
    var o=b.AIData?.BotOwner;
    if(o!=null&&o.Memory!=null)
     group.Add(new Unit{bot=b,owner=o,pos=b.Position,id=name,leader=kind==1});
   }catch(Exception e){Error(e);}
   diplomacy=now+2;
   if(group.Count==0){if(plans.Count!=0)ResetPatrol();others.Clear();return;}
   if(WaveBridge.GrandPrix){
    try{Place(group,others);}catch(Exception e){Error(e);}
    try{RegisterIntel(group);}catch(Exception e){Error(e);}
    var captain=group.Find(u=>u.leader);
    if(!announced&&captain!=null){
     announced=true;banner="GRAND PRIX UMA   /   Boss : "+captain.id;bannerUntil=now+9;
     Log("Grand Prix leader "+captain.id);
    }
    if(refresh)Log("Grand Prix active UMA = "+group.Count);
   }
   if(refresh){
    try{Relations(group,others);}catch(Exception e){Error(e);}finally{others.Clear();}
   }
   Patrol(group,now);
  }catch(Exception e){Error(e);}
 }
}
}
