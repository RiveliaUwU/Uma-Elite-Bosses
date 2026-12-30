using System;
using UnityEngine;
namespace UmaSpacing;
public sealed partial class Driver {
 sealed class Pace {
  public bool active,started;
  public float original,applied,accel,boosted,end,rest,escapeUntil;
  public Vector3 escape;
 }
 internal static float SprintFactor(Stride style,string weapon,float hp,float burden){
  float gear=weapon switch{
   "sniperRifle" or "sniper" or "machinegun" or "machineGun"=>.60f,
   "marksmanRifle" or "dmr"=>.78f,_=>1f};
  float healthy=Math.Clamp((hp-.32f)/.48f,0f,1f);
  return 1f+.01f*style.Bonus*gear*healthy*(1-Math.Clamp(burden,0,1));
 }
 static void Release(Unit u,Step s,float now){
  var p=s.pace;
  if(!p.active)return;
  var o=u.owner;var m=o.Mover;
  p.active=false;p.rest=now+StrideFor(u.id).Rest*Rand(.86f,1.14f);
  if(m!=null&&p.applied>0){
   m.SetSprintSpeed(p.original);
  }
  var phys=u.bot.Physical;
  if(phys!=null&&p.boosted>0&&Math.Abs(phys.SprintAcceleration-p.boosted)<.001f)
   phys.SprintAcceleration=p.accel;
  if(p.started&&m?.Sprinting==true)o.Sprint(false,false);
  p.started=false;
 }
 static void RunPace(Unit u,Step s,float now,bool busy){
  var p=s.pace;var o=u.owner;
  bool escape=now<p.escapeUntil;
  bool stop=busy||now<s.ready||s.looting||s.approaching!=null||s.kit.source!=null||s.kit.pending!=null||
    o.DoorOpener?.Interacting==true||o.DoorOpener?.NearDoor==true||
    (!escape&&(!s.moving||now<s.hold||o.Memory.IsUnderFire||o.Memory.GoalEnemy?.IsVisible==true||now<s.hunt.avoidUntil));
  if(stop||p.active&&now>=p.end){Release(u,s,now);return;}
  if(!p.active&&!escape&&now<p.rest)return;
  var stride=StrideFor(u.id);
  var dest=escape?p.escape:s.goal;
  var remaining=Distance(u.pos,dest);
  bool stealth=u.id is "Rice Shower" or "Manhattan Cafe" or "Stay Gold";
  bool close=now<s.expires&&Distance(u.pos,s.mark)<(stealth?45:16);
  if(remaining<(escape?3:p.active?7:stride.Start)||(!escape&&close)){
   Release(u,s,now);return;
  }
  var phys=u.bot.Physical;var mover=o.Mover;
  if(phys==null||mover==null||mover.NoSprint||phys.Exhausted||s.field.health<.32f||
     (!p.active&&(!phys.CanSprint||!o.CanSprintPlayer))){Release(u,s,now);return;}
  float stamina=phys.StaminaCapacity>0&&phys.Stamina!=null?phys.Stamina.Current/phys.StaminaCapacity:1;
  if(stamina<(escape?.08f:p.active?.25f:.60f)){Release(u,s,now);return;}
  if(p.active){
   if(!mover.Sprinting)Release(u,s,now);
   return;
  }
  p.active=true;p.started=!mover.Sprinting;
  p.original=BotMover.MaxSprintSpeed;p.applied=p.boosted=0;
  p.end=now+(escape?2.3f:stride.Run*(u.id=="Gold Ship"?Rand(.54f,1.48f):Rand(.88f,1.12f)));
  if(p.started)o.Sprint(true,false);
  if(float.IsFinite(p.original)&&p.original>0){
   var factor=SprintFactor(stride,o.WeaponManager?.CurrentWeapon?.WeapClass,s.field.health,phys.SprintOverweight);
   p.applied=p.original*factor;
   p.accel=phys.SprintAcceleration;
   if(float.IsFinite(p.accel)&&p.accel>0){
    p.boosted=p.accel*factor;
    phys.SprintAcceleration=p.boosted;
   }
   mover.SetSprintSpeed(p.applied);
  }
 }
 static void UpdatePace(Unit u,Step s,float now,bool busy){
  try{RunPace(u,s,now,busy);}
  catch(Exception e){Error(e);try{Release(u,s,now);}catch(Exception err){Error(err);}}
 }
}
