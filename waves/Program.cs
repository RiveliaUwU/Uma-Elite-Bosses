using System.Reflection;
using System.Runtime.CompilerServices;
using Mono.Cecil;
var root=Path.GetFullPath("ref/RaidOverhaul");
AppDomain.CurrentDomain.AssemblyResolve+=(_,a)=>{var p=Path.Combine(root,new AssemblyName(a.Name).Name+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};
if(args.Length==0){
foreach(var f in new[]{"Assembly-CSharp","UnityEngine.AudioModule","Il2Cppmscorlib"}){
var path=root+"/interop/"+f+".dll"; if(!File.Exists(path))continue;
var m=ModuleDefinition.ReadModule(path);
if(f=="Assembly-CSharp")foreach(var ty in m.Types){foreach(var x in ty.Methods.Where(x=>ty.Name=="VoicePreviewSpeaker"||ty.Name=="PlayerVoiceLoader"||x.Parameters.FirstOrDefault()?.ParameterType.Name=="EPhraseTrigger"&&(x.Name=="Say"||x.Name=="Play")))Console.WriteLine(x);}
foreach(var t in m.Types.Where(t=>t.Name is "PlayerVoiceLoader" or "AudioClip" or "Task" or "InGameBundles" or "AudioSource" or "Speaker"))
foreach(var x in t.Methods.Where(x=>new[]{"LoadVoice","LoadVoiceInternal","SetData","Create","PlayClipAtPoint","FromResult","get_CompletedTask","TakePhrasePath","Play"}.Contains(x.Name)))Console.WriteLine(x);
}return;}
var asm=Assembly.LoadFrom(args[0]);
Console.WriteLine(Assembly.Load("SPTarkov.Server.Core"));
foreach(var t in asm.GetTypes())foreach(var m in t.GetMethods(BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)){
try{RuntimeHelpers.PrepareMethod(m.MethodHandle);if(m.Name=="Postfix")Console.WriteLine("OK "+t);}
catch(Exception){throw;}
}
if(args.Length<2)return;
var main=asm.GetType("UmaBotAPI.ServerMain");
var post=asm.GetType("UmaBotAPI.RaidPatch").GetMethod("Postfix");
var location=post.GetParameters()[1].ParameterType;
void Set(string name,object o)=>main.GetField(name).SetValue(null,o);
Set("self",RuntimeHelpers.GetUninitializedObject(main));
Set("ticketPath",Path.GetTempFileName());
foreach(var field in new[]{"profiles","native"}){
 var d=(System.Collections.IDictionary)Activator.CreateInstance(main.GetField(field).FieldType);
 foreach(var name in Directory.GetFiles("elite/db/bots/sharedTypes").Select(Path.GetFileNameWithoutExtension).Concat(new[]{"bossgluhar","followergluharassault"}))
  d.Add(name,RuntimeHelpers.GetUninitializedObject(d.GetType().GetGenericArguments()[1]));
 Set(field,d);
}
foreach(int n in new[]{0,100}){
 var cfg=main.GetField("settings").GetValue(null);
 cfg.GetType().GetProperty("SpawnChancePercent").SetValue(cfg,n);
 var loc=Activator.CreateInstance(location);
 post.Invoke(null,new object[]{"Sandbox_start",loc});
 var list=(System.Collections.IList)location.GetProperty("BossLocationSpawn").GetValue(loc);
 if((list?.Count??0)!=n/100)throw new Exception("wave count");
 if(n==100&&list[0].GetType().GetProperty("BossEscortAmount").GetValue(list[0]).ToString()!="3")throw new Exception("escorts");
 Console.WriteLine("OK "+n+"%");
}
var harmony=Assembly.Load("0Harmony").GetType("HarmonyLib.Harmony");
var instance=Activator.CreateInstance(harmony,"uma.validation");
harmony.GetMethod("PatchAll",new[]{typeof(Assembly)}).Invoke(instance,new object[]{asm});
Console.WriteLine("Harmony PatchAll OK");
var profiles=(System.Collections.IDictionary)main.GetField("profiles").GetValue(null);
var names=profiles.Keys.Cast<string>().ToDictionary(k=>profiles[k],k=>k,ReferenceEqualityComparer.Instance);
var counts=new Dictionary<string,int>();
var saved=Console.Out;Console.SetOut(TextWriter.Null);
for(int i=0;i<1500;i++){
 var loc=Activator.CreateInstance(location);
 post.Invoke(null,new object[]{"Sandbox_start",loc});
 var squad=new[]{"chosen","one","two","three"}.Select(slot=>names[main.GetField(slot).GetValue(null)]).ToArray();
 if(squad.Distinct().Count()!=4||squad.Count(k=>k.EndsWith("goldship"))>1||!squad[0].StartsWith("boss")||squad.Skip(1).Any(k=>!k.StartsWith("follower")))throw new Exception("Invalid squad");
 foreach(var k in squad)counts[k]=counts.GetValueOrDefault(k)+1;
}
Console.SetOut(saved);
if(counts.Count!=13)throw new Exception("missing profile");
foreach(var p in counts)Console.WriteLine(p);
Console.WriteLine("PASS 1500 draws");
var selected=profiles["bossumastaygold"];
var native=profiles["bossgluhar"];
var appearance=selected.GetType().GetProperty("BotAppearance");
var voice=appearance.PropertyType.GetProperty("Voice");
var original=Activator.CreateInstance(appearance.PropertyType);
var dict=Activator.CreateInstance(voice.PropertyType);
voice.SetValue(original,dict);appearance.SetValue(native,original);
appearance.SetValue(selected,Activator.CreateInstance(appearance.PropertyType));
main.GetField("chosen").SetValue(null,selected);
object[] pms={"bossGluhar",native};
asm.GetType("UmaBotAPI.TemplatePatch").GetMethod("Postfix").Invoke(null,pms);
if(pms[1]!=selected||voice.GetValue(appearance.GetValue(selected))!=dict)throw new Exception("native voice");
Console.WriteLine("PASS Stay Gold native voice");
var ju=Assembly.Load("SPTarkov.Server.Core").GetType("SPTarkov.Server.Core.Utils.JsonUtil");
foreach(var ctor in ju.GetConstructors())Console.WriteLine(ctor);
var reg=ju.Assembly.GetType("SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator")??ju.Assembly.GetTypes().First(t=>t.Name=="SptJsonConverterRegistrator");var regs=Array.CreateInstance(reg,1);regs.SetValue(Activator.CreateInstance(reg),0);var util=Activator.CreateInstance(ju,new object[]{regs});
var parse=ju.GetMethods().Single(x=>x.Name=="DeserializeFromFile"&&!x.IsGenericMethod&&x.GetParameters().Length==2);
foreach(var f in Directory.GetFiles("elite/db/bots/sharedTypes","*.json")){
 var bot=parse.Invoke(util,new object[]{Path.GetFullPath(f),selected.GetType()});
 if(bot==null||appearance.GetValue(bot)==null)throw new Exception(f);
}
Console.WriteLine("PASS 13 profiles via SPT");
