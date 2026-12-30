using System;
using System.Collections.Generic;
using UnityEngine;
namespace UmaSpacing;
public sealed partial class Driver {
 // Only personal sightings and confirmed sounds enter this channel.
 readonly record struct Report(IntPtr Source,Vector3 Position,float At,bool Sight);
 static readonly Dictionary<IntPtr,Report> reports=new();
 static readonly HashSet<IntPtr> privateGroups=new(),privateOwners=new();
 static void ClearIntel(){
  reports.Clear();privateGroups.Clear();privateOwners.Clear();
#if !MOCK
  isolated.Clear();
#endif
 }
 internal static bool NativeAllowed(IntPtr team)=>!Separate||!privateGroups.Contains(team);
 static void RegisterIntel(List<Unit> group){
  if(!Separate)return;
  privateGroups.Clear();privateOwners.Clear();
  foreach(var u in group){
   var team=u.owner.BotsGroup;
   if(team==null)continue;
   privateGroups.Add(team.Pointer);
   privateOwners.Add(u.owner.Pointer);
  }
#if !MOCK
  foreach(var u in group)try{
   var infos=u.owner.EnemiesController?.EnemyInfos;
   if(infos!=null)foreach(var pair in infos)Isolate(pair.Value);
  }catch(Exception e){Error(e);}
#endif
 }
 static bool Channel(IntPtr a,IntPtr b){
  if(!WaveBridge.GrandPrix||!initialized||a==b)return false;
  if(layoutMode==Deployment.Groupe)return true;
  return layoutMode==Deployment.Equipes&&slots.TryGetValue(a,out int i)&&slots.TryGetValue(b,out int j)&&i/4==j/4;
 }
 static void Publish(IntPtr source,Vector3 p,float now,bool sight){
  if(!WaveBridge.GrandPrix||!initialized||layoutMode==Deployment.Disperse||!Valid(p))return;
  reports[source]=new(source,p,now,sight);
 }
 static void Listen(Unit u,Step s,float now){
  if(!WaveBridge.GrandPrix||layoutMode==Deployment.Disperse||s.kit.dry||now<s.nextRadio||
    u.owner.Memory.IsUnderFire||u.owner.Memory.GoalEnemy?.IsVisible==true||
    (now<s.expires&&(s.visual||s.field.heard+4>now)))return;
  Report best=default;
  foreach(var r in reports.Values){
   if(r.At<=s.lastRadio||now-r.At>(r.Sight?9:5)||!Channel(r.Source,u.owner.Pointer))continue;
   if(best.Source==IntPtr.Zero||r.Sight&&!best.Sight||r.Sight==best.Sight&&r.At>best.At)best=r;
  }
  if(best.Source==IntPtr.Zero)return;
  s.lastRadio=best.At;s.nextRadio=now+Rand(2,4);
  // A report gives a search area, never a firing solution or a fresh sighting.
  bool reroute=now>=s.expires||Distance(s.mark,best.Position)>12;
  s.mark=Offset(best.Position,Rand(-3.14f,3.14f),best.Sight?Rand(3,8):Rand(5,12));
  s.visual=false;s.expires=best.At+(best.Sight?14:9);
  if(reroute){s.moving=false;s.due=now+Rand(.3f,1.3f);}
 }
#if MOCK
 internal static bool Searching(EFT.BotOwner o,float now)=>plans.TryGetValue(o.Pointer,out var s)&&s.expires>now;
 internal static bool Visual(EFT.BotOwner o)=>plans.TryGetValue(o.Pointer,out var s)&&s.visual;
 internal static void TestSound(EFT.BotOwner o,Vector3 point,float now)=>Publish(o.Pointer,point,now,false);
 internal static void InstallIntel(){}
#else
 // Keep personal EnemyInfo records from reading the same last-known-position object.
 static readonly Dictionary<IntPtr,IntPtr> isolated=new();
 static void Isolate(EnemyInfo info){
  if(!Separate||info==null||info.Owner==null||!privateOwners.Contains(info.Owner.Pointer))return;
  var original=info.GroupInfo;
  if(original==null||isolated.TryGetValue(info.Pointer,out var id)&&original.Pointer==id)return;
  var person=info.Person;var team=info.GroupOwner;
  if(person==null||team==null||NativeAllowed(team.Pointer))return;
  var personal=new BotGroupEnemyInfo(person,team);
  info.GroupInfo=personal;
  isolated[info.Pointer]=personal.Pointer;
 }
 static void NewRecord(EnemyInfo __result){try{Isolate(__result);}catch(Exception e){Error(e);}}
 static bool GroupWrite(BotsGroup __instance)=>__instance==null||NativeAllowed(__instance.Pointer);
 static bool Broadcast(EFT.BotMemory __instance)=>!Separate||__instance?._owner==null||!privateOwners.Contains(__instance._owner.Pointer);
 internal static void InstallIntel(){
  var harmony=new HarmonyLib.Harmony("rivalia.umabotapi.intel");
  void Hook(Type t,string name,string handler,bool post=false){
   try{
    var m=HarmonyLib.AccessTools.Method(t,name);
    var patch=new HarmonyLib.HarmonyMethod(HarmonyLib.AccessTools.Method(typeof(Driver),handler));
    if(post)harmony.Patch(m,postfix:patch);else harmony.Patch(m,prefix:patch);
    Log("Intel hook "+name);
   }catch(Exception e){Log("Intel hook unavailable "+name+" "+e.GetBaseException().Message);}
  }
  foreach(var name in new[]{"ReportAboutEnemy","SetEnemyPos","SetLastVisionEnemyTimeReal","SetLastVisionEnemyTimeSence","AddPlaceForCheck","YoungestFastPlace","YoungestPlace"})
   Hook(typeof(BotsGroup),name,nameof(GroupWrite));
  Hook(typeof(EFT.BotMemory),"ReportAboutEnemyToAll",nameof(Broadcast));
  Hook(typeof(BotEnemiesController),"AddNew",nameof(NewRecord),true);
 }
#endif
}
