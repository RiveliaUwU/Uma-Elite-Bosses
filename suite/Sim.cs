using UnityEngine;
using UnityEngine.AI;
using EFT;
using UmaSpacing;
{
 var x=new Driver.Field();var y=new Driver.Field();
 x.See((IntPtr)1,1);x.See((IntPtr)1,2);x.See((IntPtr)2,3);
 Check(x.Contacts(4)==2&&y.Contacts(4)==0,"personal sightings without duplicates");
 Check(x.Contacts(11)==1&&x.Contacts(12)==0,"independent threat expiry");
 Check(!x.Relocate("a",5,true,3)&&!x.Relocate("a",4,true,4)&&x.Relocate("a",3,true,5),"sniper after two rounds");
 Check(!x.Relocate("b",1,true,5)&&!x.Relocate("b",0,false,6),"weapon change clears counter");
 x.threshold=3;x.See((IntPtr)1,10);
 Check(!x.Relocate("c",6,true,10)&&!x.Relocate("c",4,true,11)&&x.Relocate("c",3,true,12),"third round threshold");
 Check(!x.Relocate("c",2,true,18),"expired combat clears shots");
 Check(Driver.Better(6,45,50,6,24,50)&&!Driver.Better(5,60,60,6,24,50)&&!Driver.Better(6,40,90,6,30,50),"armor grade and durability");
 Check(Driver.ClearBlast(20,2,18)&&!Driver.ClearBlast(20,2,8)&&!Driver.ClearBlast(11,2,20)&&!Driver.ClearBlast(20,6,20),"grenade distance allies and age");
}
var w=Comfort.Common.Singleton<GameWorld>.Instance;
var driver=new Driver(IntPtr.Zero);
void Tick(float t){Time.time=Time.realtimeSinceStartup=t;driver.Update();}
void Check(bool ok,string s){if(!ok)throw new Exception(s);Console.WriteLine("OK "+s);}
Player Spawn(string role,string name,BotsGroup team){
 var p=new Player{IsAI=true};
 p.Profile.Info.Nickname=name;p.Profile.Info.Settings.Role=role;
 p.AIData.BotOwner.BotsGroup=team;team.BotGroupHostility.own.Add(p);
 w.AllAlivePlayersList.Add(p);return p;
}
var home=new BotsGroup();var outside=new BotsGroup();
var boss=Spawn("bossGluhar","Oguri Cap",home);
var guard=Spawn("followerGluharAssault","Gold Ship",home);
var other=Spawn("bossBully","Reshala",outside);
var human=w.MainPlayer;w.AllAlivePlayersList.Add(human);
var owner=boss.AIData.BotOwner;
Tick(0);Tick(4.5f);
Check(home.IsEnemy(human)&&home.IsEnemy(other)&&outside.IsEnemy(boss)&&outside.IsEnemy(guard),"player and rival AI");
Check(!home.IsEnemy(guard)&&!home.IsEnemy(boss)&&!outside.IsEnemy(human),"allies and unrelated groups");
Check(owner.orders==0,"wait");
Tick(5);Check(owner.orders==1&&guard.AIData.BotOwner.orders==0,"leader first at 5s with partial squad");
var a=Spawn("followerGluharAssault","Narita Brian",home);
var b=Spawn("followerGluharAssault","Hishi Amazon",home);
var team=new[]{boss,guard,a,b}.Select(p=>p.AIData.BotOwner).ToArray();
void Run(int start,int end){for(int i=start;i<end;i++)Tick(i*.5f);}
Run(11,60);
Check(team.All(o=>o.orders>0)&&team.Select(o=>o.times.First()).Distinct().Count()==4,"four staggered starts");
Check(team.All(o=>o.forced>1),"each stalled member replans");
Check(team.Select(o=>o.goals.First()).Distinct().Count()==4,"distinct destinations");
var times=team.SelectMany(o=>o.times).ToArray();
Check(times.Distinct().Count()==times.Length,"one movement per tick");
var looks=team.SelectMany(o=>o.Steering.glances).ToArray();
Check(looks.Length>3&&looks.Distinct().Count()==looks.Length,"staggered glances");
owner.Memory.GoalEnemy=new(){IsVisible=true};var n=owner.orders;var l=owner.Steering.glances.Count;
var m=team[1].orders;Run(60,82);
Check(owner.orders==n&&owner.Steering.glances.Count==l&&team[1].orders>m,"combat releases only engaged member");
owner.Memory.GoalEnemy=null;Run(82,100);Check(owner.orders>n,"combat recovery");
w.AllAlivePlayersList.Remove(boss);m=team[1].orders;Run(100,120);
Check(team[1].orders>m&&other.AIData.BotOwner.orders==0,"survivors and native boss");
w.Pointer=2;n=team[1].orders;Run(120,130);Check(team[1].orders==n,"new raid reset");
NavMesh.blocked=true;Run(130,150);Check(team[1].orders==n,"invalid path");
NavMesh.blocked=false;Run(150,166);Check(team[1].orders>n,"retry");
float Dist(Vector3 p)=>MathF.Sqrt(p.x*p.x+p.y*p.y+p.z*p.z);
var legs=team.SelectMany(o=>o.goals).Select(Dist).ToArray();
Check(legs.All(d=>d>=10&&d<=150),"all fresh destinations in range");
Console.WriteLine($"Lengths {legs.Length} {legs.Min():F3} {legs.Max():F3}");
w.Pointer=3;NavMesh.detour=true;n=team.Sum(o=>o.orders);Run(166,196);
Check(team.Sum(o=>o.orders)==n,"reject detours over 150m");
NavMesh.detour=false;NavMesh.shortSnap=true;Run(196,216);
Check(team.Sum(o=>o.orders)==n,"reject snapped targets under 10m");
NavMesh.shortSnap=false;Run(216,236);Check(team.Sum(o=>o.orders)>n,"resume on valid paths");
var entries=new (string name,float lo,float hi)[]{
 ("Oguri Cap",25,45),
 ("Tamamo Cross",30,50),
 ("Agnes Tachyon",18,35),
 ("Inari One",15,30),
 ("Symboli Rudolf",15,28),
 ("Stay Gold",10,22),
 ("Gold Ship",10,50),
 ("Orfevre",28,50),
 ("Manhattan Cafe",12,28),
 ("Rice Shower",10,24),
 ("Sakura Chiyono O",22,42),
 ("Hishi Amazon",10,20),
 ("Daiwa Scarlet",18,32),
 ("T.M. Opera O",15,30),
 ("Tokai Teio",25,50),
 ("Narita Brian",20,40),
};
w.AllAlivePlayersList.Clear();
var solo=Spawn("bossGluhar","Oguri Cap",home);
var unit=solo.AIData.BotOwner;float clock=130;
foreach(var entry in entries){
 solo.Profile.Info.Nickname=entry.name;
 solo.Profile.Info.Settings.Role=Array.IndexOf(entries,entry)<8?"bossGluhar":"followerGluharAssault";
 var old=unit.goals.Count;
 w.Pointer++;Tick(clock);
 for(int j=1;j<=60;j++)Tick(clock+j*.5f);
 clock+=32;
 var ds=unit.goals.Skip(old).Select(Dist).ToArray();
 Check(Driver.Style(entry.name)==(entry.lo,entry.hi),"local style "+entry.name);
 Check(ds.Length>1&&ds.All(d=>d>=10&&d<=150),"open terrain "+entry.name);
 Console.WriteLine($"Style {ds.Length} {ds.Min():F3} {ds.Max():F3}");
}
foreach(var entry in entries.Select((p,i)=>(p.name,lead:i<8)).Append((name:"Gold Ship",lead:false))){
 var p=Driver.ProfileFor(entry.name,entry.lead);
 w.Pointer++;unit.Settings=BotOwner.shared;unit.Tactic=new();unit.Memory.GoalEnemy=null;
 solo.Profile.Info.Nickname=entry.name;
 solo.Profile.Info.Settings.Role=entry.lead?"bossGluhar":"followerGluharAssault";
 Tick(clock);var cfg=unit.Settings.FileSettings;
 Check(cfg.Aiming.MAX_AIM_TIME>=.20f&&cfg.Aiming.MAX_AIM_TIME<=.37f&&cfg.Aiming.NEXT_SHOT_MISS_CHANCE_100==1,"fast acquisition "+entry.name);
 Check(cfg.Core.ScatteringClosePerMeter<.07f&&cfg.Core.ScatteringPerMeter<.026f&&cfg.Scattering.MinScatter>0&&cfg.Scattering.MinScatter<cfg.Scattering.WorkingScatter&&cfg.Scattering.WorkingScatter<cfg.Scattering.MaxScatter,"strong but nonzero spread "+entry.name);
 Check(cfg.Shoot.RECOIL_PER_METER>0&&cfg.Shoot.RECOIL_PER_METER<.01f&&cfg.Shoot.AUTOMATIC_FIRE_SCATTERING_COEF<.54f,"burst control "+entry.name);
 Check(BotOwner.shared.FileSettings.Aiming.MAX_AIM_TIME==1.5f&&BotOwner.shared.FileSettings.Core.ScatteringPerMeter==.045f&&BotOwner.shared.FileSettings.Scattering.MinScatter==0,"native aim isolated "+entry.name);
 Check(cfg.Shoot.FAR_DIST_ENEMY==p.Far&&cfg.Shoot.FAR_DIST_ENEMY_SQR==p.Far*p.Far&&cfg.Shoot.FAR_DISTANCE_ALL_WEAPONS==p.Far&&cfg.Mind.DIST_TO_STOP_RUN_ENEMY==p.Near&&cfg.Shoot.BASE_AUTOMATIC_TIME==p.Burst&&cfg.Shoot.CHANCE_TO_CHANGE_TO_AUTOMATIC_FIRE_100==p.Auto,"settings "+entry.name);
 var target=new Enemy{IsVisible=true,Distance=p.Near-1};unit.Memory.GoalEnemy=target;
 Tick(clock+1);Check(unit.Tactic.Tactic==BotsGroup.BotCurrentTactic.Protect,"close");
 target.Distance=p.Far+10;Tick(clock+6);Check(unit.Tactic.Tactic==p.Beyond,"far");
 target.Distance=(p.Near+p.Far)/2;Tick(clock+11);Check(entry.name=="Gold Ship"||unit.Tactic.Tactic==p.Inside,"inside");
 target.IsVisible=false;Tick(clock+15);Check(unit.Tactic.Tactic==BotsGroup.BotCurrentTactic.Attack,"restore");
 var pistol=Driver.Armed(p,"pistol");var sniper=Driver.Armed(p,"sniperRifle");var dmr=Driver.Armed(p,"marksmanRifle");var ar=Driver.Armed(p,"assaultRifle");
 Check(pistol.Far<ar.Far&&ar.Far<dmr.Far&&dmr.Far<sniper.Far&&sniper.Auto==0&&pistol.Auto==0&&ar.Inside==p.Inside,"preferred distances "+entry.name);
 unit.WeaponManager.CurrentWeapon=new(){WeapClass="sniperRifle"};Tick(clock+16);
 Check(unit.Settings.FileSettings.Shoot.FAR_DIST_ENEMY==sniper.Far,"sniper "+entry.name);
 unit.WeaponManager.CurrentWeapon=new(){WeapClass="pistol"};Tick(clock+17);
 Check(unit.Settings.FileSettings.Shoot.FAR_DIST_ENEMY==pistol.Far,"sidearm "+entry.name);
 unit.WeaponManager.CurrentWeapon=null;
 clock+=20;
}
Check(other.AIData.BotOwner.Settings==BotOwner.shared&&BotOwner.shared.FileSettings.Shoot.FAR_DIST_ENEMY==0&&BotOwner.shared.FileSettings.Mind.DIST_TO_STOP_RUN_ENEMY==0,"native settings unchanged");
w.Pointer++;solo.Profile.Info.Nickname="Orfevre";solo.Profile.Info.Settings.Role="bossGluhar";
unit.Memory=new();
var foe=new Player{Position=new Vector3(65,0,0)};
var hidden=new Enemy{IsVisible=false,CanShoot=true,Person=foe};
unit.Memory.GoalEnemy=hidden;
Tick(clock);Tick(clock+5);
Check(Driver.Probe(unit).expires==0,"no hidden target");
hidden.IsVisible=true;hidden.Distance=40;Tick(clock+6);
Check(unit.Tactic.Tactic==BotsGroup.BotCurrentTactic.Attack,"pressure");
unit.Memory.IsUnderFire=true;Tick(clock+10);
Check(unit.Tactic.Tactic==BotsGroup.BotCurrentTactic.Protect,"take cover");
unit.Memory.IsUnderFire=false;
hidden.IsVisible=false;foe.Position=new Vector3(-65,0,0);
for(int j=21;j<40;j++)Tick(clock+j*.5f);
var seen=Driver.Probe(unit);
Check(seen.mark.x==65&&seen.tracking&&seen.expires<clock+41,"only last visual position");
for(int j=40;j<90;j++)Tick(clock+j*.5f);
Check(!Driver.Probe(unit).tracking,"trail expires even with stale CanShoot");
var site=new Site{Position=new Vector3(0,0,40),Pointer=99,CreatedTime=clock+45,Type=PlaceForCheckType.suspicious,CheckingPlayer=owner};
unit.Memory.CurrentPlaceForCheck=site;
Tick(clock+45);
Check(Driver.Probe(unit).expires==seen.expires,"ignore another bot's clue");
site.CheckingPlayer=unit;Tick(clock+46);
var clue=Driver.Probe(unit);float error=Dist(new Vector3(clue.mark.x,clue.mark.y,clue.mark.z-40));
Check(error>=3.99f&&error<=10.01f&&clue.expires>clock+55,"approximate investigation");
for(int j=93;j<140;j++)Tick(clock+j*.5f);
Check(Driver.Probe(unit).expires==clue.expires&&!Driver.Probe(unit).tracking,"no stale clue reuse");
Check(Driver.Probe(unit).visits==6,"bounded search history");
clock+=80;
w.Pointer++;unit.Memory=new();unit.Settings=BotOwner.shared;unit.GameDateTime.Hour=23;
unit.SpawnBotZone=new Zone{PatrolWays=new[]{new Way{Points={new Point{Position=new Vector3(30,0,20)}}}}};
Tick(clock);
var tuned=unit.Settings.FileSettings;
Check(!tuned.Look.LOOK_THROUGH_GRASS&&tuned.Look.MAX_VISION_GRASS_METERS<=20&&tuned.Hearing.HEAR_DELAY_WHEN_PEACE>0,"individual sight and hearing");
Check(BotOwner.shared.FileSettings.Look.LOOK_THROUGH_GRASS&&BotOwner.shared.FileSettings.Hearing.HEAR_DELAY_WHEN_PEACE==0,"other AI unaffected");
Check(!tuned.Grenade.IGNORE_SMOKE_GRENADE&&tuned.Grenade.THROW_GRENADE_SUPPRESS&&tuned.Shoot.TRY_CHANGE_WEAPON_INSTEAD_RELOAD,"smoke and weapon settings");
Check(unit.LookSensor.VisibleDist==38,"darkness");
unit.NightVision.UsingNow=true;Tick(clock+1);Check(unit.LookSensor.VisibleDist==180,"night vision");
unit.NightVision.UsingNow=false;Tick(clock+2);unit.LookSensor.VisibleDist=21;unit.GameDateTime.Hour=10;Tick(clock+3);
Check(unit.LookSensor.VisibleDist==21,"preserve lower native visibility");
var orders=unit.orders;
unit.Medecine.Using=true;Tick(clock+6);
unit.Medecine.Using=false;unit.WeaponManager.Reloading=true;Tick(clock+8);
unit.WeaponManager.Reloading=false;unit.WeaponManager.ThrowindNow=true;Tick(clock+10);
unit.WeaponManager.ThrowindNow=false;unit.WeaponManager.IsChangingWeapon=true;Tick(clock+12);
Check(unit.orders==orders,"no movement while busy");
unit.WeaponManager.IsChangingWeapon=false;Tick(clock+14);Check(unit.orders>orders,"resume search");
var target2=new Enemy{IsVisible=true,Person=new Player{Position=new Vector3(40,0,0)},Distance=40,CanShoot=true};
unit.Memory.GoalEnemy=target2;orders=unit.orders;Tick(clock+15);Tick(clock+20);
Check(unit.orders==orders,"do not interrupt direct shot");
target2.CanShoot=false;Tick(clock+21);Tick(clock+25);
Check(unit.orders==orders+1&&Math.Abs(unit.goals.Last().z)>7,"lateral move when shot blocked");
unit.Memory.IsUnderFire=true;Tick(clock+40);Tick(clock+45);
Check(unit.orders==orders+1,"break flanking under fire");
clock+=60;w.Pointer++;unit.Memory=new();unit.Settings=BotOwner.shared;
solo.Position=new Vector3(1000,0,0);
unit.WeaponManager.BulletCount=3;
var body=new DeadBody{Position=new Vector3(1020,0,0)};
var work=unit.DeadBodyWork=new();
work._bodies.Add(new DeadBody{Position=solo.Position,IsFound=false});
work._bodies.Add(new DeadBody{Position=solo.Position,free=false});
work._bodies.Add(new DeadBody{Position=solo.Position,Player=new(){Corpse=new(){UnlootableCorpseOnDeath=true}}});
work._bodies.Add(body);
Tick(clock);
Check(unit.Settings.FileSettings.Patrol.USE_REAL_LOOTING&&!BotOwner.shared.FileSettings.Patrol.USE_REAL_LOOTING,"native loot UMA only");
Driver.InstallSupply();
void Fill(BotReload bot){bot.AddAmmoToPockets("a",10);bot.AddAmmoToMagazines();bot.AddAmmoToMag();}
var ammo=new BotReload{_owner=unit};Fill(ammo);Check(ammo.rounds==0,"block all three UMA refills");
ammo.ReloadMagazine(12);Check(ammo.rounds==12,"real reload");
var outsideAmmo=new BotReload{_owner=other.AIData.BotOwner};Fill(outsideAmmo);Check(outsideAmmo.rounds==12,"other AI ammunition");
orders=unit.orders;Tick(clock+5);
Check(unit.orders==orders+1&&unit.goals.Last().x==1020&&work.starts==0,"far from player still active, approach found body first");
solo.Position=body.Position;Tick(clock+5.5f);
Check(work.starts==1&&work._activeBody==body,"begin native inspection when close");
Tick(clock+6);Check(work.starts==1,"no duplicate");
unit.Memory.IsUnderFire=true;Tick(clock+7);
Check(work.cancels==1&&work._activeBody==null,"cancel on contact");
unit.Memory.IsUnderFire=false;
for(int j=16;j<60;j++)Tick(clock+j*.5f);
Check(work.starts==1&&unit.orders>orders+1,"resume patrol and avoid repeated search");
w.Pointer++;w.AllAlivePlayersList.Clear();Tick(clock+32);Fill(ammo);
Check(ammo.rounds==24,"reset ammo filter on raid change");
foreach(var scenario in new[]{"rifle","swap","no room","prefer mag","sidearm","failed transaction","no match","empty body","interrupt","bad weapon"}){
 clock+=45;w.Pointer++;w.AllAlivePlayersList.Clear();
 var actor=Spawn("bossGluhar","Orfevre",home);
 actor.Inventory=new();
 var mine=actor.Inventory.Equipment;
 var bot=actor.AIData.BotOwner;var gear=bot.WeaponManager;
 var empty=new Weapon{Chambers=2};mine.slots[0].Put(empty);gear.equipped=mine;gear.CurrentWeapon=empty;gear.BulletCount=0;
 var stash=new InventoryEquipment();var rifle=new Weapon{loaded=new Magazine()};
 var spare=new Magazine();var spare2=new Magazine();var wrong=new Magazine{caliber=3};
 stash.slots[0].Put(rifle);stash.Rig.Store(wrong);stash.Rig.Store(spare);stash.Rig.Store(spare2);
 var pack=mine.Rig;
 var victim=new DeadBody{Position=new Vector3(1,0,0)};victim.Player.Corpse.Item=stash;
 bot.DeadBodyWork._bodies.Add(victim);
 if(scenario=="swap")mine.slots[1].Put(new Weapon());
 if(scenario=="no room")pack.cap=0;
 if(scenario=="prefer mag")spare.caliber=2;
 if(scenario=="sidearm")mine.slots[2].Put(new Weapon{pistol=true,loaded=new Magazine()});
 if(scenario=="failed transaction")actor.InventoryController.refuse=true;
 if(scenario=="no match"){spare.model=3;spare2.model=3;}
 if(scenario=="empty body")rifle.loaded=null;
 if(scenario=="bad weapon")rifle.Durability=0;
 for(int j=0;j<=38;j++){
  if(scenario=="interrupt"&&j==11)bot.Memory.IsUnderFire=true;
  if(scenario=="interrupt"&&j==19){
   Check(actor.InventoryController.attempts==0&&bot.orders==0,"abort before transfer under fire");
   bot.Memory.IsUnderFire=false;
  }
  Tick(clock+j*.5f);
 }
 Check(stash.Rig.Items.Contains(wrong),"wrong caliber skipped "+scenario);
 if(scenario is "failed transaction" or "empty body" or "interrupt" or "bad weapon"){
  Check(stash.slots[0].ContainedItem==rifle&&mine.slots[0].ContainedItem==empty&&pack.Items.Count==0&&bot.orders>0,"safe failure "+scenario);continue;
 }
 Check(gear.BulletCount>0,"armed "+scenario);
 if(scenario=="prefer mag"){Check(gear.CurrentWeapon==empty&&empty.loaded==spare&&stash.slots[0].ContainedItem==rifle,"prefer magazine");continue;}
 if(scenario=="sidearm"){Check(gear.CurrentWeapon.pistol&&actor.InventoryController.attempts==0,"own sidearm");continue;}
 Check(gear.CurrentWeapon==rifle&&stash.slots[0].ContainedItem!=rifle,"verified new rifle "+scenario);
 if(scenario=="swap")Check(stash.slots[0].ContainedItem==empty,"empty gun left in exchange");
 if(scenario is "no room" or "no match")Check(pack.Items.Count==0,"no invalid transfer "+scenario);
 else Check(pack.Items.Count==2&&!stash.Rig.Items.Contains(spare)&&!stash.Rig.Items.Contains(spare2),"compatible mags taken "+scenario);
}
{
 var h=new Driver.Hunt();var peer=new Driver.Hunt();
 for(int i=1;i<=8;i++)h.Sight((IntPtr)14,new Vector3(30,0,0),i);
 Check(h.camping&&h.flankUntil>8&&!peer.camping,"independent camper observation");
 h.Sight((IntPtr)14,new Vector3(42,0,0),9);Check(!h.camping&&h.flankUntil==0,"moving enemy clears flank");
 h.Sight((IntPtr)15,new Vector3(42,0,0),17);Check(!h.camping,"no cross-target carryover");
 var goal=new Vector3(24,0,1);h.Jam(goal,1);
 Check(h.Penalty(goal,2)>5&&h.Penalty(goal,90)==0&&peer.Penalty(goal,2)==0,"personal jam memory expires");
 h.Visit(goal);Check(h.Penalty(goal,91)>1&&peer.Penalty(goal,91)==0,"separate visited areas");
 Check(Driver.Critical("Manhattan Cafe",.5f)&&!Driver.Critical("Oguri Cap",.5f),"Oguri resilience");
 Check(Driver.Rage("Orfevre",.65f)&&!Driver.Rage("Orfevre",.3f)&&Driver.Critical("Orfevre",.3f),"Orfevre rage and critical override");
 Check(Driver.VerifyPath(new Vector3(150,0,0),true)&&!Driver.VerifyPath(new Vector3(151,0,0),true),"150m maximum");
 Check(!Driver.VerifyPath(new Vector3(51,0,0),false),"local movement capped");
 Check(Driver.VerifyPath(new Vector3(27,8,2),true)&&!Driver.VerifyPath(new Vector3(27,16,2),true),"floor path validation");
 w.AllAlivePlayersList.Clear();w.Pointer++;clock=5000;
 var actor=Spawn("followerGluharAssault","Manhattan Cafe",home);
 actor.Inventory=new();var own=actor.Inventory.Equipment;
 var ai=actor.AIData.BotOwner;var wm=ai.WeaponManager;wm.equipped=own;
 var rifle=new Weapon{WeapClass="sniperRifle",loaded=new Magazine()};
 var smg=new Weapon{WeapClass="smg",loaded=new Magazine()};
 var pistol=new Weapon{WeapClass="pistol",pistol=true,loaded=new Magazine()};
 own.slots[0].Put(rifle);own.slots[1].Put(smg);own.slots[2].Put(pistol);wm.CurrentWeapon=rifle;
 Tick(clock);
 var target=new Player{Position=new Vector3(8,0,0)};
 var enemy=new Enemy{IsVisible=true,Person=target,Distance=8,CanShoot=true};
 ai.Memory.GoalEnemy=enemy;Tick(clock+6);
 Check(wm.CurrentWeapon==smg,"Manhattan changes to a loaded SMG up close");
 target.Position=new Vector3(105,0,0);enemy.Distance=105;Tick(clock+8);
 Check(wm.CurrentWeapon==smg,"switch cooldown");
 ai.Memory.IsUnderFire=true;Tick(clock+13);Tick(clock+15);
 Check(wm.CurrentWeapon==smg&&Driver.IsPinned(ai,clock+15),"suppression during switch");
 ai.Memory.IsUnderFire=false;Tick(clock+20);
 Check(wm.CurrentWeapon==rifle,"return to rifle at long range");
 enemy.IsVisible=false;target.Position=new Vector3(6,0,0);Tick(clock+30);
 Check(wm.CurrentWeapon==rifle,"hidden movement does not trigger switch");
 enemy.IsVisible=true;enemy.Distance=6;smg.loaded.Count=0;Tick(clock+32);
 Check(wm.CurrentWeapon==pistol,"skip unloaded SMG for pistol");
 for(int sample=0;sample<6;sample++)Driver.Record(new Vector3(45,7,32));
 Check(Driver.FindArea(actor,out var point)&&point.y==7,"looting cluster on upper floor");
}

