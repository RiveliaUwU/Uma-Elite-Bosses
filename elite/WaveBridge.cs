using System;
using System.IO;
using System.Reflection;
namespace UmaSpacing {
public static class WaveBridge {
 const BindingFlags Any=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
 static string leader,guard,zone,amount="3";
 internal static bool GrandPrix {get;private set;}
 static DateTime seen;
 static Type waveType,hMethod;
 static object harmony;
 static MethodInfo patch;
 static void Log(string value){Plugin.Note("[UmaWave] "+value);}
 static object Read(object obj,string n){
  var t=obj.GetType();var f=t.GetField(n,Any);
  return f!=null?f.GetValue(obj):t.GetProperty(n,Any).GetValue(obj,null);
 }
 static void Set(object o,string n,object value){o.GetType().GetProperty(n,Any).SetValue(o,value,null);}
 static void Bind(Type t,string name,int count,string method,bool post,params int[] indices){
  MethodInfo target=null;
  foreach(var m in t.GetMethods(Any))if(m.Name==name&&m.IsStatic&&m.GetParameters().Length==count){
   if(target!=null)throw new AmbiguousMatchException(name);target=m;
  }
  if(target==null)throw new MissingMethodException(name);
  var args=new Type[indices.Length];
  for(int i=0;i<args.Length;i++)args[i]=target.GetParameters()[indices[i]].ParameterType;
  var handler=typeof(WaveBridge).GetMethod(method).MakeGenericMethod(args);
  object[] call=new object[patch.GetParameters().Length];
  call[0]=target;call[post?2:1]=Activator.CreateInstance(hMethod,new object[]{handler});
  patch.Invoke(harmony,call);Log("Hooked "+t.Name+"."+name);
 }
 public static void Install(){
  try{
   var h=Type.GetType("HarmonyLib.Harmony, 0Harmony",true);
   hMethod=h.Assembly.GetType("HarmonyLib.HarmonyMethod",true);
   harmony=Activator.CreateInstance(h,new object[]{"rivalia.umabotapi.localwaves"});
   foreach(var m in h.GetMethods())if(m.Name=="Patch"&&m.GetParameters().Length==6)patch=m;
   var game=Type.GetType("EFT.LocalGame, Assembly-CSharp",true);
   waveType=game.Assembly.GetType("BossLocationSpawn",true);
   Bind(game,"Create",18,"Begin",false,6,8);
   try{Bind(game,"ModifyBossWaveSettings",3,"AfterFilter",true,2,1);}
   catch(Exception e){Log("Filter hook failed: "+e.GetBaseException().Message);}
   Bind(game.Assembly.GetType("BossSpawnScenario",true),"Create",2,"BeforeScenario",false,0);
  }catch(Exception e){Log("Install failed: "+e.GetBaseException().Message);}
 }
 public static void Begin<T,S>(T __6,S __8){
  leader=null;guard=null;amount="3";GrandPrix=false;
  try{
   string map=Convert.ToString(Read(__6,"Id")).ToLowerInvariant();
   bool enabled=(bool)Read(__8,"IsBosses");
   Log("Create "+map+" IsBosses="+enabled);
   if(!enabled||String.IsNullOrEmpty(map))return;
   var paths=Type.GetType("BepInEx.Paths, BepInEx.Core");
   var root=paths==null?null:paths.GetProperty("GameRootPath",Any);
   string dir=root==null?Environment.CurrentDirectory:(string)root.GetValue(null,null);
   string file=Path.Combine(dir,"SPT_Runtime/user/mods/UmaBotAPI/uma-local-wave.txt");
   if(!File.Exists(file)){Log("Missing local ticket");return;}
   var stamp=File.GetLastWriteTimeUtc(file);
   var age=(DateTime.UtcNow-stamp).TotalSeconds;
   if(stamp<=seen||age< -5||age>600){Log("Stale local ticket");return;}
   string[] v=File.ReadAllText(file).Trim().Split('|');
   if((v.Length!=4&&(v.Length!=5||v[4]!="15"))||v[0]!=map||String.IsNullOrWhiteSpace(v[3])){Log("No matching wave ticket");return;}
   switch(v[1]+"|"+v[2]){
    case "bossBully|followerBully":case "bossSanitar|followerSanitar":
    case "bossGluhar|followerGluharAssault":case "bossKolontay|followerKolontayAssault":
    case "bossKojaniy|followerKojaniy":break;
    default:Log("Unknown pair");return;
   }
   GrandPrix=v.Length==5;amount=GrandPrix?"15":"3";leader=v[1];guard=v[2];zone=v[3];seen=stamp;Log("Confirmed local order "+leader+" + "+amount+" "+guard);
  }catch(Exception e){Log("Begin: "+e.GetBaseException().Message);}
 }
 static object At(object a,int i){
  var idx=a.GetType().GetProperty("Item",Any);
  return idx.GetValue(a,new object[]{Convert.ChangeType(i,idx.GetIndexParameters()[0].ParameterType)});
 }
 static void Put(object a,int i,object o){
  var idx=a.GetType().GetProperty("Item",Any);
  idx.SetValue(a,o,new object[]{Convert.ChangeType(i,idx.GetIndexParameters()[0].ParameterType)});
 }
 static void Ensure<T>(ref T waves,string stage,bool init){
  if(leader==null)return;
  try{
   int count=(object)waves==null?0:Convert.ToInt32(Read(waves,"Length"));
   if(count<0||count>4096)return;
   for(int i=0;i<count;i++){
    object w=At(waves,i);if(w==null)continue;
    bool same=string.Equals((string)Read(w,"BossName"),leader,StringComparison.OrdinalIgnoreCase);
    bool escort=string.Equals((string)Read(w,"BossEscortType"),guard,StringComparison.OrdinalIgnoreCase);
    if(!same&&!escort)continue;
    if(same&&escort&&(Convert.ToString(Read(w,"BossEscortAmount"))==amount||GrandPrix)&&
       string.Equals((string)Read(w,"BossZone"),zone,StringComparison.OrdinalIgnoreCase)){
     if(Convert.ToString(Read(w,"BossEscortAmount"))!=amount){
      Set(w,"BossEscortAmount",amount);waveType.GetMethod("Init",Any).Invoke(w,null);
     }
     Set(w,"ForceSpawn",true);Set(w,"IgnoreMaxBots",true);Set(w,"BossChance",100f);Set(w,"ShallSpawn",true);
     Log(stage+" present "+leader+"; enabled, no duplicate");
    }else Log(stage+" conflicting role, left unchanged");
    return;
   }
   var wave=Activator.CreateInstance(waveType);
   Set(wave,"BossName",leader);Set(wave,"BossZone",zone);
   Set(wave,"BossEscortType",guard);Set(wave,"BossEscortAmount",amount);
   Set(wave,"BossDifficult","impossible");Set(wave,"BossEscortDifficult","impossible");
   Set(wave,"TriggerId","");Set(wave,"TriggerName","");Set(wave,"Time",-1f);
   Set(wave,"BossChance",100f);Set(wave,"ForceSpawn",true);Set(wave,"IgnoreMaxBots",true);
   if(init)waveType.GetMethod("Init",Any).Invoke(wave,null);
   Set(wave,"ShallSpawn",true);
   var ctor=typeof(T).GetConstructor(new Type[]{typeof(long)})??typeof(T).GetConstructor(new Type[]{typeof(int)});
   object result=ctor.Invoke(new object[]{Convert.ChangeType(count+1,ctor.GetParameters()[0].ParameterType)});
   for(int i=0;i<count;i++)Put(result,i,At(waves,i));
   Put(result,count,wave);waves=(T)result;
   Log(stage+" restored "+leader+" +"+amount+", waves="+(count+1));
  }catch(Exception e){Log(stage+" error: "+e.GetBaseException().Message);}
 }
 public static void AfterFilter<T,S>(T __2,S __1,ref T __result){
  if(leader==null)return;
  try{
   if(!(bool)Read(__1,"IsBosses")){leader=null;return;}
   Ensure(ref __result,"after filter",true);
  }catch(Exception e){Log("Filter: "+e.GetBaseException().Message);}
 }
 public static void BeforeScenario<T>(ref T __0){
  Ensure(ref __0,"before scenario",true);leader=null;
 }
}
}
