using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
namespace UmaSpacing;
public enum Deployment { Disperse, Equipes, Groupe, Aleatoire }
public sealed partial class Driver {
 static Deployment layoutMode;
 static bool initialized;
 static readonly HashSet<IntPtr> placed=new();
 static readonly List<Vector3> candidates=new(),occupiedPoints=new(),centers=new();
 static void ResetPlacement(){
  ClearFormation();initialized=false;placed.Clear();candidates.Clear();occupiedPoints.Clear();centers.Clear();
 }
 static void CollectPoints(){
#if MOCK
  candidates.AddRange(MockPoints);
#else
  var zones=UnityEngine.Object.FindObjectsOfType<BotZone>();
  if(zones==null)return;
  foreach(var z in zones)try{
   if(z==null)continue;
   var points=z.SpawnPoints;
   if(points!=null)foreach(var p in points)
    if(p!=null&&!p.SpawnBlocked&&!p.IsSnipeZone&&Valid(p.Position))candidates.Add(p.Position);
   var ways=z.PatrolWays;
   if(ways==null)continue;
   foreach(var way in ways){
    var pts=way?.Points;if(pts==null)continue;
    for(int j=0;j<pts.Count;j+=Math.Max(1,pts.Count/10)){
     var pt=pts[j];if(pt!=null&&Valid(pt.Position))candidates.Add(pt.Position);
    }
   }
  }catch(Exception e){Error(e);}
#endif
 }
#if MOCK
 internal static List<Vector3> MockPoints=new();
 internal static Deployment MockMode=>layoutMode;
#endif
 static bool Safe(Vector3 p,List<EFT.Player> others){
  if(!Valid(p))return false;
  foreach(var b in others)if(b!=null&&D(b.Position,p)<(b.IsAI?6:32))return false;
  foreach(var q in occupiedPoints)if(D(q,p)<2.5f)return false;
  return true;
 }
 static bool Locate(List<EFT.Player> others,out Vector3 dest){
  dest=default;
  if(layoutMode==Deployment.Equipes&&placed.Count%4!=1){
   var c=centers[centers.Count-1];
   float a=Rand(0,6.28f);
   for(int i=0;i<20;i++){
    var q=Offset(c,a+i*2.4f,3.5f+i*.53f);
    if(Ground(c,q,out var point,2.5f)&&Safe(point,others)){dest=point;return true;}
   }
   return false;
  }
  for(int tries=0;tries<16&&candidates.Count>0;tries++){
   float best=-1;int index=-1;
   for(int j=0;j<candidates.Count;j++){
    var p=candidates[j];float score=100000;
    foreach(var q in occupiedPoints)score=Math.Min(score,D(p,q));
    if(score<5||score<=best||!Safe(p,others))continue;
    best=score;index=j;
   }
   if(index<0)break;
   var pos=candidates[index];candidates.RemoveAt(index);
   if(NavMesh.SamplePosition(pos,out var h,2.5f,-1)&&Safe(h.position,others)){
    dest=h.position;return true;
   }
  }
  return false;
 }
 static void Place(List<Unit> group,List<EFT.Player> others){
  if(!initialized){
   initialized=true;layoutMode=SpawnMenu.Mode;
   if(layoutMode==Deployment.Aleatoire)layoutMode=(Deployment)rng.Next(3);
   Log("Grand Prix placement "+layoutMode);
   if(layoutMode!=Deployment.Groupe)CollectPoints();
  }
  if(layoutMode==Deployment.Groupe||placed.Count>=16)return;
  foreach(var u in group){
   if(placed.Count>=16||!placed.Add(u.owner.Pointer))continue;
   slots[u.owner.Pointer]=placed.Count-1;
   try{
    if(placed.Count==1||u.owner.Memory.IsUnderFire||u.owner.Memory.GoalEnemy?.IsVisible==true)continue;
    if(!Locate(others,out var dest)){Log("No safe position for "+u.id);continue;}
    u.owner.StopMove();
    u.bot.Teleport(dest,true);
    u.pos=dest;
    Log("Placed "+u.id+" at "+dest);
   }catch(Exception e){Error(e);}
   finally{
    occupiedPoints.Add(u.pos);
    if(placed.Count%4==1)centers.Add(u.pos);
   }
  }
 }
}
