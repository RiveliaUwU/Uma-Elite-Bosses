using BepInEx.Configuration;
using UmaSpacing;
var tmp=Directory.CreateTempSubdirectory();
var cwd=Environment.CurrentDirectory;
try{
Environment.CurrentDirectory=tmp.FullName;
var dir=Directory.CreateDirectory("SPT_Runtime/user/mods/UmaBotAPI").FullName;
File.WriteAllText(dir+"/config.json","{\"spawnChancePercent\": 83}");
File.WriteAllText(dir+"/GrandPrix.txt","67");
var cfg=new ConfigFile(tmp.FullName+"/test.cfg",true);
var menu=typeof(Deployment).Assembly.GetType("UmaSpacing.SpawnMenu");
menu.GetMethod("Bind").Invoke(null,new object[]{cfg});
foreach(var kv in cfg)Console.WriteLine(kv.Key+" "+kv.Value.BoxedValue);
var mode=cfg["Boss UMA","Grand Prix - Placement"];
var rate=cfg["Boss UMA","Grand Prix - Chance (%)"];
if((int)rate.BoxedValue!=67||(Deployment)mode.BoxedValue!=Deployment.Disperse)throw new Exception("defaults");
mode.BoxedValue=Deployment.Equipes;
foreach(int v in new[]{0,23,100}){
rate.BoxedValue=v;
if(File.ReadAllText(dir+"/GrandPrix.txt")!=v.ToString())throw new Exception("rate");
}
cfg.Reload();
if((Deployment)mode.BoxedValue!=Deployment.Equipes)throw new Exception("mode");
Console.WriteLine("PASS config");
}finally{Environment.CurrentDirectory=cwd;tmp.Delete(true);}
