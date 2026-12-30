using EFT;
using UnityEngine;
using System.Runtime.CompilerServices;
public class BotGlobalPatrolSettings:Stub {
 public bool CAN_FIND_LOOT,USE_REAL_LOOTING,CAN_CHECK_MAGAZINE;
 public int CHANCE_TO_SHOOT_DEADBODY;
 public float DEAD_BODY_SEE_DIST;
}
public class BotReload {
 public BotOwner _owner;
 public int rounds;
 [MethodImpl(MethodImplOptions.NoInlining)] public void AddAmmoToPockets(string t,int n)=>rounds+=n;
 [MethodImpl(MethodImplOptions.NoInlining)] public void AddAmmoToMagazines()=>rounds++;
 [MethodImpl(MethodImplOptions.NoInlining)] public void AddAmmoToMag()=>rounds++;
 public void ReloadMagazine(int n)=>rounds+=n;
}
public class BodyLoot{public bool UnlootableCorpseOnDeath;public EFT.InventoryLogic.Item Item=new EFT.InventoryLogic.InventoryEquipment();}
public class DeadBody:Stub {
 public Player Player=new(){Corpse=new()};
 public bool IsFound=true,IsOnNavMesh=true,free=true;
 public bool IsFreeFor(BotOwner o)=>free;
 public Vector3 Position;
}
public class BodyWork {
 public DeadBody _activeBody;
 public bool _lookInProgress,ShallLeave;
 public int checks,starts,cancels;
 public List<DeadBody> _bodies=new();
 public void CheckBodies()=>checks++;
 public void StartLook(DeadBody d){_activeBody=d;starts++;}
 public void CancelLootingProcessIfNeeded()=>cancels++;
 public void LeaveBody()=>_activeBody=null;
}
