[assembly:System.Reflection.AssemblyVersion("6.0.0.0")]
namespace BepInEx {public class BepInPlugin:System.Attribute { public BepInPlugin(string id,string name,string ver){} }}
namespace BepInEx {
 public class PluginInfo {public object Instance {get;set;}}
 namespace Bootstrap {public class BaseChainloader<T>{public System.Collections.Generic.Dictionary<string,PluginInfo> Plugins {get;}=new System.Collections.Generic.Dictionary<string,PluginInfo>();}}
 namespace Configuration {
  public class AcceptableValueBase {}
  public class AcceptableValueRange<T>:AcceptableValueBase {public T Min,Max;public AcceptableValueRange(T min,T max){Min=min;Max=max;}}
  public class ConfigDescription {public AcceptableValueBase Range;public ConfigDescription(string text,AcceptableValueBase range,params object[] tags){Range=range;}}
  public class ConfigEntry<T>{
   public event System.EventHandler SettingChanged;
   T valueField;
   public T Value {get{return valueField;}set{if(object.Equals(valueField,value))return;valueField=value;SettingChanged?.Invoke(this,System.EventArgs.Empty);}}
  }
  public class ConfigFile {
   public object Last; public ConfigDescription Description;
   public ConfigEntry<T> Bind<T>(string section,string key,T defaultValue,ConfigDescription description){
    Description=description;var entry=new ConfigEntry<T>{Value=defaultValue};Last=entry;return entry;
   }
  }
 }
}
