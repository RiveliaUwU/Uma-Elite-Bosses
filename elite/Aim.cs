namespace UmaSpacing;
public sealed partial class Driver {
 static void TuneAim(BotSettingsComponents cfg,BotGlobalShootData fire,string name,bool leader){
  var (t,d,c,r)=(name=="Gold Ship"&&!leader?"Gold Ship guard":name) switch{
   "Orfevre"=>(0.27f,0.4f,0.31f,0.25f),
   "Oguri Cap"=>(0.29f,0.42f,0.33f,0.28f),
   "Tamamo Cross"=>(0.26f,0.46f,0.3f,0.32f),
   "Inari One"=>(0.21f,0.56f,0.21f,0.33f),
   "Rice Shower"=>(0.22f,0.48f,0.23f,0.36f),
   "Hishi Amazon"=>(0.24f,0.51f,0.26f,0.3f),
   "Tokai Teio"=>(0.25f,0.49f,0.28f,0.34f),
   "Manhattan Cafe"=>(0.36f,0.2f,0.53f,0.44f),
   "Stay Gold"=>(0.35f,0.22f,0.52f,0.45f),
   "Narita Brian"=>(0.33f,0.25f,0.47f,0.41f),
   "Agnes Tachyon"=>(0.3f,0.3f,0.39f,0.39f),
   "Symboli Rudolf"=>(0.32f,0.33f,0.38f,0.35f),
   "Gold Ship"=>(0.3f,0.38f,0.37f,0.31f),
   "Gold Ship guard"=>(0.31f,0.41f,0.38f,0.34f),
   "T.M. Opera O"=>(0.31f,0.37f,0.36f,0.24f),
   "Sakura Chiyono O"=>(0.27f,0.43f,0.32f,0.32f),
   "Daiwa Scarlet"=>(0.28f,0.44f,0.34f,0.33f),
   _=>(.30f,.4f,.35f,.34f)};
  if(cfg.Core is {} baseCore){
   var core=baseCore.MemberwiseClone().Cast<BotCoreSettings>();
   if(core.Pointer!=baseCore.Pointer){
    core.ScatteringPerMeter=.045f*d;
    core.ScatteringClosePerMeter=.12f*c;
    cfg.Core=core;
   }
  }
  if(cfg.Aiming is {} baseAiming){
   var aiming=baseAiming.MemberwiseClone().Cast<BotGlobalAimingSettings>();
   if(aiming.Pointer!=baseAiming.Pointer){
    aiming.MAX_AIM_TIME=t;
    aiming.FIRST_CONTACT_ADD_SEC=.025f;
    aiming.FIRST_CONTACT_ADD_CHANCE_100=10;
    aiming.NEXT_SHOT_MISS_CHANCE_100=1;
    aiming.BASE_SHIEF=.05f*d;
    aiming.SCATTERING_DIST_MODIF=.24f+.25f*d;
    aiming.SCATTERING_DIST_MODIF_CLOSE=.20f+.3f*c;
    cfg.Aiming=aiming;
   }
  }
  if(cfg.Scattering is {} baseScattering){
   var scattering=baseScattering.MemberwiseClone().Cast<BotGlobalsScatteringSettings>();
   if(scattering.Pointer!=baseScattering.Pointer){
    scattering.MinScatter=.03f*d;
    scattering.WorkingScatter=.15f*d;
    scattering.MaxScatter=.4f*d;
    scattering.FromShot=.001f*r;
    scattering.RecoilYCoef=.0005f*r;
    scattering.AMPLITUDE_FACTOR=.25f*d;
    cfg.Scattering=scattering;
   }
  }
    fire.AUTOMATIC_FIRE_SCATTERING_COEF=.30f+.5f*r;
    fire.HORIZONT_RECOIL_COEF=.1f*r;
    fire.RECOIL_PER_METER=.02f*r;
    fire.MAX_RECOIL_PER_METER=.1f*r;
    fire.RECOIL_TIME_NORMALIZE=.32f+.3f*r;
 }
}
