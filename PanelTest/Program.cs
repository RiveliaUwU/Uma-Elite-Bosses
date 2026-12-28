using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
namespace UmaSpacing {
 class Plugin {public static void Note(string s)=>Console.WriteLine(s);}
 class FakeInput:IInputSystem {public UnityEngine.KeyCode Press=UnityEngine.KeyCode.F8;public bool GetKeyDown(UnityEngine.KeyCode key)=>key==Press;}
 class Window {public bool DisplayingWindow{get;set;}}
 class Test{
  static void Main(){
   Directory.SetCurrentDirectory(Directory.CreateTempSubdirectory().FullName);
   var file="SPT_Runtime/user/mods/UmaBotAPI/config.json";
   Directory.CreateDirectory(Path.GetDirectoryName(file));
   File.WriteAllText(file,"{\"spawnChancePercent\": 41}");
   var cfg=new ConfigFile();SpawnMenu.Bind(cfg);
   var slider=(ConfigEntry<int>)cfg.Last;
   var range=(AcceptableValueRange<int>)cfg.Description.Range;
   if(range.Min!=0||range.Max!=100||slider.Value!=41)throw new Exception("Bind");
   for(int i=0;i<=100;i++){
    slider.Value=i;var c=new SpawnFile(file);c.Load();
    if(c.Value!=i)throw new Exception("Save");
   }
   var keyboard=new FakeInput{Press=UnityEngine.KeyCode.F2};
   UnityInput.Current=keyboard;
   SpawnMenu.Tick(0);
   if(!SpawnMenu.visible)throw new Exception("F2 open");
   var driver=new Driver();
   UnityEngine.Event.current.type=UnityEngine.EventType.Repaint;
   void Click(string name){UnityEngine.GUI.Click=name;driver.OnGUI();}
   UnityEngine.GUI.Drag=34;Click(null);UnityEngine.GUI.Drag=null;
   Click("+1");Click("-10");
   if(slider.Value!=100)throw new Exception("early save");
   Click("Enregistrer / Save");
   var verify=new SpawnFile(file);verify.Load();
   if(slider.Value!=25||verify.Value!=25)throw new Exception("F2 save");
   Click("80 %");SpawnMenu.Tick(1);
   if(SpawnMenu.visible||slider.Value!=25)throw new Exception("F2 cancel");
   SpawnMenu.Tick(2);Click("80 %");Click("Enregistrer / Save");Click("Fermer");
   if(SpawnMenu.visible||slider.Value!=80)throw new Exception("reset");
   Console.WriteLine("F2 standalone OK");
   var window=new Window();
   IL2CPPChainloader.Instance.Plugins.Add("com.bepis.bepinex.configurationmanager",new PluginInfo{Instance=window});
   UnityInput.Current=new FakeInput();SpawnMenu.Tick(3);
   if(!window.DisplayingWindow)throw new Exception("F8 open");
   File.WriteAllText(file,"{\"spawnChancePercent\": 23}");
   File.SetLastWriteTimeUtc(file,DateTime.UtcNow.AddSeconds(5));SpawnMenu.Tick(6);
   if(window.DisplayingWindow||slider.Value!=23)throw new Exception("F8 close / sync");
   File.WriteAllText(file,"{");slider.Value=5;
   if(slider.Value!=23||File.ReadAllText(file)!="{")throw new Exception("invalid config");
   Console.WriteLine("Menu simulation OK");
  }
 }
}
