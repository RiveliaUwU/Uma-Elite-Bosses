using UnityEngine;
public class BotGlobalLookData:Stub{
 public bool LOOK_THROUGH_GRASS=true;
 public float MAX_VISION_GRASS_METERS=80,MAX_VISION_GRASS_METERS_OPT=90,LOOK_THROUGH_GRASS_DIST_METERS=30;
}
public class BotGlobalsGrenadeSettings:Stub{
 public bool CHEAT_START_GRENADE_PLACE=true,IGNORE_SMOKE_GRENADE=true,NO_RUN_FROM_AI_GRENADES=true,THROW_GRENADE_SUPPRESS;
}
public class BotGlobasHearingSettings:Stub{
 public float HEAR_DELAY_WHEN_PEACE,CHANCE_TO_HEAR_SIMPLE_SOUND_0_1=1;
}
public partial class Gear {
 public bool NoAmmoForReloadCached;public int BulletCount=20;
 public bool Using,Reloading,ThrowindNow,IsChangingWeapon,UsingNow;
 public float VisibleDist=180;
 public int Hour=12;
 public Gear Reload=>this;
 public Gear Grenades=>this;
 public Gear Calculate()=>this;
}
public class Zone{public Way[] PatrolWays;}
public class Way{public List<Point> Points=new();}
public class Point{public Vector3 Position;}
public class Door{
 public bool NearDoor,HaveDoorToOpen,Interacting,success;
 public int passes;
 public bool TryPassCurrentDoor(){passes++;return success;}
}
public class GrenadeWatch{public Threat GrenadeDangerPoint;}
public class Threat{
 public Vector3 DangerPoint;public bool active=true;
 public bool IsActive()=>active;
 public bool ShallRunAway()=>active;
 public bool IsCoverSafe(Vector3 p)=>true;
}
public class MockBody{
 public bool CanSprint=true,Exhausted;
 public float SprintAcceleration=1;public float SprintOverweight,StaminaCapacity=100,Current=100;
 public MockBody Stamina=>this;
}
public class BotMover{
 public bool NoSprint,Sprinting;
 public static readonly float MaxSprintSpeed=1;public float request=1;
 public void SetSprintSpeed(float value)=>request=value;
}
