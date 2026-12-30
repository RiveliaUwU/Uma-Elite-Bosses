using System;
using Mode=BotsGroup.BotCurrentTactic;
namespace UmaSpacing;
public sealed partial class Driver {
 internal readonly record struct StyleFight(float Near,float Far,Mode Inside,Mode Beyond,float Auto,float Burst,float Suppress,float Push);
 internal static StyleFight ProfileFor(string name,bool leader)=>name switch{
  "Orfevre"=>new(18,55,Mode.Attack,Mode.Attack,83,.31f,6,92),
  "Manhattan Cafe"=>new(65,145,Mode.Ambush,Mode.Protect,4,.11f,2,10),
  "Rice Shower"=>new(10,32,Mode.Ambush,Mode.Protect,62,.19f,3,33),
  "Sakura Chiyono O"=>new(15,48,Mode.Protect,Mode.Attack,76,.25f,5,67),
  "Inari One"=>new(5,20,Mode.Attack,Mode.Attack,98,.39f,3,95),
  "Oguri Cap"=>new(15,45,Mode.Attack,Mode.Attack,87,.32f,5,85),
  "Tamamo Cross"=>new(12,40,Mode.Attack,Mode.Attack,82,.24f,4,80),
  "Agnes Tachyon"=>new(25,65,Mode.Ambush,Mode.Protect,46,.18f,4,40),
  "Symboli Rudolf"=>new(25,60,Mode.Protect,Mode.Protect,58,.21f,6,45),
  "Stay Gold"=>new(60,140,Mode.Ambush,Mode.Ambush,5,.12f,2,12),
  "Gold Ship" when leader=>new(12,70,Mode.Attack,Mode.Protect,68,.28f,5,65),
  "Gold Ship"=>new(20,65,Mode.Protect,Mode.Attack,60,.23f,4,55),
  "Hishi Amazon"=>new(8,28,Mode.Protect,Mode.Protect,91,.34f,5,60),
  "Daiwa Scarlet"=>new(15,45,Mode.Protect,Mode.Attack,74,.24f,5,60),
  "T.M. Opera O"=>new(25,70,Mode.Protect,Mode.Protect,80,.36f,8,42),
  "Tokai Teio"=>new(10,35,Mode.Attack,Mode.Attack,88,.23f,3,82),
  "Narita Brian"=>new(45,105,Mode.Ambush,Mode.Protect,15,.14f,3,22),
  _=>throw new ArgumentOutOfRangeException(nameof(name))
 };
 internal static StyleFight Armed(StyleFight p,string type){
  float caution=1-Math.Clamp(p.Push/100f,0,1);
  StyleFight Fit(float near,float shift,float far,float reach,float auto,float burst)=>
   p with {Near=near+shift*caution,Far=far+reach*caution,Auto=auto,Burst=burst};
  return type switch{
   "sniperRifle" or "sniper" =>Fit(50,40,130,65,0,.1f),
   "marksmanRifle" or "dmr" =>Fit(30,33,95,58,0,.12f),
   "assaultRifle" or "assaultCarbine"=>Fit(11,19,44,33,Math.Clamp(p.Auto,28,95),p.Burst),
   "pistol" or "revolver"=>Fit(4,7,16,10,0,.10f),
   "smg" or "submachineGun"=>Fit(7,18,19,18,Math.Clamp(p.Auto,52,98),Math.Min(.32f,p.Burst)),
   "shotgun"=>Fit(4,7,16,11,0,.14f),
   _=>p
  };
 }
 static StyleFight Current(Unit u)=>Armed(ProfileFor(u.id,u.leader),u.owner.WeaponManager?.CurrentWeapon?.WeapClass);
 sealed class CombatState {
  public float defend,fury;
  public StyleFight applied;
  public IntPtr settings,target;
  public float next,release,retry,engaged; public bool active; public int band;
  public bool changed;
  public Mode previous,last;
 }
 internal static Mode ChooseMode(StyleFight p,float distance)=>distance<p.Near?Mode.Protect:distance>p.Far?p.Beyond:p.Inside;
 // Clone only the affected IL2CPP containers. Preserve current vision, difficulty and weapon state.
 static void Configure(Unit u,CombatState state,StyleFight p,float now){
  if(now<state.retry&&p==state.applied)return;
  var original=u.owner.Settings;
  if(original==null||(original.Pointer==state.settings&&p==state.applied))return;
  state.retry=now+5;state.applied=p;state.next=0;state.band=-1;
  var files=original.FileSettings;
  if(files?.Shoot==null||files.Mind==null)return;
  var own=original.MemberwiseClone().Cast<BotSettings>();
  var cfg=files.MemberwiseClone().Cast<BotSettingsComponents>();
  var fire=files.Shoot.MemberwiseClone().Cast<BotGlobalShootData>();
  var mind=files.Mind.MemberwiseClone().Cast<BotGlobalsMindSettings>();
  if(own.Pointer==original.Pointer||cfg.Pointer==files.Pointer||fire.Pointer==files.Shoot.Pointer||mind.Pointer==files.Mind.Pointer)return;
  fire.FAR_DIST_ENEMY=p.Far;fire.FAR_DIST_ENEMY_SQR=p.Far*p.Far;
  fire.FAR_DISTANCE_ALL_WEAPONS=p.Far;
  fire.BASE_AUTOMATIC_TIME=p.Burst;
  fire.CHANCE_TO_CHANGE_TO_AUTOMATIC_FIRE_100=p.Auto;
  fire.SUPPRESS_BY_SHOOT_TIME=p.Suppress;
  mind.DIST_TO_STOP_RUN_ENEMY=p.Near;
  mind.ATTACK_IMMEDIATLY_CHANCE_0_100=p.Push;
  mind.AMBUSH_WHEN_UNDER_FIRE=p.Inside==Mode.Ambush;
  fire.DITANCE_TO_ON_AUTO_FIRE=Math.Clamp(p.Auto*.29f,5,28);
  fire.DITANCE_TO_OFF_AUTO_FIRE=fire.DITANCE_TO_ON_AUTO_FIRE+6;
  fire.TRY_CHANGE_WEAPON_INSTEAD_RELOAD=true;
  fire.CHANCE_TO_CHANGE_WEAPON_INSTEAD_RELOAD=Math.Clamp(p.Push,35,90);
  SenseProfile(cfg,p);SupplySettings(cfg);
  TuneAim(cfg,fire,u.id,u.leader);
  cfg.Shoot=fire;cfg.Mind=mind;own.FileSettings=cfg;
  u.owner.Settings=own;
  state.settings=own.Pointer;
  Log($"Combat profile {u.id} {p.Near}-{p.Far}m auto={p.Auto}%");
 }
 static void Combat(Unit u,CombatState s,float now,bool busy,bool dry){
  var p=Current(u);
  try{Configure(u,s,p,now);}catch(Exception e){s.retry=now+30;Error(e);}
  if(busy)return;
  var enemy=u.owner.Memory.GoalEnemy;
  var tactics=u.owner.Tactic;
  if(tactics==null)return;
  if(enemy==null||!enemy.IsVisible){
   s.active=false;
   if(s.changed&&now>=s.release){
    s.changed=false;
    if(tactics.Tactic==s.last)tactics.SetTactic(s.previous,false,0f);
   }
   return;
  }
  s.release=now+3;
  float d=enemy.Distance;
  if(!float.IsFinite(d)||d<=0)return;
  if(!s.active||s.target!=enemy.Pointer){s.target=enemy.Pointer;s.active=true;s.engaged=now;s.next=0;s.band=-1;}
  dry|=now<s.defend;
  int band=dry?3:d<p.Near?0:d>p.Far?2:1;
  if(now<s.next&&band==s.band)return;
  if(s.band!=band)s.engaged=now;
  s.band=band;
  s.next=now+Rand(1.7f,3.3f);
  Mode desired=dry?Mode.Protect:ChooseMode(p,d);
  if(band==1){
   float duration=now-s.engaged;
   if(u.id=="Gold Ship"){
    desired=rng.Next(3) switch{0=>Mode.Ambush,1=>Mode.Attack,_=>Mode.Protect};
    s.next=now+Rand(4,8);
   }else if(u.owner.Memory.IsUnderFire){
    // Break pressure when pinned. Aggressive fighters recover sooner.
    desired=Mode.Protect;s.next=now+Rand(1,2.4f);
   }else if(duration>6 && p.Inside==Mode.Attack && rng.Next(100)>=p.Push){
    desired=Mode.Protect;s.next=now+Rand(1,2);
   }else if(duration>4 && p.Inside==Mode.Protect && p.Beyond==Mode.Attack && d>(p.Near+p.Far)*.5f && rng.Next(100)<p.Push){
    desired=Mode.Attack;
   }
  }
  if(!dry&&now<s.fury&&d>=p.Near*.65f&&!u.owner.Memory.IsUnderFire)desired=Mode.Attack;
  if(tactics.Tactic==desired)return;
  if(!s.changed)s.previous=tactics.Tactic;
  tactics.SetTactic(desired,false,0f);
  s.changed=true;s.last=desired;
 }
}
