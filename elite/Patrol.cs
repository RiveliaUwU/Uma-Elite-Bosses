using UnityEngine.AI;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
namespace UmaSpacing {
public sealed partial class Driver {
 const float MinLeg=10f, MaxLeg=150f;
 static readonly System.Random rng=new System.Random();
 static float talkAt,replyAt;
 static string respondent;
 static void Speak(Unit unit,EPhraseTrigger phrase){
  if(unit.bot is EFT.Player player)
   player.Say(phrase,false,0f,(ETagStatus)0,100,true,(ETagFilter)0);
 }
 static void Contact(List<Unit> group,float now){
  if(group.Count<2||!group[0].leader)return;
  try{
   if(respondent!=null && now>=replyAt){
    var guard=group.Find(u=>u.id==respondent&&!u.leader);respondent=null;
    if(guard!=null&&guard.id is not ("Rice Shower" or "Stay Gold")&&now-replyAt<3)Speak(guard,guard.id switch{
     "Manhattan Cafe"=>EPhraseTrigger.OnPosition,"Rice Shower"=>EPhraseTrigger.Ready,"Sakura Chiyono O"=>EPhraseTrigger.Going,
     "Hishi Amazon"=>EPhraseTrigger.Covering,"Daiwa Scarlet"=>EPhraseTrigger.Ready,
     "Tokai Teio"=>EPhraseTrigger.Going,"Narita Brian"=>EPhraseTrigger.OnPosition,
     "Gold Ship"=>EPhraseTrigger.Negative,_=>EPhraseTrigger.Roger});
   }
   if(now<talkAt||now<quietUntil||captain is "Stay Gold" or "Rice Shower")return;
   talkAt=now+45;
   Speak(group[0],captain switch{
    "Orfevre"=>EPhraseTrigger.Suppress,"Oguri Cap"=>EPhraseTrigger.GoForward,"Tamamo Cross"=>EPhraseTrigger.Spreadout,
    "Agnes Tachyon"=>EPhraseTrigger.CoverMe,"Inari One"=>EPhraseTrigger.Gogogo,
    "Symboli Rudolf"=>EPhraseTrigger.Regroup,"Gold Ship"=>rng.Next(2)==0?EPhraseTrigger.Suppress:EPhraseTrigger.Gogogo,
    _=>EPhraseTrigger.OnFirstContact});
   respondent=group[rng.Next(1,group.Count)].id;replyAt=now+2;
  }catch(Exception e){respondent=null;talkAt=now+60;Log(e.GetBaseException().Message);}
 }
 static float quietUntil;
 static string captain;
 static NavMeshPath route;
 sealed class Step {
  public float nextRadio,lastRadio=-1;
  public readonly Pace pace=new();
  public readonly Hunt hunt=new();
  public readonly Field field=new();
  public readonly Kit kit=new();public string ownerId;
  public bool looting;public DeadBody approaching;
  public float inspectAt,leaveAt,ignoreUntil;
  public IntPtr lastBody;
  public readonly CombatState fight=new();
  public float due,heading,deadline,check,scan,until,ready,hold;
  public bool moving,visual,tracking;
  public float expires,side,speed;
  public IntPtr lastSite;
  public Vector3 mark,sideGoal;
  public float sideUntil,angleUntil,blockedAt,retrySide,lightAt,original,capped;
  public readonly Vector3[] trail=new Vector3[6];
  public int index,count;
  public Vector3 goal,checkpoint;
 }
 static readonly Dictionary<IntPtr,Step> plans=new();
 static float Rand(float lo,float hi)=>lo+(float)rng.NextDouble()*(hi-lo);
 static void ResetPatrol(){
  bodyBudget=talkAt=replyAt=quietUntil=0;respondent=captain=null;plans.Clear();ResetSites();
 }
 static Vector3 Offset(Vector3 c,double a,float r){
  return new Vector3(c.x+(float)Math.Cos(a)*r,c.y,c.z+(float)Math.Sin(a)*r);
 }
 static float Distance(Vector3 a,Vector3 b){
  float dy=a.y-b.y,d=D(a,b);return (float)Math.Sqrt(d*d+dy*dy);
 }
 static bool Ground(Vector3 from,Vector3 test,out Vector3 dest,float min=MinLeg,bool explore=false){
  dest=from;
  if(!NavMesh.SamplePosition(test,out var hit,3f,-1)||Math.Abs(hit.position.y-from.y)>(explore?14:4))return false;
  if(!NavMesh.SamplePosition(from,out var src,2f,-1))return false;
  route??=new NavMeshPath();
  if(!NavMesh.CalculatePath(src.position,hit.position,-1,route)||route.status!=NavMeshPathStatus.PathComplete)return false;
  float direct=Distance(from,hit.position);
  if(direct<min||direct>(explore?MaxLeg:50))return false;
  var corners=route.corners;
  if(corners==null||corners.Length<2)return false;
  float length=0;
  for(int j=1;j<corners.Length;j++)length+=Distance(corners[j-1],corners[j]);
  if(!(length>=min&&length<=(explore?MaxLeg:50)))return false;
  dest=hit.position;return true;
 }
 static float Bearing(Vector3 from,Vector3 to)=>(float)Math.Atan2(to.z-from.z,to.x-from.x);
 static float Speed(Unit u)=>u.id switch{
  "Manhattan Cafe"=>.66f,"Rice Shower"=>.75f,"Sakura Chiyono O"=>.96f,"Orfevre"=>1f,
  "Stay Gold"=>.65f,"Narita Brian"=>.72f,"Gold Ship"=>Rand(.72f,1f),
  "Tokai Teio" or "Inari One" or "Tamamo Cross"=>1f,_=>.88f};
 internal static (float lo,float hi) Style(string name)=>name switch{
  "Orfevre"=>(28f,50f),
  "Manhattan Cafe"=>(12f,28f),
  "Rice Shower"=>(10f,24f),
  "Sakura Chiyono O"=>(22f,42f),
  "Oguri Cap"=>(25f,45f),
  "Tamamo Cross"=>(30f,50f),
  "Agnes Tachyon"=>(18f,35f),
  "Inari One"=>(15f,30f),
  "Symboli Rudolf"=>(15f,28f),
  "Stay Gold"=>(10f,22f),
  "Gold Ship"=>(10f,50f),
  "Hishi Amazon"=>(10f,20f),
  "Daiwa Scarlet"=>(18f,32f),
  "T.M. Opera O"=>(15f,30f),
  "Tokai Teio"=>(25f,50f),
  "Narita Brian"=>(20f,40f),
  _=>(MinLeg,MaxLeg)};
 // Each bot keeps only observations of its own and a short trail of visited areas.
 static bool Valid(Vector3 p)=>float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z);
 static void Observe(Unit u,Step s,float now){
  var memory=u.owner.Memory;
  var enemy=memory.GoalEnemy;
  if(enemy!=null&&enemy.IsVisible){
   var person=enemy.Person;
   if(person!=null){
    var p=person.Position;
    if(Valid(p)){
     s.mark=p;s.expires=now+Rand(19,30);s.visual=true;
     s.field.See(enemy.Pointer,now);s.hunt.Sight(enemy.Pointer,p,now);
     Publish(u.owner.Pointer,p,now,true);
    }
   }
   return;
  }
  if(now<s.expires&&(s.visual||now-s.field.heard<5))return;
  if(Separate)return;
  var site=memory.CurrentPlaceForCheck;
  if(site==null||site.IsCome||site.Type==PlaceForCheckType.simple||
     site.CheckingPlayer?.Pointer!=u.owner.Pointer||site.Pointer==s.lastSite)return;
  var age=Time.time-site.CreatedTime;
  if(age<0||age>8)return;
  var point=site.Position;
  if(!Valid(point)||Distance(u.pos,point)>95)return;
  s.lastSite=site.Pointer;s.mark=Offset(point,Rand(-3.14f,3.14f),Rand(4,10));
  s.visual=false;s.expires=now+Rand(10,17);s.moving=false;s.due=now+Rand(.25f,1.2f);
 }
 static float Pause(Unit u){
  var p=ProfileFor(u.id,u.leader);
  return p.Inside==BotsGroup.BotCurrentTactic.Ambush?Rand(2,4.7f):
   p.Push>=80?Rand(.35f,1.15f):Rand(.8f,2.5f);
 }
 static bool Pick(Unit u,Step s,List<Unit> g,float now){
  var style=Style(u.id);var p=Current(u);
  bool tracking=now<s.expires&&!s.kit.dry;
  float range=tracking?Distance(u.pos,s.mark):0;
  var h=s.hunt;
  bool flank=now<h.flankUntil||u.id is "Tamamo Cross" or "Tokai Teio" or "Sakura Chiyono O" or "Gold Ship";
  float arc=flank?1.12f:p.Push>75?.57f:.87f;
  float center=s.heading;
  bool recovering=now<h.avoidUntil&&h.stalls>0;
  bool roam=!tracking&&!s.kit.dry&&!recovering;
  bool travel=roam&&(s.count==0||rng.Next(100)<40+p.Push*.35f);
  Vector3 poi=default;
  bool site=roam&&now>=h.areaAt&&rng.Next(100)<62&&Hotspot(u,s,g,now,out poi);
  if(site){center=Bearing(u.pos,poi);h.areaAt=now+Rand(8,19);travel=true;}
  if(recovering)center=Bearing(u.pos,h.avoid)+s.side*Rand(1.35f,2.7f);
  if(s.kit.dry&&now<s.expires)center=Bearing(u.pos,s.mark)+3.14f;
  if(tracking)AssignAngle(u,s,g,now);
  else if(roam&&!site&&rng.Next(100)<82){
   try{if(Waypoint(u,s,travel?85:style.hi,out var waypoint))center=Bearing(u.pos,waypoint);}
   catch(Exception err){Error(err);}
  }
  if(tracking&&!recovering){
   center=Bearing(u.pos,s.mark);
   if(range<p.Near*.8f)center+=s.side*Rand(1.6f,2.45f);
   else if(range<Math.Max(15,p.Near*1.35f))center+=s.side*1.25f;
   else center+=s.side*(flank?.78f:p.Push>75?.13f:.42f);
  }
  bool formationLead=WaveBridge.GrandPrix&&initialized&&layoutMode is Deployment.Groupe or Deployment.Equipes&&!tracking&&Anchor(u,g)==null;
  float best=float.NegativeInfinity;
  Vector3 goal=default;
  int valid=0;
  for(int k=0;k<10;k++){
   float angle=center+Rand(-arc,arc)+(k%2==0?1:-1)*((k+1)/2)*(k<5?.62f:.94f);
   float stride=k>=9?Rand(MinLeg,Math.Min(18,style.hi)):Rand(style.lo,style.hi);
   if(tracking&&k<9)stride=Math.Clamp(range*.74f+Rand(-4,4),style.lo,style.hi);
   if(travel&&k<2)stride=Rand(55,k==0?150:Math.Min(150,80+style.hi*1.4f));
   if(recovering&&k<3){stride=Rand(10,16);angle=center+Rand(-.6f,.6f);}
   var test=Offset(u.pos,angle,stride);
   bool upper=u.id=="Manhattan Cafe"||u.id=="Stay Gold";
   if(site&&k==0)test=Distance(u.pos,poi)<=145?poi:Offset(u.pos,center,130);
   else if(!recovering&&k<2&&(upper||tracking||rng.Next(100)<28)){
    test.y=tracking&&Math.Abs(s.mark.y-u.pos.y)>2?s.mark.y:u.pos.y+(k==0?3.6f:7.2f);
   }
   if(formationLead&&Distance(u.pos,test)>35)test=Offset(u.pos,Bearing(u.pos,test),Rand(24,35));
   if(!Ground(u.pos,test,out var dest,MinLeg,true))continue;
   if(now<h.avoidUntil&&Distance(dest,h.avoid)<7)continue;
   float heading=Bearing(u.pos,dest);
   float score=Rand(0,.55f)+MathF.Cos(heading-center)*(tracking?2.4f:1.1f);
   if(!tracking)score-=h.Penalty(dest,now);
   if(recovering)score-=Math.Max(0,MathF.Cos(heading-Bearing(u.pos,h.avoid)))*5;
   if(travel&&Distance(dest,u.pos)>50)score+=1.35f;
   if(site&&k==0)score+=2.6f;
   if(upper)score+=Math.Clamp(dest.y-u.pos.y,-3,8)*.59f;
   if(tracking&&Math.Abs(s.mark.y-u.pos.y)>2)score-=Math.Abs(dest.y-s.mark.y)*.65f;
   if(Roof(dest))score+=flank?1.65f:p.Near<35?.87f:.2f;
   if(tracking&&!recovering){
    float preferred=Math.Max(6,p.Near*.85f);
    if(u.id is "Orfevre" or "Oguri Cap" && p.Near<30)preferred*=.75f;
    if(flank)score+=Math.Abs(MathF.Sin(heading-Bearing(u.pos,s.mark)))*.85f;
    score-=Math.Abs(Distance(dest,s.mark)-preferred)*.066f;
   }
   for(int j=0;j<s.count;j++)score-=Math.Max(0,20-Distance(dest,s.trail[j]))*.16f;
   foreach(var mate in g){
    if(mate==u)continue;
    score-=Math.Max(0,12-Distance(mate.pos,dest))*.3f;
    if(plans.TryGetValue(mate.owner.Pointer,out var other)&&other.moving){
     score-=Math.Max(0,17-Distance(other.goal,dest))*.42f;
     if(D(mate.pos,u.pos)<24)score-=Math.Max(0,MathF.Cos(heading-other.heading)) *1.8f;
    }
   }
   if(score>best){best=score;goal=dest;}
   if(++valid==4)break;
  }
  if(valid==0)return false;
  h.Visit(u.pos);s.trail[s.index]=u.pos;s.index=(s.index+1)%s.trail.Length;s.count=Math.Min(s.count+1,s.trail.Length);
  s.heading=Bearing(u.pos,goal);s.goal=goal;s.tracking=tracking;
  s.speed=Speed(u);
  if(!tracking&&Distance(u.pos,goal)>35)s.speed=Math.Min(1,s.speed+.12f);
  if(u.id=="Rice Shower"&&tracking)s.speed=.47f;return true;
 }
 static void Move(Unit u,Step s,List<Unit> g,float now){
  s.due=now+Rand(1.05f,1.85f);
  if(s.moving&&Distance(u.pos,s.goal)<.95f){
   s.hunt.stalls=0;s.moving=false;s.due=now+Pause(u);return;
  }
  if(s.moving&&now>=s.check){
   if(Distance(u.pos,s.checkpoint)<.9f||now>=s.deadline){
    s.hunt.Jam(s.goal,now);s.side=-s.side;s.heading+=Rand(1.3f,3.8f);s.moving=false;Log("Replanning "+u.id);
   }else s.hunt.stalls=0;
   s.checkpoint=u.pos;s.check=now+4;
  }
  if(s.tracking&&now>=s.expires){s.moving=false;s.tracking=false;}
  var target=Anchor(u,g);
  if(target!=null&&now>=s.expires&&!s.kit.dry&&s.moving&&Distance(s.goal,target.pos)>Radius(u)+9&&
     Distance(s.goal,target.pos)>=Distance(u.pos,target.pos)-2)s.moving=false;
  bool fresh=!s.moving;
  if(fresh){
   if(target!=null&&now>=s.expires&&!s.kit.dry){
    if(!Escort(u,s,g,target)){s.heading+=1.3f;return;}
   }else if(!Pick(u,s,g,now)){s.heading+=1.3f;return;}
   s.checkpoint=u.pos;s.check=now+4;s.deadline=now+Math.Max(22f,12f+Distance(u.pos,s.goal)/s.speed);
  }
  u.owner.SetTargetMoveSpeed(s.speed);
  s.moving=u.owner.GoToPoint(s.goal,true,.75f,true,true,true,false,fresh)==NavMeshPathStatus.PathComplete;
  if(!s.moving){s.hunt.Jam(s.goal,now);s.heading+=1.7f;}
  else if(fresh)Log($"Patrol {u.id} t={now:F1} heading={s.heading:F2} distance={Distance(u.pos,s.goal):F1}");
 }
 static void Patrol(List<Unit> g,float now){
  if(g.Count==0)return;
  try{IndexSites();}catch(Exception err){Error(err);}
  if(plans.Count>g.Count){
   var stale=new List<IntPtr>();
   foreach(var key in plans.Keys)if(!g.Exists(u=>u.owner.Pointer==key))stale.Add(key);
   foreach(var key in stale)plans.Remove(key);
  }
  g.Sort((a,b)=>a.leader==b.leader?string.CompareOrdinal(a.id,b.id):(a.leader?-1:1));
  var lead=g[0];
  if(captain!=lead.id){captain=lead.id;Log("Independent patrol lead "+captain);}
  Unit nextMover=null,observer=null;
  bool contact=false;
  foreach(var u in g)try{
   try{Unlink(u);}catch(Exception err){Error(err);}
   var key=u.owner.Pointer;
   if(!plans.TryGetValue(key,out var s)){
    float ready=now+5+(u==lead?0:Rand(.3f,1.8f));
    plans[key]=s=new Step{ownerId=u.owner.ProfileId,side=rng.Next(2)==0?-1:1,ready=ready,due=ready,heading=Rand(-3.14f,3.14f),scan=ready+Rand(1,5)};
    Log("Ready in "+(ready-now).ToString("F1")+"s: "+u.id);
   }
   var e=u.owner.Memory.GoalEnemy;
   try{Light(u,s,now);}catch(Exception err){Error(err);}
   bool busy=Occupied(u);
   try{if(Emergency(u,s,now,busy)){UpdatePace(u,s,now,busy);continue;}}catch(Exception err){Error(err);}
   UpdatePace(u,s,now,busy);
   Pressure(u,s,now);
   try{Combat(u,s.fight,now,busy,s.kit.dry);}catch(Exception err){Error(err);}
   try{Observe(u,s,now);}catch(Exception err){Error(err);}
   try{Listen(u,s,now);}catch(Exception err){Error(err);}
   bool danger=u.owner.Memory.IsUnderFire||e?.IsVisible==true;
   try{if(Rearm(u,s,now,busy,danger)){s.moving=false;s.until=0;continue;}}
   catch(Exception err){Error(err);if(s.kit.source!=null)EndKit(u,s,now,true);s.kit.next=now+3;}
   bool risk=busy||danger||(!s.kit.dry&&now<s.expires);
   try{if(Scavenge(u,s,now,risk)){s.moving=false;s.until=0;s.due=now+.8f;continue;}}
   catch(Exception ex){s.looting=false;s.inspectAt=now+30;Error(ex);}
   if(busy){s.moving=false;s.blockedAt=0;s.until=0;s.hold=now+.9f;continue;}
   try{if(now>=s.ready&&s.field.health>.4f&&SwitchRange(u,s,now)){s.moving=false;s.hold=now+1;continue;}}catch(Exception err){Error(err);}
   try{if(!s.kit.dry&&FieldTick(u,s,g,now,danger)){s.moving=false;s.until=0;contact|=danger;continue;}}catch(Exception err){Error(err);}
   if(e==null||!e.IsVisible)s.blockedAt=0;
   if(e!=null&&e.IsVisible||u.owner.Memory.IsUnderFire){
    try{if(!s.kit.dry)Reposition(u,s,g,now);}catch(Exception err){Error(err);}
    contact=true;s.moving=false;s.until=0;s.hold=now+Pause(u)+.45f;s.scan=s.hold+Rand(1,4);continue;
   }
   if(now<s.ready||now<s.hold)continue;
   if(s.tracking&&now>=s.expires){s.tracking=false;s.moving=false;s.due=now;}
   if(s.until>0&&now>=s.until){
    s.until=0;u.owner.Steering?.LookToMovingDirection();
   }
   if(now>=s.due&&(nextMover==null||s.due<plans[nextMover.owner.Pointer].due))nextMover=u;
   if((s.moving||now<s.due)&&now>=s.scan&&(observer==null||s.scan<plans[observer.owner.Pointer].scan))observer=u;
  }catch(Exception ex){Error(ex);}
  if(contact){if(!Separate)Contact(g,now);quietUntil=now+3;}
  // Dispatch at most one movement order and one short glance per tick.
  if(nextMover!=null)try{Move(nextMover,plans[nextMover.owner.Pointer],g,now);}catch(Exception ex){Error(ex);}
  if(observer!=null&&observer!=nextMover)try{
   var s=plans[observer.owner.Pointer];s.scan=now+(now<s.expires?Rand(1.6f,3):Rand(3.2f,7.8f));
   var p=observer.pos;
   if(!s.moving&&s.count==0)return;
   double look=now<s.expires?Bearing(p,s.mark)+Rand(-.46f,.46f):
    s.heading+(rng.Next(2)==0?-1:1)*Rand(.45f,1.32f);
   observer.owner.Steering?.LookToDirection(Offset(new Vector3(0,0,0),look,1));
   s.until=now+Rand(.5f,1.05f);
  }catch(Exception ex){Error(ex);}
 }
}
}
