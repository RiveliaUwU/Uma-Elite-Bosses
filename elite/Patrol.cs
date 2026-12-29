using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
namespace UmaSpacing {
public sealed partial class Driver {
 const float Gather=12f, Resume=8f;
 static readonly System.Random rng=new System.Random();
 static float talkAt,replyAt;
 static string respondent;
 static void Speak(Unit unit,EPhraseTrigger phrase){
  if(unit.bot is EFT.Player player)
   player.Say(phrase,false,0f,(ETagStatus)0,100,true,(ETagFilter)0);
 }
 static void Contact(List<Unit> group,float now){
  if(!group[0].leader)return;
  try{
   if(respondent!=null && now>=replyAt){
    var guard=group.Find(u=>u.id==respondent&&!u.leader);respondent=null;
    if(guard!=null&&now-replyAt<3)Speak(guard,guard.id switch{
     "Hishi Amazon"=>EPhraseTrigger.Covering,"Daiwa Scarlet"=>EPhraseTrigger.Ready,
     "Tokai Teio"=>EPhraseTrigger.Going,"Narita Brian"=>EPhraseTrigger.OnPosition,
     "Gold Ship"=>EPhraseTrigger.Negative,_=>EPhraseTrigger.Roger});
   }
   if(now<talkAt||now<quietUntil||captain=="Stay Gold")return;
   talkAt=now+45;
   Speak(group[0],captain switch{
    "Oguri Cap"=>EPhraseTrigger.GoForward,"Tamamo Cross"=>EPhraseTrigger.Spreadout,
    "Agnes Tachyon"=>EPhraseTrigger.CoverMe,"Inari One"=>EPhraseTrigger.Gogogo,
    "Symboli Rudolf"=>EPhraseTrigger.Regroup,"Gold Ship"=>rng.Next(2)==0?EPhraseTrigger.Suppress:EPhraseTrigger.Gogogo,
    _=>EPhraseTrigger.OnFirstContact});
   respondent=group[rng.Next(1,group.Count)].id;replyAt=now+2;
  }catch(Exception e){respondent=null;talkAt=now+60;Log(e.GetBaseException().Message);}
 }
 static float quietUntil,deadline,lastOrder,heading;
 static bool formed,waiting,hasGoal,reported;
 static Vector3 goal;
 static string captain;
 static void ResetPatrol(){
  talkAt=replyAt=0;respondent=null;formed=waiting=hasGoal=reported=false;captain=null;
  quietUntil=deadline=lastOrder=0;heading=(float)(rng.NextDouble()*6.28);
 }
 static object Owner(Unit u){return Read(Read(u.bot,"AIData"),"BotOwner");}
 // Reject unknown required parameters instead of guessing an IL2CPP layout.
 static bool Walk(Unit u,Vector3 target){
  object owner=Owner(u);
  foreach(var obj in new object[]{owner,Read(owner,"Mover")}){
   if(obj==null)continue;
   foreach(var method in obj.GetType().GetMethods()){
    if(method.Name!="GoToPoint"||method.IsStatic||method.ContainsGenericParameters)continue;
    var p=method.GetParameters();
    if(p.Length==0||p[0].ParameterType!=typeof(Vector3))continue;
    var args=new object[p.Length];args[0]=target;bool valid=true;
    for(int j=1;j<p.Length;j++){
     string name=(p[j].Name??"").ToLowerInvariant();
     var t=p[j].ParameterType;
     if(t==typeof(bool)&&name.Contains("musthaveway"))args[j]=true;
     else if(t==typeof(float)&&name.Contains("reachdist"))args[j]=1.25f;
     else if(p[j].HasDefaultValue && p[j].DefaultValue!=DBNull.Value)args[j]=p[j].DefaultValue;
     else if(t==typeof(bool))args[j]=j==1||name.Contains("getup")||name.Contains("slowatend");
     else if(t==typeof(float)&&j==2)args[j]=1.25f;
     else {valid=false;break;}
    }
    if(!valid)continue;
    var result=method.Invoke(obj,args);
    if(!reported){Log("Movement binding "+method);reported=true;}
    return !(result is bool)?Convert.ToString(result)!="PathInvalid":(bool)result;
   }
  }
  if(!reported){Log("No compatible GoToPoint. Native AI only.");reported=true;}
  return false;
 }
 static Vector3 Offset(Vector3 c,double a,float r){
  return new Vector3(c.x+(float)Math.Cos(a)*r,c.y,c.z+(float)Math.Sin(a)*r);
 }
 static float Distance(Vector3 a,Vector3 b){
  float dy=a.y-b.y,d=D(a,b);return (float)Math.Sqrt(d*d+dy*dy);
 }
 static bool Choose(Vector3 from,out Vector3 dest){
  for(int k=0;k<14;k++){
   double a=heading+(rng.NextDouble()-0.5)*1.3+(k==0?0:(k%2==0?1:-1)*((k+1)/2)*0.46);
   float stride=captain switch{"Stay Gold"=>11f,"Tamamo Cross"=>26f,"Gold Ship"=>rng.Next(10,29),"Inari One"=>17f,"Symboli Rudolf"=>16f,"Oguri Cap"=>24f,_=>21f};
   float r=k<6?stride:k<10?stride*.65f:7f;
   if(Ground(from,Offset(from,a,r),out dest)){
    heading=(float)a;return true;
   }
  }
  dest=from;return false;
 }
 static void Patrol(List<Unit> g,float now){
  if(g.Count<2||g.Count>4||(!formed&&g.Count!=4))return;
  g.Sort((a,b)=>a.leader==b.leader?string.CompareOrdinal(a.id,b.id):(a.leader?-1:1));
  if(!formed){
   if(!g[0].leader||g[1].leader)return;
   formed=true;captain=g[0].id;Log("Squad ready: "+captain+" + 3");
  }
  if(g[1].leader)return;
  if(captain!=g[0].id){captain=g[0].id;hasGoal=false;waiting=false;Log("New patrol lead: "+captain);}
  float far=0;int tail=1;
  for(int i=0;i<g.Count;i++){
   var owner=Owner(g[i]);var memory=Read(owner,"Memory");
   if(memory==null||memory.GetType().GetMember("GoalEnemy",Flags).Length==0){
    if(!warned){Log("Memory.GoalEnemy unavailable. Native AI only.");warned=true;}return;
   }
   if(Read(memory,"GoalEnemy")!=null){
    Contact(g,now);if(now>=quietUntil)Log("Combat: native AI");
    quietUntil=now+8;hasGoal=false;return;
   }
   float d=Distance(g[i].pos,g[0].pos);if(d>far){far=d;tail=i;}
  }
  if(now<quietUntil||now<lastOrder)return;
  lastOrder=now+(captain switch{"Stay Gold"=>3.6f,"Tamamo Cross"=>1.5f,"Gold Ship"=>1.5f+(float)rng.NextDouble()*2f,"Inari One"=>1.7f,_=>2.3f});
  Vector3 c=g[0].pos;
  bool regroup=far>(waiting?Resume:captain=="Symboli Rudolf"?9f:Gather);
  if(regroup!=waiting){Log(regroup?"Regroup":"Patrol resumed");hasGoal=false;waiting=regroup;}
  if(waiting){
   // Walk back toward the last guard; let the mover route around obstacles.
   Vector3 t=g[tail].pos;
   Vector3 meet;
   if(!Ground(c,Offset(c,Math.Atan2(t.z-c.z,t.x-c.x),3f),out meet))meet=c;
   Walk(g[0],meet);
  }else{
   if(hasGoal&&now>deadline){heading+=1.75f;hasGoal=false;}
   if(!hasGoal||Distance(c,goal)<3){
    hasGoal=Choose(c,out goal);deadline=now+16;
   }
   if(hasGoal&&!Walk(g[0],goal)){hasGoal=false;heading+=1.3f;}
  }
  for(int i=1;i<g.Count;i++){
   Vector3 slot;
   Vector3 anchor=c,front;
   if(!waiting&&hasGoal&&Distance(c,goal)>6&&Ground(c,Offset(c,heading,2.5f),out front))anchor=front;
   float radius=g[i].id switch{"Narita Brian"=>6.8f,"Hishi Amazon"=>3.2f,"Daiwa Scarlet"=>4f,"Tokai Teio"=>5.2f,"Gold Ship"=>5.8f,_=>4.5f};
   if(captain=="Symboli Rudolf")radius*=.8f;
   double fan=captain=="Tamamo Cross"?1.5:1.05;
   if(!Ground(c,Offset(anchor,heading+Math.PI+(i-2)*fan,radius),out slot))slot=c;
   if(Distance(g[i].pos,slot)>2.5f)Walk(g[i],slot);
  }
 }
}
}
