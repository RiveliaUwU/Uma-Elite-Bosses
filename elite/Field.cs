using System;
using System.Collections.Generic;
using UnityEngine;
using EFT.InventoryLogic;
using ES=EFT.InventoryLogic.EquipmentSlot;
namespace UmaSpacing;
public sealed partial class Driver {
 internal sealed class Field {
  public float seen=-100,heard=-100,action,med,stim,grenade,feint,peek,stop,healthAt;
  public float health=1;
  public Vector3 retreat;
  public bool returning;
  public string gun;
  public int rounds,shots,threshold=2;
  readonly IntPtr[] targets=new IntPtr[6];
  readonly float[] times=new float[6];
  public void See(IntPtr id,float now){
   seen=now;
   int slot=0;
   for(int i=0;i<targets.Length;i++){
    if(targets[i]==id){slot=i;break;}
    if(times[i]<times[slot])slot=i;
   }
   targets[slot]=id;times[slot]=now+9;
  }
  public int Contacts(float now){
   int n=0;foreach(float t in times)if(t>now)n++;return n;
  }
  public bool Relocate(string id,int count,bool sniper,float now){
   if(gun!=id||!sniper||now-seen>6)shots=0;
   else if(count<rounds&&count>=0)shots+=rounds-count;
   gun=id;rounds=count;return shots>=threshold;
  }
 }
 internal static bool Better(int grade,float hp,float max,int oldGrade,float oldHp,float oldMax)=>
  grade>=oldGrade&&grade>0&&max>0&&hp>=max*.55f&&hp>oldHp+4&&
  (oldMax<=0||hp/max>oldHp/oldMax+.08f||grade>oldGrade);
 internal static bool ClearBlast(float range,float age,float nearest)=>range>=14&&range<=29&&age>=1&&age<=4.5f&&nearest>13;
#if MOCK
 static void HookSounds(){}
 static bool Roof(Vector3 p)=>false;
 static bool TryArmor(Unit u,Step s,DeadBody b,float now)=>false;
 static bool FieldTick(Unit u,Step s,List<Unit> g,float now,bool danger)=>false;
#else
 static void HookSounds(){
  try{
   var hook=new HarmonyLib.Harmony("rivalia.umabotapi.hearing");
   var post=typeof(Driver).GetMethod(nameof(Heard),System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
   hook.Patch(typeof(BotHearingSensor).GetMethod("SoundHeared"),postfix:new HarmonyLib.HarmonyMethod(post));
  }catch(Exception e){Error(e);}
 }
 static void Heard(BotHearingSensor __instance,EFT.IPlayer __0,Vector3 __1,float __2,bool __3,AISoundType __4){
  if(!__3||__0==null||!Valid(__1))return;
  try{
   var owner=__instance._botOwner;
   if(owner==null||!plans.TryGetValue(owner.Pointer,out var s)||!owner.BotsGroup.IsEnemy(__0))return;
   float now=Time.realtimeSinceStartup;
   var f=s.field;
   if(now-f.seen<5||now-f.heard<2||s.kit.dry)return;
   bool step=__4==AISoundType.step;
   // Inspect only the source of a confirmed audible simple sound, never its position.
   bool reload=step&&__0.TryCast<EFT.Player>()?.HandsController?.TryCast<EFT.Player.FirearmController>()?.IsInReloadOperation()==true;
   f.heard=now;
   s.mark=Offset(__1,Rand(-3.14f,3.14f),step?Rand(2,5):Rand(5,11));
   s.expires=now+(step?9:16);s.visual=false;s.moving=false;
   Publish(owner.Pointer,s.mark,now,false);
   s.due=now+(reload?Rand(.15f,.5f):Rand(.35f,1.1f));s.scan=s.due;
  }catch(Exception e){Error(e);}
 }
 static readonly ES[] armorSlots={ES.ArmorVest,ES.Headwear};
 static bool TryArmor(Unit u,Step s,DeadBody b,float now){
  var k=s.kit;
  if(k.pending!=null||k.dry||k.source!=null)return false;
  var body=b.Player?.Corpse?.Item?.TryCast<InventoryEquipment>();
  foreach(var slot in armorSlots){
   var dest=u.bot.Inventory?.Equipment?.GetSlot(slot);
   var next=body?.GetSlot(slot)?.ContainedItem?.TryCast<ArmoredEquipment>();
   var old=dest?.ContainedItem;
   var a=next?.Armor;var o=old?.TryCast<ArmoredEquipment>()?.Armor;
   if(dest==null||a?.Repairable==null||old!=null&&o?.Repairable==null)continue;
   if(!Better((int)a.ArmorClass,a.Repairable.Durability,a.Repairable.MaxDurability,o==null?0:(int)o.ArmorClass,
      o?.Repairable?.Durability??0,o?.Repairable?.MaxDurability??0))continue;
   if(Transfer(u,k,next,dest.CreateItemAddress(),old,now)){k.slot=slot;k.armor=true;return true;}
  }
  return false;
 }
 static Vector3 High(Vector3 p,float h)=>new(p.x,p.y+h,p.z);
 static int mask;
 static int Walls(){
  if(mask==0)foreach(var layer in new[]{"HighPolyCollider","LowPolyCollider","Terrain","Default"}){
   int i=LayerMask.NameToLayer(layer);if(i>=0)mask|=1<<i;
  }
  return mask;
 }
 static bool Roof(Vector3 p)=>Physics.Linecast(High(p,1.7f),High(p,6),Walls(),QueryTriggerInteraction.Ignore);
 static bool Blocked(Vector3 p,Vector3 mark)=>Physics.Linecast(High(p,1.4f),High(mark,1.45f),Walls(),QueryTriggerInteraction.Ignore);
 static bool Treat(Unit u,Field f,float now){
  if(now<f.med)return false;
  f.med=now+3;
  var meds=u.owner.Medecine;
  var aid=meds?.FirstAid;
  if(aid!=null&&aid.HaveSmth2Use&&aid.Have2Do&&aid.CanUseByTime()&&aid.ShallStartUse()){
   aid.ApplyToSelf(new Il2CppSystem.Nullable<int>(),null);return true;
  }
  var stim=meds?.Stimulators;
  if(now>=f.stim&&f.health<.48f&&stim!=null&&stim.HaveSmt&&stim.CanUseNow()){
   f.stim=now+100;stim.TryApply(false,new Il2CppSystem.Nullable<int>(),null);return true;
  }
  return false;
 }
 static bool FieldTick(Unit u,Step s,List<Unit> g,float now,bool danger){
  var f=s.field;var o=u.owner;
  if(now>=f.healthAt){
   f.healthAt=now+1;
   var hp=o.HealthController.GetBodyPartHealth(EBodyPart.Common,false);
   if(hp.Maximum>0)f.health=hp.Current/hp.Maximum;
  }
  var w=o.WeaponManager;
  bool sniper=w?.CurrentWeapon?.WeapClass is "sniperRifle" or "sniper" or "dmr" or "marksmanRifle";
  bool shift=f.Relocate(w?.CurrentWeapon?.Id,w?.Reload?.BulletCount??0,sniper,now);
  bool hurt=Critical(u.id,f.health);
  if(hurt&&!danger&&(o.Memory.IsInCover||now-f.seen>4)&&Treat(u,f,now))return true;
  if(!s.visual||now>=s.expires)return false;
  int friends=1;float nearest=999;
  foreach(var m in g)if(m!=u){
   if(Distance(m.pos,u.pos)<26)friends++;
   nearest=Math.Min(nearest,Distance(m.pos,s.mark));
   if(plans.TryGetValue(m.owner.Pointer,out var peer)){
    if(peer.moving)nearest=Math.Min(nearest,Distance(peer.goal,s.mark));
    if(peer.sideUntil>now)nearest=Math.Min(nearest,Distance(peer.sideGoal,s.mark));
   }
  }
  bool pressure=f.Contacts(now)>friends;
  bool withdraw=hurt||pressure||now<s.hunt.pressureUntil;
  if(withdraw)s.fight.defend=now+2;
  float age=now-f.seen,range=Distance(u.pos,s.mark);
  var p=Current(u);
  if(now>=f.stop&&!withdraw&&!danger&&now>=f.grenade&&ClearBlast(range,age,nearest)&&(p.Push>=70||p.Suppress>=5)){
   f.grenade=now+8;
   var gr=w?.Grenades;
   if(gr!=null&&gr.HaveGrenade&&gr.CanThrowGrenade(s.mark)&&o.SuppressGrenade.Init(s.mark,AIGreandeAng.ang45)){
    f.grenade=now+32;f.action=f.stop=s.hold=now+3;return true;
   }
  }
  bool hide=u.id is "Rice Shower" or "Stay Gold";
  if(!danger&&!withdraw&&age<5&&hide&&!shift){s.hold=Math.Max(s.hold,f.seen+5);return true;}
  if(withdraw&&f.returning){f.returning=false;f.action=0;}
  if(now<f.action)return now<f.stop;
  f.action=now+Rand(.9f,1.45f);
  bool feign=u.id=="Gold Ship"&&(!danger||s.hunt.camping)&&age<5&&now>=f.feint&&!withdraw;
  bool peek=!o.Memory.IsUnderFire&&danger&&!withdraw&&!shift&&o.Memory.IsInCover&&o.Memory.GoalEnemy?.CanShoot==false&&now>=f.peek;
  bool circle=now<s.hunt.flankUntil&&now>=s.retrySide&&!withdraw&&!peek&&!shift&&!feign&&range>12&&
    (!hide||range<25)&&(!sniper||range<45);
  bool back=withdraw||feign;
  bool returning=f.returning&&!withdraw&&!shift&&Distance(u.pos,f.retreat)<5;f.returning=false;
  if(!circle&&!returning&&!shift&&!peek&&!back)return false;
  if(back&&o.Memory.IsInCover&&!danger){s.hold=now+1;return true;}
  float angle=Bearing(u.pos,s.mark);
  Vector3 dest=default;float best=float.NegativeInfinity;
  for(int j=0;j<(returning?1:4);j++){
   float dir=angle+(back?3.14f:0)+(j%2==0?1:-1)*s.side*(back?Rand(.18f,1.1f):Rand(1.15f,1.97f));
   if(circle)dir=angle+s.side*Rand(.68f,1.35f);
   var test=returning?f.retreat:Offset(u.pos,dir,peek?Rand(1.5f,3):circle?Rand(13,Math.Clamp(range*.85f,15,34)):Rand(11,21));
   if(!Ground(u.pos,test,out var d,returning||peek?.65f:10))continue;
   bool wall=Blocked(d,s.mark);
   if(peek&&!returning&&wall||back&&!returning&&Distance(d,s.mark)<range+3)continue;
   bool taken=false;
   foreach(var m in g)if(m!=u&&(Distance(m.pos,d)<3||plans.TryGetValue(m.owner.Pointer,out var t)&&
     (t.sideUntil>now&&Distance(t.sideGoal,d)<5||t.moving&&Distance(t.goal,d)<5)))taken=true;
   if(taken)continue;
   float score=(wall==(back||hide||circle)?3:0)+(Roof(d)?.5f:0)+Rand(0,1);
   if(score>best){best=score;dest=d;}
  }
  if(best<0)return false;
  o.SetTargetMoveSpeed(back?1:Speed(u));
  if(o.GoToPoint(dest,true,.5f,true,true,true,false,true)!=UnityEngine.AI.NavMeshPathStatus.PathComplete)return false;
  if(back||circle||shift){s.pace.escape=dest;s.pace.escapeUntil=now+(back?2.25f:1.55f);}
  if(circle){s.retrySide=now+Rand(8,13);s.side=-s.side;}
  if(peek&&!returning){f.retreat=u.pos;f.returning=true;f.peek=now+10;}
  if(feign){f.feint=now+26;s.hold=now+Rand(8,12);}
  if(shift){f.shots=0;f.threshold=rng.Next(2,4);}
  f.action=now+(f.returning?2.3f:Rand(5,8));s.sideGoal=dest;s.sideUntil=f.stop=now+(f.returning?2.3f:4);
  return true;
 }
#endif
}
