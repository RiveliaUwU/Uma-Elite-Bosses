[assembly:System.Reflection.AssemblyVersion("6.0.0.0")]
namespace BepInEx {
 public interface IInputSystem {bool GetKeyDown(UnityEngine.KeyCode key);}
 public static class UnityInput {public static IInputSystem Current{get;set;}}
 namespace Unity.IL2CPP {
  public abstract class BasePlugin {
   public BepInEx.Configuration.ConfigFile Config {get;}=new BepInEx.Configuration.ConfigFile();
   public abstract void Load();
  }
  public class IL2CPPChainloader:BepInEx.Bootstrap.BaseChainloader<BasePlugin>{public static IL2CPPChainloader Instance{get;}=new IL2CPPChainloader();}
 }
}