{
 w.AllAlivePlayersList.Clear();w.Pointer++;clock=6000;
 var actor=Spawn("bossGluhar","Tamamo Cross",home);
 var ai=actor.AIData.BotOwner;Tick(clock);Tick(clock+5);
 var door=ai.DoorOpener;door.NearDoor=door.HaveDoorToOpen=door.success=true;
 Tick(clock+6);Check(door.passes==1,"native door interaction");
 door.success=false;Tick(clock+9.5f);
 Check(door.passes==2&&Driver.IsStuck(ai),"failed door triggers alternative path");
 var count=ai.orders;
 ai.BewareGrenade.GrenadeDangerPoint=new Threat{DangerPoint=new Vector3(3,0,0)};
 Tick(clock+10);Check(ai.orders==count+1&&ai.goals.Last().x<0,"escape visible grenade");
 Tick(clock+10.5f);Check(ai.orders==count+1,"no repeated orders during escape");
 ai.BewareGrenade.GrenadeDangerPoint.active=false;door.NearDoor=false;
 Tick(clock+13);Tick(clock+15);Check(ai.orders>count+1,"resume patrol after blast");
}
{
 w.AllAlivePlayersList.Clear();w.Pointer++;clock=8000;
 var sprinter=Spawn("followerGluharAssault","Tokai Teio",home);
 var silent=Spawn("followerGluharAssault","Rice Shower",home);
 var native=Spawn("bossBully","Reshala",outside);
 Tick(clock);
 var first=sprinter.AIData.BotOwner;var second=silent.AIData.BotOwner;
 Driver.CheckPace(sprinter,clock+9,80);
 Driver.CheckPace(silent,clock+9,80,false,true);
 Check(first.Mover.Sprinting&&first.Mover.request==1.25f&&sprinter.Physical.SprintAcceleration==1.25f&&!second.Mover.Sprinting,"fast runner vs quiet approach");
 Check(native.AIData.BotOwner.Mover.request==1&&!native.AIData.BotOwner.Mover.Sprinting,"ordinary AI unchanged");
 Driver.CheckPace(sprinter,clock+10,80);
 Check(first.Mover.request==1.25f,"no repeated stacking");
 first.Memory.GoalEnemy=new Enemy{IsVisible=true};Driver.CheckPace(sprinter,clock+11,80);
 Check(!first.Mover.Sprinting&&first.Mover.request==1&&sprinter.Physical.SprintAcceleration==1,"restore speed at contact");
 first.Memory.GoalEnemy=null;Driver.CheckPace(sprinter,clock+11.5f,80);
 Check(!first.Mover.Sprinting,"runner recovery interval");
 Driver.CheckPace(sprinter,clock+16,110);
 sprinter.Physical.Current=20;Driver.CheckPace(sprinter,clock+17,80);
 Check(!first.Mover.Sprinting&&first.Mover.request==1,"stamina reserve");
 sprinter.Physical.Current=100;Driver.CheckPace(sprinter,clock+21,80);
 Driver.CheckPace(sprinter,clock+22,6);
 Check(!first.Mover.Sprinting,"arrival slowdown");
 Driver.CheckPace(sprinter,clock+26,70);Driver.CheckPace(sprinter,clock+27,67,true);
 Check(!first.Mover.Sprinting&&first.Mover.request==1,"reload cancels sprint");
 foreach(var entry in entries){
  var st=Driver.StrideFor(entry.name);
  var aSpeed=Driver.SprintFactor(st,"smg",1,0);
  Check(aSpeed>1&&aSpeed<=1.25f&&Driver.SprintFactor(st,"sniperRifle",1,0)<aSpeed&&Driver.SprintFactor(st,"smg",.2f,0)==1&&Driver.SprintFactor(st,"smg",1,1)==1,"gear and health "+entry.name);
 }
}
{
 var pwd=Environment.CurrentDirectory;
 var temp=Directory.CreateTempSubdirectory("gptest-");
 try{
 Environment.CurrentDirectory=temp.FullName;
 var path="SPT_Runtime/user/mods/UmaBotAPI";Directory.CreateDirectory(path);
 File.WriteAllText(path+"/uma-local-wave.txt","sandbox_high|bossGluhar|followerGluharAssault|ZoneSandbox|15");
 typeof(WaveBridge).GetField("waveType",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).SetValue(null,typeof(GPWave));
 WaveBridge.Begin(new{Id="sandbox_high"},new{IsBosses=true});
 Check(WaveBridge.GrandPrix,"Grand Prix client ticket");
 var ws=new GPWaves(1);ws[0]=new GPWave{BossName="bossKilla"};
 WaveBridge.AfterFilter(ws,new{IsBosses=true},ref ws);
 Check(ws.Length==2&&ws[1].BossEscortAmount=="15"&&ws[1].ShallSpawn,"client restores 15 escorts");
 ws[1].BossEscortAmount="3";
 WaveBridge.BeforeScenario(ref ws);
 Check(ws.Length==2&&ws[1].BossEscortAmount=="15"&&ws[0].BossName=="bossKilla","repair reduced escort without duplicate");
 } finally {Environment.CurrentDirectory=pwd;temp.Delete(true);}
 w.AllAlivePlayersList.Clear();w.Pointer++;clock=10000;
 var allies=new BotsGroup();var members=new List<Player>();
 foreach(var entry in entries)members.Add(Spawn(entry.name=="Rice Shower"?"bossGluhar":"followerGluharAssault",entry.name,allies));
 w.AllAlivePlayersList.Add(human);
 for(int j=0;j<52;j++)Tick(clock+j*.4f);
 Check(members.All(p=>p.AIData.BotOwner.orders>0),"all 16 UMA move");
 Check(members.Select(p=>p.AIData.BotOwner.goals.First()).Distinct().Count()==16,"separate Grand Prix destinations");
 Check(allies.IsEnemy(human)&&!members.Any(p=>allies.IsEnemy(p)),"16 versus player");
 human.Position=new Vector3(-200,0,-200);
 for(int i=1;i<=8;i++)for(int k=1;k<=8;k++)Driver.MockPoints.Add(new Vector3(80*i,0,80*k));
 foreach(var mode in new[]{Deployment.Disperse,Deployment.Equipes,Deployment.Groupe,Deployment.Aleatoire}){
  SpawnMenu.Mode=mode;w.Pointer++;clock+=100;
  foreach(var p in members){p.Position=default;p.moves=0;p.AIData.BotOwner.BotFollower.BossToFollow=new();}
  Tick(clock);Tick(clock+3);
  var actual=Driver.MockMode;
  string NameOf(Player racer)=>racer.Profile.Info.Nickname;
  bool split=actual!=Deployment.Groupe;
  foreach(var racer in members){
   var f=racer.AIData.BotOwner.BotFollower;
   bool independent=split&&NameOf(racer)!="Rice Shower";
   Check((f.BossToFollow==null)==independent&&Driver.AllowFollow(f.Pointer)!=independent,"follower "+NameOf(racer));
   var expected=actual==Deployment.Groupe?(NameOf(racer)=="Rice Shower"?null:"Rice Shower"):
    actual==Deployment.Equipes&&members.IndexOf(racer)%4!=0?NameOf(members[members.IndexOf(racer)/4*4]):null;
   Check(Driver.TargetFor(NameOf(racer))==expected,"anchor "+NameOf(racer));
  }
  Check(Driver.AllowFollow(other.AIData.BotOwner.BotFollower.Pointer),"unrelated boss unchanged");
  if(split){
   var racer=members.First(x=>NameOf(x)!="Rice Shower");
   racer.AIData.BotOwner.BotFollower.BossToFollow=new();
   Tick(clock+4);
   Check(racer.AIData.BotOwner.BotFollower.BossToFollow==null,"forced rebind cleared");
  }
  if(actual==Deployment.Equipes){
   var lost=members[4];w.AllAlivePlayersList.Remove(lost);Tick(clock+5);
   Check(Driver.TargetFor(NameOf(members[5]))==null&&Driver.TargetFor(NameOf(members[7]))==NameOf(members[5]),"local succession");
   w.AllAlivePlayersList.Insert(4,lost);
  }
  if(actual==Deployment.Disperse){
   var leader=members.First(x=>NameOf(x)=="Rice Shower");leader.Position=new Vector3(3000,0,3000);
   foreach(var racer in members)racer.AIData.BotOwner.goals.Clear();
   for(int j=0;j<52;j++)Tick(clock+6+j*.4f);
   Check(members.Where(racer=>racer!=leader).All(racer=>racer.AIData.BotOwner.goals.Count>0&&Driver.TargetFor(NameOf(racer))==null),"no rally to distant boss");
  }
  Check(actual!=Deployment.Aleatoire&&(mode==Deployment.Aleatoire||mode==actual),"mode "+mode);
  Check(members.Sum(m=>m.moves)==(actual==Deployment.Groupe?0:15)&&members.All(m=>m.moves<=1),"place once "+mode);
  if(actual==Deployment.Equipes){
   for(int i=0;i<16;i+=4){
    var teamCenter=members[i].Position;
    Check(members.Count(m=>Math.Abs(teamCenter.x-m.Position.x)<20&&Math.Abs(teamCenter.z-m.Position.z)<20)==4,"team of four");
   }
  }
  if(actual==Deployment.Disperse)Check(members.Select(p=>p.Position).Distinct().Count()==16,"16 positions");
  Check(Driver.NativeAllowed(allies.Pointer)==!split&&Driver.NativeAllowed(outside.Pointer),"native scope "+mode);
  var witness=members[6].AIData.BotOwner;
  witness.Memory.GoalEnemy=new Enemy{IsVisible=true,Person=human,Distance=55};
  Tick(clock+30);Tick(clock+31);
  int expectedCount=actual==Deployment.Disperse?1:actual==Deployment.Equipes?4:16;
  Check(members.Count(x=>Driver.Searching(x.AIData.BotOwner,clock+31))==expectedCount,"sight audience "+actual+" "+expectedCount);
  Check(members.Count(x=>Driver.Visual(x.AIData.BotOwner))==1,"report never grants sight");
  if(actual==Deployment.Equipes)Check(members.Skip(4).Take(4).All(x=>Driver.Searching(x.AIData.BotOwner,clock+31)),"team boundary");
  witness.Memory.GoalEnemy=null;
  Tick(clock+64);
  Check(members.All(x=>!Driver.Searching(x.AIData.BotOwner,clock+64)),"contacts expire");
  Driver.TestSound(witness,new Vector3(80,0,45),clock+65);Tick(clock+66);
  Check(members.Count(x=>Driver.Searching(x.AIData.BotOwner,clock+66))==expectedCount-1,"sound recipients "+actual+" "+(expectedCount-1));
  if(split){
   var outsiderUMA=members[0].AIData.BotOwner;
   outsiderUMA.Memory.CurrentPlaceForCheck=new Site{Position=members[0].Position,Pointer=123,CreatedTime=clock+67,CheckingPlayer=outsiderUMA,Type=PlaceForCheckType.suspicious};
   Tick(clock+67);
   Check(!Driver.Searching(outsiderUMA,clock+67),"ignore shared search marker");
   outsiderUMA.Memory.CurrentPlaceForCheck=null;
  }
 }
 Driver.MockPoints.Clear();SpawnMenu.Mode=Deployment.Disperse;w.Pointer++;clock+=100;
 foreach(var p in members)p.moves=0;
 Tick(clock);
 Check(members.All(p=>p.moves==0),"no valid zone fallback");
 WaveBridge.Begin(new{Id="sandbox_high"},new{IsBosses=false});
 Check(!WaveBridge.GrandPrix,"event clears on next raid");
}

