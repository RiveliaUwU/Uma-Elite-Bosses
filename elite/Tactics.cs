using System;
using UnityEngine;
using System.Collections.Generic;
namespace UmaSpacing;
public sealed partial class Driver {
 // Native controllers keep responsibility for detecting, aiming, throwing and firing.
 static void SenseProfile(BotSettingsComponents cfg,StyleFight p){
  if(cfg.Look is {} l){
   var look=l.MemberwiseClone().Cast<BotGlobalLookData>();
   if(look.Pointer!=l.Pointer){
    look.LOOK_THROUGH_GRASS=false;
    float cap=Math.Clamp(p.Far*.22f,6,20);
    look.MAX_VISION_GRASS_METERS=Math.Min(l.MAX_VISION_GRASS_METERS,cap);
    look.MAX_VISION_GRASS_METERS_OPT=Math.Min(l.MAX_VISION_GRASS_METERS_OPT,cap+5);
    look.LOOK_THROUGH_GRASS_DIST_METERS=Math.Min(l.LOOK_THROUGH_GRASS_DIST_METERS,4);
    cfg.Look=look;
   }
  }
  if(cfg.Hearing is {} h){
   var hear=h.MemberwiseClone().Cast<BotGlobasHearingSettings>();
   if(hear.Pointer!=h.Pointer){
    hear.HEAR_DELAY_WHEN_PEACE=Math.Max(h.HEAR_DELAY_WHEN_PEACE,.68f-p.Push*.004f);
    hear.CHANCE_TO_HEAR_SIMPLE_SOUND_0_1=Math.Min(h.CHANCE_TO_HEAR_SIMPLE_SOUND_0_1,.84f+.001f*p.Push);
    cfg.Hearing=hear;
   }
  }
  if(cfg.Grenade is {} g){
   var gr=g.MemberwiseClone().Cast<BotGlobalsGrenadeSettings>();
   if(gr.Pointer!=g.Pointer){
    gr.CHEAT_START_GRENADE_PLACE=false;gr.IGNORE_SMOKE_GRENADE=false;
    gr.NO_RUN_FROM_AI_GRENADES=false;
    gr.THROW_GRENADE_SUPPRESS=p.Suppress>=5||p.Push>=75;
    cfg.Grenade=gr;
   }
  }
 }
 static bool Occupied(Unit u){
  var w=u.owner.WeaponManager;
  return u.owner.Medecine?.Using==true||w?.IsChangingWeapon==true||
   w?.Reload?.Reloading==true||w?.Grenades?.ThrowindNow==true;
 }
 static void Light(Unit u,Step s,float now){
  if(now<s.lightAt)return;
  s.lightAt=now+1;
  var sensor=u.owner.LookSensor;
  var clock=u.owner.GameDateTime;
  if(sensor==null||clock==null)return;
  int hour=clock.Calculate().Hour;
  float dist=sensor.VisibleDist;
  if(!float.IsFinite(dist)||dist<=0)return;
  // Only restore our own last cap if the game hasn't already recomputed sight.
  if(s.capped>0&&Math.Abs(dist-s.capped)<.001f)dist=s.original;
  s.capped=0;
  if((hour>=22||hour<5)&&u.owner.NightVision?.UsingNow!=true){
   float cap=Math.Clamp(ProfileFor(u.id,u.leader).Far*.65f,38f,85f);
   if(dist>cap){s.original=dist;s.capped=cap;dist=cap;}
  }
  if(sensor.VisibleDist!=dist)sensor.VisibleDist=dist;
 }
 static bool Waypoint(Unit u,Step s,float max,out Vector3 best){
  best=default;
  if(WaveBridge.GrandPrix&&initialized&&layoutMode!=Deployment.Groupe)return false;
  var ways=u.owner.SpawnBotZone?.PatrolWays;
  if(ways==null||ways.Length==0)return false;
  float top=float.NegativeInfinity;
  int start=rng.Next(ways.Length);
  for(int j=0;j<Math.Min(ways.Length,4);j++){
   var pts=ways[(start+j)%ways.Length]?.Points;
   if(pts==null||pts.Count==0)continue;
   int offset=rng.Next(pts.Count);
   for(int k=0;k<Math.Min(5,pts.Count);k++){
    var item=pts[(offset+k)%pts.Count];if(item==null)continue;
    var point=item.Position;var d=Distance(point,u.pos);
    if(!Valid(point)||d<10||d>max*2.2f||Math.Abs(point.y-u.pos.y)>5)continue;
    float rank=Rand(0,1)+MathF.Cos(Bearing(u.pos,point)-s.heading)*.55f;
    for(int t=0;t<s.count;t++)rank-=Math.Max(0,20-D(point,s.trail[t]))*.14f;
    if(rank>top){top=rank;best=point;}
   }
  }
  return top>-.6f;
 }
 static void AssignAngle(Unit u,Step s,List<Unit> group,float now){
  if(s.angleUntil>now)return;
  s.angleUntil=now+Rand(6,11);
  foreach(var peer in group){
   if(peer==u||D(peer.pos,u.pos)>48||!plans.TryGetValue(peer.owner.Pointer,out var other))continue;
   if(other.expires<=now||other.angleUntil<=now||D(other.mark,s.mark)>14)continue;
   s.side=-other.side;break;
  }
 }
 static void Reposition(Unit u,Step s,List<Unit> group,float now){
  var e=u.owner.Memory.GoalEnemy;
  if(e==null||!e.IsVisible||e.CanShoot||u.owner.Memory.IsUnderFire||!s.visual||now>=s.expires){
   s.blockedAt=0;return;
  }
  var p=Current(u);
  float r=Distance(u.pos,s.mark);
  if(r<Math.Max(13,p.Near)||r>p.Far*1.35f)return;
  if(s.blockedAt==0){s.blockedAt=now;return;}
  if(now<s.retrySide||now-s.blockedAt<4.2f-p.Push*.027f)return;
  s.retrySide=now+Rand(6,10);AssignAngle(u,s,group,now);
  float angle=Bearing(u.pos,s.mark)+s.side*(p.Push>65?1.06f:1.55f);
  if(!Ground(u.pos,Offset(u.pos,angle,Rand(11,Math.Clamp(p.Far*.42f,14,24))),out var dest))return;
  foreach(var peer in group){
   if(peer==u)continue;
   if(D(dest,peer.pos)<6)return;
   if(plans.TryGetValue(peer.owner.Pointer,out var ps)&&ps.sideUntil>now&&D(ps.sideGoal,dest)<9)return;
  }
  if(u.owner.GoToPoint(dest,true,.75f,true,true,true,false,true)==UnityEngine.AI.NavMeshPathStatus.PathComplete){
   s.sideUntil=now+6;s.sideGoal=dest;
   Log("Reposition "+u.id);
  }
 }
}
