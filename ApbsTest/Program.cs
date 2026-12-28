using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using SPTarkov.Server.Core.Models.Eft.Common;

namespace SPTarkov.Server.Core.DI { public interface IOnLoad {} }
namespace SPTarkov.Server.Core.Models.Eft.Common {
 public class BossLocationSpawn {public string BossName{get;set;} public string BossEscortType{get;set;} }
}
namespace SPTarkov.Server.Core.Models.Eft.Common.Tables { public class BotType {} }
namespace SPTarkov.Server.Core.Models.Spt.Tables {public class BotTable{} public class TemplateTable{} }
namespace SPTarkov.Server.Core.Utils {public class JsonUtil{}}
namespace SPTarkov.Server.Core.Helpers.Server {public class ModHelper{}}
namespace SPTarkov.Server.Core.Helpers.Items {public class PresetHelper{}}
#if !ABSENT
namespace ProgressiveBotSystem.Helpers {
 public class BotActivityHelper {
  public enum Group { Regular, Boss, Guard }
  [MethodImpl(MethodImplOptions.NoInlining)]
  public Group? GetEnabledBotGroup(string botType) {
    if(botType=="disabled") return null;
    return botType.StartsWith("boss")?Group.Boss:botType.StartsWith("follower")?Group.Guard:Group.Regular;
  }
 }
}
#endif
public class Program {
 public static void Main(string[] args) {
  var assembly=Assembly.LoadFrom(args[0]);
  var patch=assembly.GetType("UmaBotAPI.ApbsCompatibility",true);
  var harmony=new Harmony("test.uma.apbs");
  var methods=harmony.CreateClassProcessor(patch).Patch();
#if ABSENT
  if(methods!=null && methods.Count!=0) throw new Exception("absent");
  Console.WriteLine("OK absent");
#else
  var field=assembly.GetType("UmaBotAPI.ServerMain",true).GetField("wave");
  var helper=new ProgressiveBotSystem.Helpers.BotActivityHelper();
  var pairs=new[]{("bossGluhar","followerGluharAssault"),("bossKolontay","followerKolontayAssault"),("bossBully","followerBully"),("bossSanitar","followerSanitar"),("bossKojaniy","followerKojaniy")};
  int count=0;
  foreach(var pair in pairs){
    foreach(bool active in new[]{false,true,false}){
     field.SetValue(null,active?new BossLocationSpawn{BossName=pair.Item1,BossEscortType=pair.Item2}:null);
     foreach(var other in pairs)foreach(string name in new[]{other.Item1,other.Item2,"pmcusec","pmcbear","assault","bossKilla","disabled"})
     foreach(var role in new[]{name,name.ToLowerInvariant(),name.ToUpperInvariant()}){
       bool skip=(active && (name==pair.Item1||name==pair.Item2))||role=="disabled";
       var value=helper.GetEnabledBotGroup(role);
       if(value.HasValue==skip)throw new Exception(role+" mismatch "+value);
       count++;
     }
    }
  }
  Console.WriteLine(count+" role checks OK");
#endif
 }
}
