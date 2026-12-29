using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Config;
namespace UmaCards;
public sealed record Boosters {
 public int CardsPerPack {get;init;}=3;
 public int[][] RarityPercent {get;init;}=[[85,13,2],[50,35,15],[10,38,52]];
 public int BossChance {get;init;}=60;
 public int GuardChance {get;init;}=15;
 public int[] BossLevels {get;init;}=[35,45,20];
 public int[] GuardLevels {get;init;}=[75,22,3];
 public bool WelcomePacks {get;init;}=true;
 public static string Id(int level)=>Cards.Key(80001+level);
 public Boosters Check(){
  static bool Row(int[]? row)=>row is {Length:3}&&row.All(v=>v>=0&&v<=100)&&row.Sum()==100;
  if(CardsPerPack is <1 or >10||BossChance is <0 or >100||GuardChance is <0 or >100||
     !Row(BossLevels)||!Row(GuardLevels)||RarityPercent is not {Length:3}||!RarityPercent.All(Row))
     throw new ArgumentException("Expected 3 percentages adding to 100 for each row and 1-10 cards.");
  return this;
 }
 public RewardDetails Rewards(int level){
  var pool=new Dictionary<MongoId,double>();
  for(int r=0;r<3;r++){
   var ids=Cards.Pools[r];int percent=RarityPercent[level][r];
   // Equal total probability per configured tier regardless of the number of cards.
   if(percent>0)foreach(var id in ids)pool.Add(id,percent*69030d/ids.Length);
  }
  return new RewardDetails{Type="uma_booster",RewardCount=CardsPerPack,RewardTplPool=pool,
   FoundInRaid=false,GuaranteedItems=[],RewardGroups=[],RewardTypePool=[]};
 }
 public IEnumerable<MongoId> Drop(bool boss,Random random){
  if(random.Next(100)>=(boss?BossChance:GuardChance))yield break;
  var levels=boss?BossLevels:GuardLevels;
  int pick=random.Next(100);
  yield return new MongoId(Id(pick<levels[0]?0:pick<levels[0]+levels[1]?1:2));
 }
}
