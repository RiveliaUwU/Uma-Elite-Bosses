using UnityEngine;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
namespace UmaSpacing {
internal sealed class SpawnFile {
 readonly string path;
 string original;
 Match number;
 public int Value;
 public SpawnFile(string file){path=file;}
 public void Load(){
  original=File.ReadAllText(path);
  number=Regex.Match(original,@"^\s*\{\s*""spawnChancePercent""\s*:\s*(-?\d+)\s*\}\s*$",RegexOptions.IgnoreCase);
  if(!number.Success)throw new FormatException("Unexpected UMA config");
  Value=Math.Max(0,Math.Min(100,int.Parse(number.Groups[1].Value)));
 }
 public void Save(){
  if(Value<0||Value>100)throw new ArgumentOutOfRangeException();
  var g=number.Groups[1];
  string updated=original.Remove(g.Index,g.Length).Insert(g.Index,Value.ToString());
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllText(tmp,updated);
   if(File.ReadAllText(path)!=original)throw new IOException("Config changed");
   File.Replace(tmp,path,null);
   Load();
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
internal static class SpawnMenu {
 static ConfigEntry<int> chance;
 static SpawnFile disk;
 static string path;
 static bool syncing,disableKey;
 static float next;
 static DateTime last;
 static int saved;
 public static void Bind(ConfigFile cfg){
  var root=Type.GetType("BepInEx.Paths, BepInEx.Core")?.GetProperty("GameRootPath")?.GetValue(null) as string??Environment.CurrentDirectory;
  path=Path.Combine(root,"SPT_Runtime/user/mods/UmaBotAPI/config.json");
  disk=new SpawnFile(path);
  chance=cfg.Bind<int>("Boss UMA","Spawn chance (%)",80,new ConfigDescription(
   "Taux du groupe UMA au prochain raid local. 0 désactive le groupe. / UMA squad chance for the next local raid. 0 disables it.",
   new AcceptableValueRange<int>(0,100)));
  saved=chance.Value;
  try{ReadDisk();}catch(Exception e){Plugin.Note("[UMA] Check local config.json "+e.Message);}
  chance.SettingChanged+=Changed;
  Plugin.Note("[UMA] F3 standalone or F12 / Uma Elite Bosses / Spawn chance (%)");
 }
 static void SetDisplay(int value){
  syncing=true;
  try{chance.Value=value;}finally{syncing=false;}
 }
 static void ReadDisk(){
  var stamp=File.GetLastWriteTimeUtc(path);
  disk.Load();saved=disk.Value;last=stamp;
  if(chance.Value!=saved)SetDisplay(saved);
 }
 static void Changed(object sender,EventArgs args){
  if(syncing)return;
  try{
   int n=Math.Max(0,Math.Min(100,chance.Value));
   disk.Load();disk.Value=n;disk.Save();saved=n;last=File.GetLastWriteTimeUtc(path);
   if(chance.Value!=n)SetDisplay(n);
  }catch(Exception e){
   Plugin.Note("[UMA] Cannot save local spawn chance "+e.Message);
   try{ReadDisk();}catch{SetDisplay(saved);}
  }
 }
 public static void Tick(float now){
  try{if(UnityInput.Current!=null&&UnityInput.Current.GetKeyDown((KeyCode)284)) TogglePanel();}catch(Exception e){if(!inputWarning){Plugin.Note("[UMA F3] "+e.Message);inputWarning=true;}}
  if(!disableKey){
   try{Shortcut();}catch(Exception e){disableKey=true;Plugin.Note("[UMA] F8 unavailable, use F12. "+e.Message);}
  }
  if(chance==null||now<next)return;
  next=now+2f;
  try{if(File.GetLastWriteTimeUtc(path)!=last)ReadDisk();}catch(IOException){}catch(UnauthorizedAccessException){}catch(FormatException){}catch(OverflowException){}
 }
 internal static bool visible;
 static bool inputWarning;
 static int draft,start;
 static string message;
 static void TogglePanel(){
  if(visible){visible=false;return;}
  if(chance==null)return;
  try{ReadDisk();message="Prochain raid local / Next local raid";}
  catch(Exception){message="Vérifie config.json / Check config.json";}
  start=draft=chance.Value;visible=true;
 }
 static GUIStyle Style(GUISkin skin,string name){
  var t=typeof(GUISkin);
  var p=t.GetProperty(name);
  if(p!=null&&p.CanRead)return (GUIStyle)p.GetValue(skin);
  string field="m_"+char.ToUpperInvariant(name[0])+name.Substring(1);
  return (GUIStyle)t.GetProperty(field)?.GetValue(skin)??(GUIStyle)t.GetField(field)?.GetValue(skin);
 }
 static bool Btn(GUIStyle style,float x,float y,float width,string text){
  return GUI.Button(new Rect(x,y,width,34),new GUIContent(text),style);
 }
 static void Adjust(int value){
  draft=Math.Max(0,Math.Min(100,value));
  message="Valide avec Enregistrer / Save";
 }
 internal static void Draw(){
  var skin=GUI.skin;
  var button=Style(skin,"button")??skin.toggle;
  var box=Style(skin,"box")??button;
  if(Event.current.type==EventType.Repaint){
   box.Draw(new Rect(30,80,386,255),new GUIContent("UMA ELITE BOSSES     /     F3"),false,false,false,false);
   box.Draw(new Rect(48,118,350,32),new GUIContent("Apparition / Spawn chance     "+draft+" %"),false,false,false,false);
   box.Draw(new Rect(48,290,350,30),new GUIContent(message),false,false,false,false);
  }
  var thumb=Style(skin,"horizontalSliderThumb");
  if(thumb!=null){
   int n=(int)Math.Round(GUI.HorizontalSlider(new Rect(54,158,338,22),draft,0,100,skin.horizontalSlider,thumb));
   if(n!=draft)Adjust(n);
  }
  if(Btn(button,48,190,80,"-10"))Adjust(draft-10);
  if(Btn(button,138,190,80,"-1"))Adjust(draft-1);
  if(Btn(button,228,190,80,"+1"))Adjust(draft+1);
  if(Btn(button,318,190,80,"+10"))Adjust(draft+10);
  if(Btn(button,48,242,80,"80 %"))Adjust(80);
  if(Btn(button,138,242,166,"Enregistrer / Save")){
   try{
    ReadDisk();
    if(start!=saved){
     start=draft=saved;message="Taux modifié ailleurs / Reloaded";return;
    }
    chance.Value=draft;
    if(saved==draft){start=saved;message="Enregistré / Saved   "+saved+" %";}
    else message="Échec / Save failed";
   }catch(Exception e){message="Échec / Check config.json";Plugin.Note("[UMA F3] "+e.Message);}
  }
  if(Btn(button,314,242,84,"Fermer"))visible=false;
 }
 static void Shortcut(){
  if(UnityInput.Current==null||!UnityInput.Current.GetKeyDown(UnityEngine.KeyCode.F8))return;
  if(!IL2CPPChainloader.Instance.Plugins.TryGetValue("com.bepis.bepinex.configurationmanager",out var info))return;
  var manager=info.Instance;
  var display=manager.GetType().GetProperty("DisplayingWindow",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
  display.SetValue(manager,!(bool)display.GetValue(manager));
 }
}
}
namespace UmaSpacing {
public sealed partial class Driver {
 public void OnGUI(){
  if(!SpawnMenu.visible)return;
  try{SpawnMenu.Draw();}
  catch(Exception e){SpawnMenu.visible=false;Plugin.Note("[UMA F3] "+e);}
 }
}
}
