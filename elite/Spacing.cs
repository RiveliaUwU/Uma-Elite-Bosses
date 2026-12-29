using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using BepInEx;
using BepInEx.Unity.IL2CPP;
[assembly:AssemblyVersion("1.4.0.0")]
namespace UmaSpacing {
[BepInPlugin("rivalia.umabotapi","Uma Elite Bosses","1.4.0")]
public sealed class Plugin:BasePlugin {
 internal static Action<string> Note=Console.WriteLine;
 public override void Load(){
  try{
  var logger=typeof(BasePlugin).GetProperty("Log").GetValue(this,null);
  var log=logger.GetType().GetMethod("LogInfo",new Type[]{typeof(object)});
  if(log!=null) Note=s=>log.Invoke(logger,new object[]{s});
  }catch(Exception e){Console.WriteLine(e);}
  try{SpawnMenu.Bind(Config);}catch(Exception e){Note("[UMA] Config binding failed "+e);}
  WaveBridge.Install();
  foreach(var m in typeof(BasePlugin).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)){
   if(m.Name!="AddComponent"||!m.IsGenericMethodDefinition||m.GetParameters().Length!=0)continue;
   m.MakeGenericMethod(typeof(Driver)).Invoke(this,null);
   Note("Uma Elite Bosses 1.4.0 patrol active");return;
  }
  Note("No AddComponent method available");
 }
}
public sealed partial class Driver:MonoBehaviour {
 public Driver(IntPtr p):base(p){}
 static float next;
 static bool warned;
 static Type worldSlot;
 static string raid="";
 const BindingFlags Flags=BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.FlattenHierarchy;
 static object Read(object o,string key){
  if(o==null)return null;
  var t=o as Type??o.GetType();
  var p=t.GetProperty(key,Flags);
  if(p!=null)return p.GetValue(o is Type?null:o,null);
  var f=t.GetField(key,Flags);return f==null?null:f.GetValue(o is Type?null:o);
 }
 static string Text(object o,string k){return Convert.ToString(Read(o,k))??"";}
 static void Log(string s){Plugin.Note("[UmaPatrol] "+s);}
 sealed class Unit { public object bot; public string id; public Vector3 pos; public bool leader; }
 static int Identify(object info){
  string r=Text(Read(info,"Settings"),"Role").ToLowerInvariant();
  string n=Text(info,"Nickname").Trim();
  if(r=="bossbully"||r=="bosssanitar"||r=="bossgluhar"||r=="bosskolontay"||r=="bosskojaniy"){
   switch(n){case "Tamamo Cross":case "Oguri Cap":case "Agnes Tachyon":case "Inari One":case "Symboli Rudolf":case "Gold Ship":case "Stay Gold":return 1;}
  }
  if(r=="followerbully"||r=="followersanitar"||r=="followergluharassault"||r=="followerkolontayassault"||r=="followerkojaniy"){
   switch(n){case "Daiwa Scarlet":case "Hishi Amazon":case "T.M. Opera O":case "Tokai Teio":case "Gold Ship":case "Narita Brian":return 2;}
  }
  return 0;
 }
 static float D(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return (float)Math.Sqrt(x*x+z*z);}
 static MethodInfo sample,ray;
 static bool Ground(Vector3 from,Vector3 test,out Vector3 dest){
  dest=test;
  if(sample==null||ray==null){
   var nav=Type.GetType("UnityEngine.AI.NavMesh, UnityEngine.AIModule",true);
   foreach(var m in nav.GetMethods()){
    var p=m.GetParameters();if(p.Length!=4||p[3].ParameterType!=typeof(int))continue;
    if(m.Name=="SamplePosition"&&p[1].ParameterType.IsByRef)sample=m;
    if(m.Name=="Raycast"&&p[2].ParameterType.IsByRef)ray=m;
   }
   if(sample==null||ray==null)throw new MissingMethodException("NavMesh.SamplePosition/Raycast");
  }
  object[] args={test,null,0.65f,-1};
  if(!(bool)sample.Invoke(null,args))return false;
  dest=(Vector3)Read(args[1],"position");
  if(Math.Abs(dest.y-from.y)>0.8f)return false;
  return !(bool)ray.Invoke(null,new object[]{from,dest,null,-1});
 }
 static void Reset(){warned=false;raid="";ResetPatrol();}
 public void Update(){
  float now=Time.realtimeSinceStartup;
  SpawnMenu.Tick(now);
  if(now<next)return;next=now+1.25f;
  try{
   if(worldSlot==null)worldSlot=Type.GetType("Comfort.Common.Singleton\u00601, Comfort",true).MakeGenericType(Type.GetType("EFT.GameWorld, Assembly-CSharp",true));
   var w=Read(worldSlot,"Instance");var main=Read(w,"MainPlayer");
   if(main==null||main.GetType().Name=="HideoutPlayer"){Reset();return;}
   string key=Text(w,"Pointer");if(key=="")key=Text(main,"Pointer");
   if(raid!=key){Reset();raid=key;Log("Monitoring native Uma team");}

   var list=Read(w,"AllAlivePlayersList");if(list==null)return;
   var index=list.GetType().GetProperty("Item",new Type[]{typeof(int)});
   int count=Convert.ToInt32(Read(list,"Count"));
   var group=new List<Unit>();
   for(int i=0;i<count;i++){
    var b=index.GetValue(list,new object[]{i});if(b==null)continue;
    var pos=Read(b,"Position");if(!(pos is Vector3))continue;
    var info=Read(Read(b,"Profile"),"Info");
    int kind=Convert.ToBoolean(Read(b,"IsAI"))&&!Convert.ToBoolean(Read(b,"IsYourPlayer"))?Identify(info):0;
    if(kind==0)continue;
    group.Add(new Unit{bot=b,pos=(Vector3)pos,id=Text(info,"Nickname"),leader=kind==1});
   }
   Patrol(group,now);
  }catch(Exception e){if(!warned){Log(e.GetBaseException().ToString());warned=true;}next=now+3;}
 }
}
}