public class TacticStub{
 public BotsGroup.BotCurrentTactic Tactic;
 public void SetTactic(BotsGroup.BotCurrentTactic t,bool b,float f)=>Tactic=t;
}
public class Stub{
 static long seq;
 public IntPtr Pointer=new(++seq);
 public new Stub MemberwiseClone(){var copy=(Stub)base.MemberwiseClone();copy.Pointer=new(++seq);return copy;}
 public T Cast<T>()=>(T)(object)this;
}
public class BotSettings:Stub{public BotSettingsComponents FileSettings=new();}
public class BotSettingsComponents:Stub{public BotCoreSettings Core=new();public BotGlobalAimingSettings Aiming=new();public BotGlobalsScatteringSettings Scattering=new();public BotGlobalPatrolSettings Patrol=new();public BotGlobalLookData Look=new();public BotGlobalsGrenadeSettings Grenade=new();public BotGlobasHearingSettings Hearing=new();public BotGlobalShootData Shoot=new();public BotGlobalsMindSettings Mind=new();}
public class BotGlobalShootData:Stub{
 public float AUTOMATIC_FIRE_SCATTERING_COEF,HORIZONT_RECOIL_COEF,RECOIL_PER_METER,MAX_RECOIL_PER_METER,RECOIL_TIME_NORMALIZE;
 public bool TRY_CHANGE_WEAPON_INSTEAD_RELOAD;public float CHANCE_TO_CHANGE_WEAPON_INSTEAD_RELOAD,DITANCE_TO_ON_AUTO_FIRE,DITANCE_TO_OFF_AUTO_FIRE;
 public float FAR_DIST_ENEMY,FAR_DIST_ENEMY_SQR,FAR_DISTANCE_ALL_WEAPONS,BASE_AUTOMATIC_TIME,CHANCE_TO_CHANGE_TO_AUTOMATIC_FIRE_100,SUPPRESS_BY_SHOOT_TIME;
}
public class BotGlobalsMindSettings:Stub{
 public float DIST_TO_STOP_RUN_ENEMY,ATTACK_IMMEDIATLY_CHANCE_0_100;
 public bool AMBUSH_WHEN_UNDER_FIRE;
}
namespace UnityEngine{
 public class MonoBehaviour(IntPtr p){}
 public struct Vector3(float X,float Y,float Z){public float x=X,y=Y,z=Z;}
 public static class Time{public static float time,realtimeSinceStartup;}
}
namespace UnityEngine.AI{
 public enum NavMeshPathStatus{PathComplete}
 public class NavMeshPath{public NavMeshPathStatus status;public Vector3[] corners;}
 public struct Hit{public Vector3 position;}
 public static class NavMesh{
 public static bool blocked,detour,shortSnap;
 public static bool SamplePosition(Vector3 p,out Hit h,float d,int mask){h=new(){position=shortSnap?new Vector3(0,0,0):p};return true;}
 public static bool CalculatePath(Vector3 a,Vector3 b,int mask,NavMeshPath p){
  p.corners=detour?new[]{a,new Vector3(0,170,0),b}:new[]{a,b};return !blocked;}}
}
namespace BepInEx{public class BepInPlugin(string a,string b,string c):Attribute{}}
namespace BepInEx.Unity.IL2CPP{public class BasePlugin{public object Config;public virtual void Load(){}}}
namespace Comfort.Common{public class Singleton<T> where T:new(){public static T Instance=new();}}
namespace UmaSpacing{static class SpawnMenu{public static Deployment Mode; public static void Tick(float t){}public static void Bind(object o){}}}
public enum EPhraseTrigger{Covering,Ready,Going,OnPosition,Negative,Roger,GoForward,Spreadout,CoverMe,Gogogo,Regroup,Suppress,OnFirstContact}
public enum ETagStatus{} public enum ETagFilter{}
public enum BotHostilityStatus{Enemy}
public class HostilityEvaluationResult(BotHostilityStatus s,string rule){}
public class BotsGroup{
 public enum BotCurrentTactic{Attack,Protect,Ambush}
 static int i;public IntPtr Pointer=++i;public Hostility BotGroupHostility=new();
 public bool IsEnemy(IPlayer p)=>BotGroupHostility.enemies.Contains(p);
}
public class Hostility{
 public HashSet<IPlayer> own=new(),enemies=new();
 public bool IsOwnedGroupMember(IPlayer p)=>own.Contains(p);
 public void UpdatePlayerHostilityCollection(IPlayer p,HostilityEvaluationResult r)=>enemies.Add(p);
}
namespace EFT{
 public interface IPlayer{}
 public class GameWorld{public Player MainPlayer=new(){IsYourPlayer=true};public int Pointer=1;public List<Player> AllAlivePlayersList=new();}
 public class Player:IPlayer{public int moves;public void Teleport(Vector3 v,bool send){Position=v;moves++;}public InventoryLogic.Inventory Inventory;public InventoryLogic.Controller InventoryController=new();public BodyLoot Corpse;
  public MockBody Physical=new();
 public T Cast<T>()=>(T)(object)this;
 public bool IsAI,IsYourPlayer; public Vector3 Position; public Data AIData=new();public Profile Profile=new();
 public void Say(params object[] o){}
 }
 public class Data{public BotOwner BotOwner=new();}
 public enum EBodyModelPart{Head}
 public class Profile{public ProfileInfo Info=new();public Dictionary<EBodyModelPart,string> Customization=new();}
 public class ProfileInfo{public string Nickname;public Settings Settings=new();}
 public class Settings{public string Role;}
 public class SteeringStub{
 public List<float> glances=new();
 public void LookToMovingDirection(){}
 public void LookToDirection(Vector3 d){glances.Add(Time.time);}
 }
 public class MockBoss{public void RemoveFollower(BotOwner o){}} public class MockFollower{static int n;public IntPtr Pointer=++n;public MockBoss BossToFollow=new();} public class BotOwner{public MockFollower BotFollower=new();public void StopMove(){}public string ProfileId=Guid.NewGuid().ToString();public bool IsDead;public BodyWork DeadBodyWork=new();
  public BotMover Mover=new(); public bool CanSprintPlayer=true;public void Sprint(bool value,bool debug){Mover.Sprinting=value;}
  public Door DoorOpener=new();public GrenadeWatch BewareGrenade=new();
 public Gear WeaponManager=new(),Medecine=new(),NightVision=new(),LookSensor=new(),GameDateTime=new(); public Zone SpawnBotZone;
 public static BotSettings shared=new();
 public BotSettings Settings=shared;
 public TacticStub Tactic=new();
 static int seq;
 public IntPtr Pointer=++seq;
 public SteeringStub Steering=new();
 public List<float> times=new();
 public List<Vector3> goals=new();
 public Memory Memory=new();public BotsGroup BotsGroup;public int orders,forced;
 public void SetTargetMoveSpeed(float f){}
 public NavMeshPathStatus GoToPoint(Vector3 v,bool s,float d,bool g,bool m,bool up,bool sh,bool force){orders++;times.Add(Time.time);if(force){forced++;goals.Add(v);}return NavMeshPathStatus.PathComplete;}
 }
 public class Site{public bool IsCome;public PlaceForCheckType Type;public BotOwner CheckingPlayer;public IntPtr Pointer;public Vector3 Position;public float CreatedTime;}
 public class Memory{public bool IsUnderFire;public Site CurrentPlaceForCheck;public Enemy GoalEnemy;}
 public class Enemy{public IntPtr Pointer=new(89);public Player Person;public bool IsVisible,CanShoot;public float TimeLastSeen,Distance;}
}
