using Path=System.IO.Path;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Mod;
namespace UmaCards;
public class Metadata : IModMetadata {
 public string ModGuid {get;init;}="rivalia.umacards";
 public string Name {get;init;}="UMA Elite Bosses - Cards";
 public string Author {get;init;}="Rivalia";
 public List<string>? Contributors {get;init;}
 public SemanticVersioning.Version Version {get;init;}=new("1.4.0");
 public SemanticVersioning.Range SptVersion {get;init;}=new("~5.0.1");
 public bool HasPrepatcher {get;init;}
 public List<string>? Incompatibilities {get;init;}
 public Dictionary<string,SemanticVersioning.Range>? ModDependencies {get;init;}=new(){["rivalia.umabotapi"]=new(">=1.4.0 <2.0.0")};
 public string? Url {get;init;}
 public string License {get;init;}="MIT (code)";
}
