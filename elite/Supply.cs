using System;
using UnityEngine;
namespace UmaSpacing;
public sealed partial class Driver {
 internal static void InstallSupply(){
  HookSounds();
  try{
   var harmony=new HarmonyLib.Harmony("rivalia.umabotapi.ammunition");
   var prefix=new HarmonyLib.HarmonyMethod(typeof(Driver).GetMethod(nameof(AllowSupply),System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static));
   foreach(var method in new[]{"AddAmmoToPockets","AddAmmoToMagazines","AddAmmoToMag"}){
    var target=typeof(BotReload).GetMethod(method);
    if(target==null||target.IsStatic){Log("Ammo hook unavailable "+method);continue;}
    harmony.Patch(target,prefix:prefix);Log("Finite ammo "+method);
   }
  }catch(Exception e){Log("Ammo hook failure "+e.GetBaseException());}
 }
 internal static bool AllowSupply(BotReload __instance){
  try{
   var owner=__instance?._owner;
   return owner==null||!plans.TryGetValue(owner.Pointer,out var s)||s.ownerId!=owner.ProfileId;
  }catch{return true;}
 }
 static void SupplySettings(BotSettingsComponents cfg){
  var patrol=cfg.Patrol;
  if(patrol==null)return;
  var own=patrol.MemberwiseClone().Cast<BotGlobalPatrolSettings>();
  if(own.Pointer==patrol.Pointer)return;
  own.CAN_FIND_LOOT=true;own.USE_REAL_LOOTING=true;
  own.CAN_CHECK_MAGAZINE=true;own.CHANCE_TO_SHOOT_DEADBODY=0;
  own.DEAD_BODY_SEE_DIST=24f;
  cfg.Patrol=own;
 }
 static float bodyBudget;
 static bool Scavenge(Unit u,Step s,float now,bool unsafeNow){
  var work=u.owner.DeadBodyWork;
  if(work==null||s.kit.pending!=null)return false;
  if(unsafeNow){
   s.approaching=null;
   if(s.looting){
    s.looting=false;s.inspectAt=now+9;
    work.CancelLootingProcessIfNeeded();work.LeaveBody();
   }
   return false;
  }
  if(s.approaching is {} pending){
   var corpse=pending.Player?.Corpse;
   if(now>=s.leaveAt||!pending.IsFreeFor(u.owner)||corpse==null||corpse.Item==null||corpse.UnlootableCorpseOnDeath||work._activeBody!=null){
    s.approaching=null;return false;
   }
   if(Distance(u.pos,pending.Position)>2)return true;
   s.approaching=null;
   if(BeginKit(s,pending,now)||TryArmor(u,s,pending,now))return true;
   work.StartLook(pending);s.looting=true;s.leaveAt=now+14;
   Log("Inspecting corpse "+u.id);return true;
  }
  if(s.looting){
   if(now>=s.leaveAt||work.ShallLeave){
    s.looting=false;s.inspectAt=now+12;
    work.CancelLootingProcessIfNeeded();work.LeaveBody();return false;
   }
   if(work._lookInProgress||work._activeBody!=null)return true;
   s.looting=false;s.inspectAt=now+8;
  }
  if(now<s.ready||now<s.hold||now<s.inspectAt||now<bodyBudget)return false;
  bodyBudget=now+.25f;
  var reload=u.owner.WeaponManager?.Reload;
  bool low=s.kit.dry||reload!=null&&(reload.NoAmmoForReloadCached||reload.BulletCount<=5);
  s.inspectAt=now+(low?Rand(2,4):Rand(5,9));
  if(work._lookInProgress||work._activeBody!=null)return false;
  work.CheckBodies();
  var bodies=work._bodies;
  if(bodies==null)return false;
  DeadBody best=null;float range=low?24f:15f;
  for(int j=0;j<Math.Min(16,bodies.Count);j++){
   var body=bodies[j];
   if(body==null||!body.IsFound||!body.IsOnNavMesh||!body.IsFreeFor(u.owner))continue;
   if(body.Pointer==s.lastBody&&now<s.ignoreUntil)continue;
   var pos=body.Position;float d=Distance(pos,u.pos);
   if(!Valid(pos)||d>range||Math.Abs(pos.y-u.pos.y)>3)continue;
   var corpse=body.Player?.Corpse;
   if(corpse==null||corpse.UnlootableCorpseOnDeath||corpse.Item==null)continue;
   bool taken=false;
   foreach(var plan in plans.Values)if((plan.looting||plan.approaching!=null||plan.kit.source!=null||plan.kit.armor)&&plan.lastBody==body.Pointer){taken=true;break;}
   if(!taken){range=d;best=body;}
  }
  if(best==null)return false;
  s.lastBody=best.Pointer;s.ignoreUntil=now+60;
  if(range>2){
   if(!Ground(u.pos,best.Position,out var near,1)||Distance(near,best.Position)>1.2f)return false;
   if(u.owner.GoToPoint(near,true,.65f,true,true,true,false,true)!=UnityEngine.AI.NavMeshPathStatus.PathComplete)return false;
   s.approaching=best;s.leaveAt=now+18;return true;
  }
  if(BeginKit(s,best,now)||TryArmor(u,s,best,now))return true;
  work.StartLook(best);
  s.looting=true;s.leaveAt=now+14;
  Log("Inspecting corpse "+u.id);return true;
 }
}
