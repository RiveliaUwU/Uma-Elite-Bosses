using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using EFT.InventoryLogic;
using ES=EFT.InventoryLogic.EquipmentSlot;
namespace UmaSpacing;
public sealed partial class Driver {
 internal sealed class Hunt {
  public float switchAt,doorAt,fleeAt,avoidUntil,flankUntil,anchorAt,lastLook=-99,areaAt,pinnedAt=-1,pressureUntil;
  public int stalls;
  public IntPtr target;
  public Vector3 anchor,avoid;
  public bool camping;
  public readonly Vector3[] sectors=new Vector3[24];
  public int visited;
  public void Sight(IntPtr who,Vector3 position,float now){
   if(who!=target||now-lastLook>2||Distance(position,anchor)>3.5f){
    target=who;anchor=position;anchorAt=now;camping=false;flankUntil=0;
   }
   lastLook=now;
   if(now-anchorAt>=6){camping=true;flankUntil=now+10;}
  }
  public void Jam(Vector3 dest,float now){
   stalls=Math.Min(4,stalls+1);avoid=dest;avoidUntil=now+12+stalls*4;
  }
  public float Penalty(Vector3 p,float now){
   float cost=now<avoidUntil?Math.Max(0,27-Distance(avoid,p))*.4f:0;
   for(int i=0;i<Math.Min(visited,sectors.Length);i++)
    cost+=Math.Max(0,38-Distance(p,sectors[i]))*.058f;
   return cost;
  }
  public void Visit(Vector3 p){
   if(visited!=0&&Distance(sectors[(visited-1)%sectors.Length],p)<20)return;
   sectors[visited++%sectors.Length]=p;
  }
 }
 internal static float WeaponFit(StyleFight profile,string type,float range){
  var fit=Armed(profile,type);
  float near=fit.Near,far=fit.Far;
  // A cautious preferred distance should not make a loaded SMG worse than a sidearm indoors.
  if(type is "smg" or "submachineGun" or "shotgun")near=Math.Min(near,4);
  if(type is "assaultRifle" or "assaultCarbine")near=Math.Min(near,10);
  if(type is "pistol" or "revolver")near=2;
  float penalty=Math.Max(0,near-range)/Math.Max(near,1)*90+Math.Max(0,range-far)/Math.Max(1,far)*60;
  float bonus=type switch{
   "sniper" or "sniperRifle"=>range>=80?22:0,
   "dmr" or "marksmanRifle"=>range>=45?16:0,
   "assaultRifle" or "assaultCarbine"=>range>=10&&range<=65?14:5,
   "smg" or "submachineGun" or "shotgun"=>range<=24?22:0,
   "pistol" or "revolver"=>range<11?4:-10,_=>0};
  return bonus-penalty;
 }
 static bool SwitchRange(Unit u,Step s,float now){
  var h=s.hunt;
  if(now<h.switchAt||s.kit.pending!=null||s.kit.source!=null||s.kit.dry||!s.visual||now-h.lastLook>1.3f)return false;
  h.switchAt=now+.95f;
  var owner=u.owner;var wm=owner.WeaponManager;var current=wm?.CurrentWeapon;
  var eq=u.bot.Inventory?.Equipment;
  if(current==null||eq==null||wm.Selector==null||current.IsStationaryWeapon||owner.Memory.IsUnderFire)return false;
  float r=Distance(u.pos,s.mark);
  if(!float.IsFinite(r)||r<=0)return false;
  var profile=ProfileFor(u.id,u.leader);
  float baseScore=WeaponFit(profile,current.WeapClass,r),best=baseScore+12;
  ES pick=default;
  bool found=false;
  foreach(var slot in arms){
   Weapon gun=Gun(eq,slot);
   if(gun==null||gun.Id==current.Id||!Loaded(gun))continue;
   float score=WeaponFit(profile,gun.WeapClass,r);
   if(score>best){best=score;pick=slot;found=true;}
  }
  if(!found||!wm.Selector.TryChangeToSlot(pick,pick==ES.FirstPrimaryWeapon,null))return false;
  h.switchAt=now+6;s.kit.next=now+1.6f;s.field.shots=0;s.fight.next=0;
  Log($"Range switch {u.id} {pick} {r:F0}m");return true;
 }
 static readonly List<Vector3> sites=new();
 static readonly List<int> densities=new();
 static void ResetSites(){
  sites.Clear();densities.Clear();
#if !MOCK
  bins=null;cursor=0;indexed=false;
#endif
 }
 internal static void Record(Vector3 p){
  if(!Valid(p))return;
  for(int j=0;j<sites.Count;j++)if(Math.Abs(p.y-sites[j].y)<2.5f&&D(p,sites[j])<18){
   densities[j]++;return;
  }
  if(sites.Count<512){sites.Add(p);densities.Add(1);}
 }
 static bool Hotspot(Unit u,Step s,List<Unit> g,float now,out Vector3 dest){
  dest=default;if(sites.Count==0)return false;
  float best=-100;
  int start=rng.Next(sites.Count);
  for(int k=0;k<Math.Min(64,sites.Count);k++){
   int i=(start+k)%sites.Count;var p=sites[i];float d=Distance(u.pos,p);
   if(d<15||d>210||Math.Abs(p.y-u.pos.y)>13)continue;
   float value=Math.Min(8,densities[i])*.66f+Rand(0,2)-s.hunt.Penalty(p,now);
   if(u.id=="Manhattan Cafe")value+=Math.Clamp(p.y-u.pos.y,-3,6)*.8f;
   foreach(var m in g)if(m!=u&&plans.TryGetValue(m.owner.Pointer,out var other)&&other.moving&&Distance(p,other.goal)<22)value-=5;
   if(value>best){dest=p;best=value;}
  }
  return best>0;
 }
 static void IndexSites(){
#if !MOCK
  if(indexed)return;
  if(bins==null){
   indexed=true;
   bins=UnityEngine.Object.FindObjectsOfType<EFT.Interactive.LootableContainer>();
   if(bins==null)return;
   indexed=false;
  }
  int end=Math.Min(cursor+24,bins.Length);
  while(cursor<end){
   var b=bins[cursor++];if(b!=null)Record(b.transform.position);
  }
  if(cursor>=bins.Length){indexed=true;bins=null;Log("Container areas "+sites.Count);}
#endif
 }
#if !MOCK
 static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<EFT.Interactive.LootableContainer> bins;
 static int cursor;
 static bool indexed;
#endif
 static bool Emergency(Unit u,Step s,float now,bool busy){
  var o=u.owner;var h=s.hunt;
  var grenade=o.BewareGrenade?.GrenadeDangerPoint;
  if(grenade!=null&&grenade.IsActive()&&grenade.ShallRunAway()){
   s.approaching=null;s.moving=false;s.hold=now+1;s.field.stop=0;s.field.returning=false;
   if(s.looting){s.looting=false;o.DeadBodyWork?.CancelLootingProcessIfNeeded();o.DeadBodyWork?.LeaveBody();}
   if(now<h.fleeAt||busy)return true;
   h.fleeAt=now+1.25f;
   Vector3 danger=grenade.DangerPoint;
   if(!Valid(danger))return true;
   float best=Distance(u.pos,danger)+3;Vector3 escape=default;bool found=false;
   float away=Bearing(danger,u.pos);
   for(int i=0;i<4;i++){
    var goal=Offset(u.pos,away+(i%2==0?1:-1)*s.side*i*.51f,Rand(10,18));
    if(!Ground(u.pos,goal,out var p,4)||!grenade.IsCoverSafe(p))continue;
    float d=Distance(p,danger);if(d>best){escape=p;best=d;found=true;}
   }
   if(found){o.SetTargetMoveSpeed(1);if(o.GoToPoint(escape,true,.5f,true,true,true,false,true)==NavMeshPathStatus.PathComplete){s.pace.escape=escape;s.pace.escapeUntil=now+1.6f;}}
   return true;
  }
  var door=o.DoorOpener;
  if(door!=null&&door.Interacting){s.check=now+4;return true;}
  if(!busy&&s.moving&&now>=h.doorAt&&door!=null&&door.NearDoor&&door.HaveDoorToOpen&&
     !o.Memory.IsUnderFire&&o.Memory.GoalEnemy?.IsVisible!=true){
   h.doorAt=now+3;
   if(door.TryPassCurrentDoor()){s.check=now+5;s.due=now+1;return true;}
   h.Jam(s.goal,now);s.moving=false;s.heading+=s.side*1.65f;s.due=now;
  }
  return false;
 }
 internal static bool Rage(string name,float hp)=>name=="Orfevre"&&hp>=.4f&&hp<.8f;
 internal static bool Critical(string name,float hp)=>hp<(name=="Orfevre"?.4f:name=="Oguri Cap"?.46f:.57f);
 static void Pressure(Unit u,Step s,float now){
  var h=s.hunt;
  if(u.owner.Memory.IsUnderFire){
   if(h.pinnedAt<0)h.pinnedAt=now;
   if(now-h.pinnedAt>(u.id=="Oguri Cap"?2.5f:1.15f))h.pressureUntil=now+2.7f;
  }else h.pinnedAt=-1;
  if(now<h.pressureUntil)s.fight.defend=now+1;
  if(Rage(u.id,s.field.health))s.fight.fury=now+1;
 }
}
