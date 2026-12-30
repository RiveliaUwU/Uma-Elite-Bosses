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
var testDir=Directory.CreateTempSubdirectory("uma-").FullName;
Set("ticketPath",Path.Combine(testDir,"ticket.txt"));
Set("settingsPath",Path.Combine(testDir,"config.json"));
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
if(counts.Count!=17)throw new Exception("missing profile");
foreach(var p in counts)Console.WriteLine(p);
Console.WriteLine("PASS 1500 draws");
var batch=asm.GetType("UmaBotAPI.EscortBatchPatch").GetMethod("Prefix");
var startGuard=asm.GetType("UmaBotAPI.EscortIndexPatch").GetMethod("Prefix");
var endGuard=asm.GetType("UmaBotAPI.EscortIndexPatch").GetMethod("Finalizer");
var template=asm.GetType("UmaBotAPI.TemplatePatch").GetMethod("Postfix");
dynamic details=Activator.CreateInstance(batch.GetParameters()[0].ParameterType);
details.Role="assault";details.BotCountToGenerate=15;batch.Invoke(null,new object[]{details});
if(details.BotCountToGenerate!=15)throw new Exception("native batch changed");
dynamic wave=main.GetField("wave").GetValue(null);
string guardRole=wave.BossEscortType;
details.Role=guardRole;batch.Invoke(null,new object[]{details});
if(details.BotCountToGenerate!=3)throw new Exception("escort batch");
var guardsByIndex=new[]{"one","two","three"}.Select(n=>main.GetField(n).GetValue(null)).ToArray();
Parallel.For(0,300,i=>{
 object[] hook={details,i%3,0};
 startGuard.Invoke(null,hook);
 try{
 for(int j=0;j<=i%4;j++){
 object[] lookup={guardRole,profiles["bossgluhar"]};
 template.Invoke(null,lookup);
 if(!ReferenceEquals(lookup[1],guardsByIndex[i%3]))throw new Exception("slot changed");}
 }finally{endGuard.Invoke(null,new[]{hook[2]});}
});
Console.WriteLine("PASS 300 parallel guard slots and repeated template reads");
var gp=Path.Combine(testDir,"GrandPrix.txt");
File.WriteAllText(gp,"100");
var allSlots=new[]{"chosen","one","two","three"}.Concat(Enumerable.Range(4,12).Select(i=>"racer"+i)).ToArray();
var winners=new Dictionary<string,int>();
Console.SetOut(TextWriter.Null);
for(int raid=0;raid<1600;raid++){
 var loc=Activator.CreateInstance(location);
 post.Invoke(null,new object[]{"sandbox_high",loc});
 dynamic current=main.GetField("wave").GetValue(null);
 if(current.BossEscortAmount!="15"||current.ForceSpawn!=true||current.IgnoreMaxBots!=true)throw new Exception("event wave");
 var roles=allSlots.Select(slot=>names[main.GetField(slot).GetValue(null)]).ToArray();
 if(roles.Select(k=>k.Replace("followerumagoldship","bossumagoldship")).Distinct().Count()!=16||roles[0]=="followerumagoldship"||roles.Skip(1).Contains("bossumagoldship"))throw new Exception("event duplicate");
 winners[roles[0]]=winners.GetValueOrDefault(roles[0])+1;
}
Console.SetOut(saved);
if(winners.Count!=16)throw new Exception("not all leaders");
Console.WriteLine("PASS 1600 Grand Prix raids, 16 distinct winners, min "+winners.Values.Min()+" max "+winners.Values.Max());
var ticket=(string)main.GetField("ticketPath").GetValue(null);
if(!File.ReadAllText(ticket).EndsWith("|15"))throw new Exception("ticket");
batch.Invoke(null,new object[]{details});
if(details.BotCountToGenerate!=15)throw new Exception("event guard amount");
Parallel.For(0,600,i=>{
 object[] hook={details,i%15,0};
 startGuard.Invoke(null,hook);
 try{
 for(int repeat=0;repeat<2;repeat++){
 object[] lookup={guardRole,profiles["bossgluhar"]};
 template.Invoke(null,lookup);
 if(!ReferenceEquals(lookup[1],main.GetField(allSlots[1+i%15]).GetValue(null)))throw new Exception("unstable event slot");}
 }finally{endGuard.Invoke(null,new[]{hook[2]});}
});
Console.WriteLine("PASS 600 parallel event slots");
foreach(var v in new[]{"0","bad","-1"}){
 File.WriteAllText(gp,v);
 post.Invoke(null,new object[]{"sandbox_high",Activator.CreateInstance(location)});
 batch.Invoke(null,new object[]{details});
 if(details.BotCountToGenerate!=3||File.ReadAllText(ticket).EndsWith("|15"))throw new Exception("classic reset");
}
Console.WriteLine("PASS classic fallback");
Directory.Delete(testDir,true);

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
 dynamic data=bot;
 bool isBoss=Path.GetFileName(f).StartsWith("boss");
 var pack=(System.Collections.IDictionary)data.BotInventory.Items.Backpack;
 var heal=(System.Collections.IDictionary)data.BotGeneration.Items.Healing.Whitelist;
 var weights=(System.Collections.IDictionary)data.BotGeneration.Items.Healing.Weights;
 var draws=(System.Collections.IDictionary)data.BotGeneration.Items.BackpackLoot.Weights;
 if(pack.Count!=12||pack.Values.Cast<double>().Sum()!=(isBoss?100:400)||heal.Count!=7||weights.Keys.Cast<object>().Select(Convert.ToInt32).Single()!=(isBoss?4:3)||draws.Keys.Cast<object>().Select(Convert.ToInt32).Single()!=1)throw new Exception("Invalid pools "+f);
}
Console.WriteLine("PASS 17 profiles via SPT");
{
var flags1=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
var obj=main.GetField("self").GetValue(null);
object InitField(string n){var f=main.GetField(n,flags1);var v=RuntimeHelpers.GetUninitializedObject(f.FieldType);f.SetValue(obj,v);return v;}
object InitProp(object o,string n){var f=o.GetType().GetProperty(n);var v=Activator.CreateInstance(f.PropertyType);f.SetValue(o,v);return v;}
var tpls=(System.Collections.IDictionary)InitProp(InitField("templates"),"Items");
var types=(System.Collections.IDictionary)InitProp(InitField("bots"),"Types");
var trialProfiles=(System.Collections.IDictionary)main.GetField("profiles").GetValue(null);
object ReadBot(string key)=>parse.Invoke(util,new object[]{Path.GetFullPath("elite/db/bots/sharedTypes/"+key+".json"),selected.GetType()});
dynamic sample=ReadBot("bossumaoguri");
types.Add("pmcusec",sample);
var builds=(System.Collections.IDictionary)InitProp(sample.BotInventory,"WeaponBuilds");
var kt=tpls.GetType().GenericTypeArguments[0];
var convert=kt.GetMethods().Single(m=>m.Name=="op_Implicit"&&m.GetParameters()[0].ParameterType==typeof(string));
var roles=System.Text.Json.JsonDocument.Parse(File.ReadAllText("elite/loadouts.json")).RootElement;
int tests=0;
foreach(var role in roles.EnumerateObject()){
 dynamic target=ReadBot(role.Name);trialProfiles[role.Name]=target;
 var eq=(System.Collections.IDictionary)target.BotInventory.Equipment;
 foreach(var row in role.Value.EnumerateArray()){
 string id=row[1].GetString();int slot=row[2].GetInt32();int weight=row[3].GetInt32();
 object key=convert.Invoke(null,new object[]{id});
 if(!tpls.Contains(key)){
 var temp=Activator.CreateInstance(tpls.GetType().GenericTypeArguments[1]);tpls[key]=temp;
 var props=InitProp(temp,"Properties");props.GetType().GetProperty("Caliber").SetValue(props,"Caliber68x51");
 var bs=(System.Collections.IList)Activator.CreateInstance(builds.GetType().GenericTypeArguments[1]);
 builds.Add(key,bs);var build=Activator.CreateInstance(bs.GetType().GenericTypeArguments[0]);bs.Add(build);
 var items=(System.Collections.IList)InitProp(build,"Items");
 for(int j=0;j<2;j++){var item=Activator.CreateInstance(items.GetType().GenericTypeArguments[0]);item.GetType().GetProperty("Template").SetValue(item,key);items.Add(item);}
 if(tests==0){
  var groups=ju.Assembly.GetType("SPTarkov.Server.Core.Models.Enums.BaseClasses");
  double Score(string group,string role,string kind){
   temp.GetType().GetProperty("Parent").SetValue(temp,groups.GetField(group).GetValue(null));
   return (double)main.GetMethod("ScoreBuild",flags1).Invoke(obj,new object[]{items,role,kind});
  }
  if(Score("SILENCER","followerumarice","smg")<=Score("SILENCER","bossumaoguri","smg")||
     Score("OPTIC_SCOPE","followerumacafe","sniperRifle")<=Score("COLLIMATOR","followerumacafe","sniperRifle")||
     Score("COMPACT_COLLIMATOR","bossumaoguri","pistol")<=Score("ASSAULT_SCOPE","bossumaoguri","pistol"))
    throw new Exception("Optics or suppressor preference");
  Console.WriteLine("PASS native sight and suppressor scoring");
 }
 }
 main.GetMethod("AddWeapon",flags1).Invoke(obj,new object[]{role.Name,id,row[0].GetString(),slot,weight});
 var pool=(System.Collections.IDictionary)eq[Enum.ToObject(eq.GetType().GenericTypeArguments[0],slot)];
 if(!pool.Contains(key)||(double)pool[key]!=weight)throw new Exception("bad slot "+id);
 tests++;
 }
 if(target.BotChances.EquipmentChances["Holster"]!=100)throw new Exception("holster disabled");
}
Console.WriteLine("PASS "+tests+" simulated build registrations");
}
