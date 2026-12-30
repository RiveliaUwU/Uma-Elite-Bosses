public sealed class GPWave {
 public string BossName{get;set;}public string BossZone{get;set;}public string BossEscortType{get;set;}
 public string BossEscortAmount{get;set;}public string BossDifficult{get;set;}public string BossEscortDifficult{get;set;}
 public string TriggerName{get;set;}public string TriggerId{get;set;}
 public float Time{get;set;}public float BossChance{get;set;}
 public bool ForceSpawn{get;set;}public bool IgnoreMaxBots{get;set;}public bool ShallSpawn{get;set;}
 public int init;
 public void Init(){init++;}
}
public sealed class GPWaves(int count){
 readonly GPWave[] list=new GPWave[count];
 public int Length=>list.Length;
 public GPWave this[int index]{get=>list[index];set=>list[index]=value;}
}
