using System.Reflection;
using SPTarkov.Server.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SPTarkov.Server.Core.Utils;
var dir=Directory.CreateTempSubdirectory("uma").FullName;
var dll=Path.Combine(dir,"UmaBotAPI.dll");
File.Copy(Path.GetFullPath(args[0]),dll);
var file=Path.Combine(dir,"config.json");
string Json(int value)=>"{\"spawnChancePercent\":"+value+"}";
if(args.Length<2 || args[1]!="missing")File.WriteAllText(file,args.Length>1?"{":Json(25));
var asm=Assembly.LoadFrom(dll);
Console.WriteLine(asm.GetTypes().Length+" types loaded");
var meta=(SPTarkov.Server.Core.Models.Spt.Mod.IModMetadata)Activator.CreateInstance(asm.GetType("UmaBotAPI.ModMetadata"));
Console.WriteLine(meta.Version+" / "+meta.ModDependencies.Single().Value);
var type=asm.GetType("UmaBotAPI.SicProvider",true);
Console.WriteLine(type.GetCustomAttributes().Single());
var provider=(IConfigEditorConfigProvider)Activator.CreateInstance(type);
var cfg=provider.GetConfigs().Single();
if(cfg.FilePath!=file)throw new Exception("Path");
var test=asm.GetType("UmaBotAPI.ServerMain").GetMethod("PassesSpawnRoll").CreateDelegate<Func<int,bool>>();
void Check(int n){
 if(Enumerable.Range(0,100).Count(test)!=n)throw new Exception($"expected {n}");
}
Check(args.Length>1?80:25);
if(args.Length>1 && args[1]=="bad" && File.ReadAllText(Directory.GetFiles(dir,"*.invalid-*").Single())!="{")throw new Exception("backup");
var api=new ConfigEditorService(new ServiceCollection().BuildServiceProvider(),new JsonUtil([]),[provider],NullLogger<ConfigEditorService>.Instance);
Console.WriteLine(await api.GetSnapshotAsync(cfg.Id));
for(int n=-1;n<=101;n++){
 await api.ApplyToRuntimeAsync(cfg.Id,Json(n));
 Check(Math.Clamp(n,0,100));
}
await api.ApplyToRuntimeAsync(cfg.Id,Json(37));
await api.SaveToDiskAsync(cfg.Id,Json(37));
Console.WriteLine(File.ReadAllText(file));
if(!File.ReadAllText(file).Contains("37"))throw new Exception("save failed");
Console.WriteLine("SIC OK");
var refresh=asm.GetType("UmaBotAPI.ServerMain").GetMethod("RefreshFromDisk").CreateDelegate<Action>();
refresh();Check(37);
await api.ApplyToRuntimeAsync(cfg.Id,Json(18));
refresh();Check(18);
foreach(int n in new[]{0,100,29}){
 File.WriteAllText(file,Json(n));
 File.SetLastWriteTimeUtc(file,DateTime.UtcNow.AddSeconds(n+10));
 refresh();Check(n);
 if((int)cfg.RuntimeType.GetProperty("SpawnChancePercent").GetValue(cfg.RuntimeConfig)!=n) throw new Exception("Stale SIC");
}
File.WriteAllText(file,"{");refresh();Check(29);
Console.WriteLine("Live reload OK");
