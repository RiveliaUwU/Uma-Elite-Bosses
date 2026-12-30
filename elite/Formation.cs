using System;
using System.Collections.Generic;
using UnityEngine;
namespace UmaSpacing;
public sealed partial class Driver {
 // Slots are assigned once at placement, before the patrol list gets sorted.
 static readonly Dictionary<IntPtr,int> slots=new();
 static readonly HashSet<IntPtr> detached=new();
 static bool Separate=>WaveBridge.GrandPrix&&initialized&&layoutMode is Deployment.Disperse or Deployment.Equipes;
 static void ClearFormation(){slots.Clear();detached.Clear();}
 internal static bool AllowFollow(IntPtr follower)=>!Separate||!detached.Contains(follower);
 internal static void InstallFormation(){
#if !MOCK
  var harmony=new HarmonyLib.Harmony("rivalia.umabotapi.formation");
  foreach(string name in new[]{"TryFindBoss","FindBossSecond","SetToFollow"}){
   try{
    var method=HarmonyLib.AccessTools.Method(typeof(BotFollower),name);
    var prefix=HarmonyLib.AccessTools.Method(typeof(Driver),nameof(AllowBinding));
    harmony.Patch(method,prefix:new HarmonyLib.HarmonyMethod(prefix));
    Log("Formation hook "+name);
   }catch(Exception e){Log("Formation hook unavailable "+name+" "+e.GetBaseException().Message);}
  }
#endif
 }
#if !MOCK
 static bool AllowBinding(BotFollower __instance)=>__instance==null||AllowFollow(__instance.Pointer);
#endif
 static void Unlink(Unit u){
  if(!Separate||u.leader)return;
  var f=u.owner.BotFollower;
  if(f==null)return;
  bool first=detached.Add(f.Pointer);
  var old=f.BossToFollow;
  if(old!=null){
   try{old.RemoveFollower(u.owner);}
   finally{f.BossToFollow=null;}
  }
  if((first||old!=null)&&!u.owner.Memory.IsUnderFire&&u.owner.Memory.GoalEnemy?.IsVisible!=true)
    u.owner.StopMove();
 }
 static Unit Anchor(Unit u,List<Unit> g){
  if(!WaveBridge.GrandPrix||!initialized||layoutMode==Deployment.Disperse)return null;
  if(layoutMode==Deployment.Groupe)return u.leader?null:g.Find(m=>m.leader);
  if(!slots.TryGetValue(u.owner.Pointer,out int rank))return null;
  Unit first=null;
  foreach(var m in g){
   if(!slots.TryGetValue(m.owner.Pointer,out int i)||i/4!=rank/4||i>=rank)continue;
   first=m;rank=i;
  }
  return first;
 }
 static float Radius(Unit u){
  float baseRange=layoutMode==Deployment.Groupe?23:15;
  return baseRange+Math.Clamp(ProfileFor(u.id,u.leader).Near*.16f,0,12);
 }
 // Each member keeps a separate angle and a little variation around its anchor.
 static bool Escort(Unit u,Step s,List<Unit> g,Unit target){
  float radius=Radius(u);
  float dist=Distance(u.pos,target.pos);
  int slot=slots.TryGetValue(u.owner.Pointer,out int index)?index:Math.Max(0,g.IndexOf(u));
  float angle=slot*2.399963f+Rand(-.35f,.35f);
  for(int i=0;i<10;i++){
   var q=Offset(target.pos,angle+i*1.41f,radius*Rand(.48f,1f));
   if(dist>100||i>=6)q=Offset(u.pos,Bearing(u.pos,target.pos)+Rand(-.38f,.38f),Math.Min(85,Math.Max(5,dist*.62f)));
   if(!Ground(u.pos,q,out var goal,3,true))continue;
   float gap=Distance(goal,target.pos);
   if(gap>Math.Max(radius+3,dist-3))continue;
   bool blocked=false;
   foreach(var m in g){
    if(m==u)continue;
    if(D(m.pos,goal)<3||plans.TryGetValue(m.owner.Pointer,out var other)&&other.moving&&D(other.goal,goal)<4){blocked=true;break;}
   }
   if(blocked)continue;
   s.heading=Bearing(u.pos,goal);s.goal=goal;s.tracking=false;
   s.speed=Math.Min(1,Speed(u)+(dist>radius*1.6f?.15f:0));
   return true;
  }
  return false;
 }
#if MOCK
 internal static string TargetFor(string name)=>Anchor(roster.Find(m=>m.id==name),roster)?.id;
#endif
}
