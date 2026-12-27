using UnityEngine;
using System;
using System.Reflection;
using System.Collections.Generic;
namespace UnityEngine.AI {
 public struct Hit {public Vector3 position;}
 public static class NavMesh {
 public static bool blocked;
 public static bool SamplePosition(Vector3 v,out Hit h,float d,int mask){h=new Hit{position=v};return true;}
 public static bool Raycast(Vector3 a,Vector3 b,out Hit h,int mask){h=new Hit();return blocked;}
 }
}
public class Fake {
 public Fake AIData{get{return this;}}
 public Fake BotOwner{get{return this;}}
 public Fake Memory{get{return this;}}
 public object GoalEnemy;
 public int calls;
 public Vector3 dest;
 public bool GoToPoint(Vector3 v,bool mustHaveWay,float reachDist=-1,bool getUp=true){
  if(!mustHaveWay||reachDist!=1.25f||!getUp)throw new Exception("arguments");
  calls++;dest=v;return true;
 }
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 public static void Main(){
  var t=typeof(UmaSpacing.Driver);var n=t.GetNestedType("Unit",BindingFlags.NonPublic);
  var g=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(n));
  var step=t.GetMethod("Patrol",BindingFlags.NonPublic|BindingFlags.Static);
  Action<float> tick=x=>step.Invoke(null,new object[]{g,x});
  Action<int,float> place=(i,x)=>n.GetField("pos").SetValue(g[i],new Vector3(x,0,0));
  var b=new Fake[4];
  for(int i=0;i<4;i++){
   var u=Activator.CreateInstance(n);b[i]=new Fake();
   n.GetField("bot").SetValue(u,b[i]);n.GetField("leader").SetValue(u,i==0);
   n.GetField("id").SetValue(u,i.ToString());g.Add(u);
   tick(i);if(i<3)Check(b[0].calls==0,"premature");
  }
  Check(b[0].calls==1&&b[1].calls==1&&b[3].calls==1,"start");
  tick(4);Check(b[0].calls==1,"throttle");
  place(3,14);tick(6);Check(Math.Abs(b[0].dest.x-3)<0.01,"regroup");
  place(3,9);tick(9);Check(Math.Abs(b[0].dest.x-3)<0.01,"wait");
  place(3,7);tick(12);Check(Math.Abs(b[0].dest.x)+Math.Abs(b[0].dest.z)>6,"resume");
  b[2].GoalEnemy=new object();tick(15);b[2].GoalEnemy=null;tick(21);
  Check(b[0].calls==4,"combat");tick(24);Check(b[0].calls==5,"quiet");
  g.RemoveAt(0);int last=b[1].calls;tick(27);Check(b[1].calls==last+1,"succession");
  UnityEngine.AI.NavMesh.blocked=true;tick(45);Check(b[1].calls==last+1,"blocked");
  t.GetMethod("Reset",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
  tick(48);Check(b[1].calls==last+1,"reset");
  Console.WriteLine("Patrol OK");
 }
}
