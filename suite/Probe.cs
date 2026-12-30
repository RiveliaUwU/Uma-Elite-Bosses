using UnityEngine;
public enum PlaceForCheckType{simple,danger,suspicious}
namespace UmaSpacing{
 public sealed partial class Driver{
  public static (Vector3 mark,float expires,bool tracking,int visits) Probe(EFT.BotOwner o){
   var s=plans[o.Pointer];return(s.mark,s.expires,s.tracking,s.count);
  }
 }
}
namespace UmaSpacing{
 public sealed partial class Driver{
  public static bool VerifyPath(Vector3 p,bool exploration)=>Ground(default,p,out _,10,exploration);
  public static bool IsPinned(EFT.BotOwner b,float t)=>plans[b.Pointer].hunt.pressureUntil>t;
  public static bool IsStuck(EFT.BotOwner b)=>plans[b.Pointer].hunt.stalls>0;
  public static bool FindArea(EFT.Player actor,out Vector3 chosen){
   var u=new Unit{owner=actor.AIData.BotOwner,bot=actor,id="Manhattan Cafe",pos=actor.Position};
   return Hotspot(u,new Step(),new(){u},1,out chosen);
  }
 }
}
namespace UmaSpacing{
 public sealed partial class Driver{
  public static void CheckPace(EFT.Player actor,float t,float distance,bool busy=false,bool heard=false){
   var bot=actor.AIData.BotOwner;var s=plans[bot.Pointer];
   s.goal=new Vector3(distance,0,0);s.moving=true;s.hold=0;s.hunt.avoidUntil=0;
   s.expires=heard?t+10:0;s.mark=new Vector3(30,0,0);
   RunPace(new Unit{owner=bot,bot=actor,id=actor.Profile.Info.Nickname,pos=actor.Position},s,t,busy);
  }
 }
}
