using HarmonyLib;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Services.Bot;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Generators.Loot;
using System.Text.Json;
namespace UmaCards;
public record Options(int BossChance=100,int GuardChance=35,int BossCards=2,int GuardCards=1,
 int[]? BossWeights=null,int[]? GuardWeights=null,int[]? Rewards=null,bool StarterAlbum=true,int BossSignatureChance=25,int GuardSignatureChance=10){
 public Options Check(){
  var o=this with {BossWeights=BossWeights??[50,35,15],GuardWeights=GuardWeights??[78,20,2],Rewards=Rewards??[500000,1000000,2500000,5000000]};
  if(new[]{BossChance,GuardChance,BossSignatureChance,GuardSignatureChance}.Any(n=>n<0||n>100)||new[]{BossCards,GuardCards}.Any(n=>n<0||n>10)
   ||new[]{o.BossWeights,o.GuardWeights}.Any(w=>w.Length!=3||w.Any(n=>n<0||n>10000)||w.Sum()==0)
   ||o.Rewards.Length!=4||o.Rewards.Any(n=>n<0||n>10000000))throw new ArgumentException("Invalid chances/counts, weights or rewards");
  return o;
 }
}
[Injectable(InjectionType=InjectionType.Singleton,TypePriority=OnLoadOrder.TraderRegistration+25)]
public class Cards(TemplateTable t,LocaleTable locales,BotInventoryContainerService bags,SaveServer saves,ProfileHelper profiles,MailSendService mail,SPTarkov.Server.Core.Models.Spt.Config.InventoryConfig inventoryConfig):IOnLoad {
 public const string Album="75a11aca0000000000000000";
 public static string Key(int n)=>Album[..19]+n.ToString("D5");
 public static readonly string[] Labels=["R","SR","SSR","279/279"];
 public static readonly MongoId[][] Pools=Enumerable.Range(1,3).Select(i=>Deck.Numbers.Where(n=>n/10000==i).Select(n=>new MongoId(Key(n))).ToArray()).ToArray();
 static Cards? active;
 Boosters packs=new();
 Options cfg=new Options().Check();
 public Task OnLoadAsync(CancellationToken cancellationToken){
  var file=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Cards).Assembly.Location)!,"cards.json");
  try{
   if(File.Exists(file))cfg=JsonSerializer.Deserialize<Options>(File.ReadAllText(file),new JsonSerializerOptions{UnmappedMemberHandling=System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow})!.Check();
   else File.WriteAllText(file,JsonSerializer.Serialize(cfg,new JsonSerializerOptions{WriteIndented=true}));
  }catch(Exception e){Console.WriteLine("[UmaCards] cards.json: "+e.Message+" Using defaults.");}
  var boosterFile=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(file)!,"boosters.json");
  try{
   if(File.Exists(boosterFile))packs=JsonSerializer.Deserialize<Boosters>(File.ReadAllText(boosterFile),new JsonSerializerOptions{UnmappedMemberHandling=System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow})!.Check();
   else File.WriteAllText(boosterFile,JsonSerializer.Serialize(packs,new JsonSerializerOptions{WriteIndented=true}));
  }catch(Exception e){Console.WriteLine("[UmaCards] boosters.json: "+e.Message+" Using defaults.");}
  Register();
  active=this;
  var h=new Harmony("rivalia.umacards");
  h.Patch(AccessTools.Method(typeof(BotLootGenerator),"GenerateLoot"),postfix:new HarmonyMethod(typeof(Cards),nameof(Loot)));
  h.Patch(AccessTools.Method(typeof(GameController),"GameStart"),postfix:new HarmonyMethod(typeof(Cards),nameof(Start)));
  Console.WriteLine("[UmaCards] 279 cards + album + 3 boosters registered. Boss "+cfg.BossChance+"%, guard "+cfg.GuardChance+"%.");
  return Task.CompletedTask;
 }
 public void Register(){
  var diary=t.Items[ItemTpl.BARTER_SLIM_DIARY];
  var doc=t.Items[ItemTpl.CONTAINER_DOCUMENT_CASE];
  var art=t.Items[ItemTpl.KEYCARD_TERRAGROUP_LABS_ACCESS].Properties!.Prefab;
  var all=Pools.SelectMany(x=>x).ToHashSet();
  if(all.Count!=279||all.Append(new MongoId(Album)).Any(t.Items.ContainsKey))throw new InvalidOperationException("UMA card ID conflict");
  var grid=doc.Properties!.Grids!.First();
  var names=new Dictionary<string,(string title,string tag,string fr,string en)>();
  void Add(TemplateItem src,string id,string title,string tag,string fr,string en,int price,TemplateItemProperties props){
   var entry=t.Handbook.Items.First(x=>x.Id.Equals(src.Id));
   t.Items.Add(id,src with {Id=id,Name=title,Properties=props with{Name=title,ShortName=tag,Description=en,ExaminedByDefault=true,CanSellOnRagfair=false,CanRequireOnRagfair=false}});
   t.Handbook.Items.Add(entry with {Id=id,Price=price});t.Prices[id]=price;
   names[id]=(title,tag,fr,en);
  }
  foreach(int n in Deck.Numbers){
   int r=n/10000-1;
   var (character,title)=CardNames.Entries[n];
   Add(diary,Key(n),$"{character} {title} • {Labels[r]}",character,
    $"Carte de soutien UMA {Labels[r]} n° {n}. Range-la dans l’album ou la réserve.",
    $"UMA {Labels[r]} support card #{n}. Keep in your stash or album to complete the set.",new[]{4500,14000,45000}[r],
    diary.Properties! with{Prefab=art,Width=1,Height=1,Weight=.005,StackMaxSize=1,BackgroundColor=new[]{"blue","violet","yellow"}[r]});
  }
  Add(doc,Album,"UMA Album • 279","UMA","Album réservé aux 279 cartes UMA.","Holds up to 279 UMA support cards.",150000,
   doc.Properties with{Width=2,Height=3,Weight=.35,Grids=[grid with{Id=Key(99999),Parent=Album,Properties=grid.Properties! with{CellsH=9,CellsV=31,Filters=[new GridFilter{Filter=all,ExcludedFilter=[]}]}}]});
  MongoId[] crates=[ItemTpl.ARENACONTAINER_ARENA_JUNKCRATE_GREEN_OPEN,ItemTpl.ARENACONTAINER_ARENA_JUNKCRATE_BLUE_OPEN,ItemTpl.ARENACONTAINER_ARENA_JUNKCRATE_VIOLET_OPEN];
  for(int i=0;i<3;i++){
   var src=t.Items[crates[i]];
   string id=Boosters.Id(i);
   var rates=packs.RarityPercent[i];
   string odds=$"R {rates[0]}% • SR {rates[1]}% • SSR {rates[2]}%";
   Add(src,id,$"UMA Booster {i+1}",$"UMA B{i+1}",
     $"Ouvrir pour obtenir {packs.CardsPerPack} cartes. Par carte — "+odds,
     $"Open for {packs.CardsPerPack} cards. Per card — "+odds,new[]{20000,45000,90000}[i],
     src.Properties! with{Width=1,Height=1,Weight=.025,StackMaxSize=1,BackgroundColor=new[]{"blue","violet","yellow"}[i]});
   inventoryConfig.RandomLootContainers.Add(id,packs.Rewards(i));
  }
  foreach(var (lang,loc) in locales.Global)loc.AddTransformer(data=>{
   if(data!=null)foreach(var (id,x) in names){data[id+" Name"]=x.title;data[id+" ShortName"]=x.tag;data[id+" Description"]=lang=="fr"?x.fr:x.en;}
   return data;
  });
 }
 public static bool? Role(Appearance? a){
  if(a?.Head?.Count!=1||a.Body?.Count!=1||!Deck.Bots.TryGetValue(a.Head.Keys.First().ToString(),out var p)||!a.Body.ContainsKey(p.body))return null;
  return p.boss||a.Head.First().Key.ToString()=="0875e2157bb9c70ce7d53c4d"&&a.Head.First().Value==2;
 }
 static Item New(MongoId tpl,int count=1,bool raid=false)=>new(){Id=new MongoId(),Template=tpl,Upd=new(){StackObjectsCount=count,SpawnedInSession=raid}};
 public static IEnumerable<MongoId> Roll(Options o,bool boss,Random rand){
  if(rand.Next(100)>=(boss?o.BossChance:o.GuardChance))yield break;
  var weights=(boss?o.BossWeights:o.GuardWeights)!;
  for(int i=0;i<(boss?o.BossCards:o.GuardCards);i++){
   int k=rand.Next(weights.Sum()),r=0;
   while(k>=weights[r])k-=weights[r++];
   yield return Pools[r][rand.Next(Pools[r].Length)];
  }
 }
 static void Loot(MongoId __0,BotType __2,BotBaseInventory __4){
  try{if(active!=null&&Role(__2.BotAppearance) is bool boss)active.Drop(__0,__4,boss,__2.BotAppearance!.Head!.Keys.First().ToString());}
  catch(Exception e){Console.WriteLine("[UmaCards] loot skipped "+e.Message);}
 }
 public static readonly Dictionary<string,int> Signatures=new(){
  ["7500ed2c69f5b2cbabcde9f7"]=30146, // Oguri Cap
  ["cbd7ab41438eab595ceb18af"]=30009, // Tamamo Cross
  ["173839ae0fa3251d33482fac"]=30101, // Agnes Tachyon
  ["ecf19b0014e40f3e6a608097"]=20032, // Inari One
  ["682d9af2bf78e98dc216fa55"]=30090, // Symboli Rudolf
  ["0875e2157bb9c70ce7d53c4d"]=30004, // Gold Ship
  ["3a0ebb58e92ce2da44e392a6"]=80005, // Stay Gold
  ["b67fe0de3d494f9b33cd8944"]=20003, // Hishi Amazon
  ["1fc3c98d23fcac2a6dc8754f"]=30047, // Daiwa Scarlet
  ["edc9e8ca9b3fa4df1ad04729"]=20054, // T.M. Opera O
  ["0929b08a16d5320e318e4f0f"]=30003, // Tokai Teio
  ["ec4c4f79fcef1fe876e90450"]=30069, // Narita Brian
 };
 public static Item? Bonus(string head,bool boss,Options cfg,Random rand){
  if(!Signatures.TryGetValue(head,out int n)||rand.Next(100)>=(boss?cfg.BossSignatureChance:cfg.GuardSignatureChance))return null;
  return New(Key(n),n==80005?15:1,true);
 }
 void Drop(MongoId bot,BotBaseInventory inv,bool boss,string head){
  foreach(var tpl in Roll(cfg,boss,Random.Shared).Concat(packs.Drop(boss,Random.Shared))){
   Insert(New(tpl,1,true));
  }
  if(Bonus(head,boss,cfg,Random.Shared) is Item bonus)Insert(bonus);
  void Insert(Item card){
   foreach(var slot in new[]{EquipmentSlots.Pockets,EquipmentSlots.TacticalVest,EquipmentSlots.Backpack})
    if(bags.TryAddItemToBotContainer(bot,slot,[card],inv,1,1)==ItemAddedResult.SUCCESS)break;
  }
 }
 static void Start(MongoId __1,ref Task __result)=>__result=After(__result,__1);
 static async Task After(Task task,MongoId id){
  await task;
  try{active?.Grant(id);}catch(Exception e){Console.WriteLine("[UmaCards] mail deferred "+e.Message);}
 }
 public static bool[] Sets(BotBaseInventory inventory){
  var map=inventory.Items!.ToLookup(x=>x.ParentId);
  var seen=new HashSet<MongoId>();var owned=new HashSet<MongoId>();
  var queue=new Queue<MongoId>();queue.Enqueue(inventory.Stash!.Value);
  while(queue.TryDequeue(out var id))if(seen.Add(id))
   foreach(var item in map[id.ToString()]){owned.Add(item.Template);queue.Enqueue(item.Id);}
  var done=Pools.Select(p=>p.All(owned.Contains)).ToArray();return [..done,done.All(x=>x)];
 }
 readonly object sync=new();
 void Grant(MongoId id){
  lock(sync){
   var pmc=profiles.GetPmcProfile(id);
   if(pmc?.Inventory?.Stash==null||pmc.Id==null||pmc.Inventory.Items==null)return;
   var profile=saves.GetProfile(id);
   var flags=profile.ExtensionData??=new();
   void Send(string key,string msg,List<Item> items){
    var flag="umaCards_"+pmc.Id+"_"+key;
    if(flags.ContainsKey(flag))return;
    mail.SendSystemMessageToPlayer(id,msg,items,31536000,null);
    flags[flag]=true;
   }
   if(cfg.StarterAlbum&&!pmc.Inventory.Items.Any(i=>i.Template.Equals(new MongoId(Album))))
    Send("album","UMA • Album collector / Collector album (279)",[New(Album)]);
   if(packs.WelcomePacks)Send("boosters1","UMA • Un booster de chaque niveau / One pack of each level",
    Enumerable.Range(0,3).Select(i=>New(Boosters.Id(i))).ToList());
   var sets=Sets(pmc.Inventory);
   for(int i=0;i<4;i++)if(sets[i]&&cfg.Rewards![i]>0){
    List<Item> money=[];
    for(int left=cfg.Rewards[i];left>0;left-=500000)money.Add(New(ItemTpl.MONEY_ROUBLES,Math.Min(500000,left)));
    Send(i.ToString(),"UMA • Collection "+Labels[i]+" complète / complete!",money);
   }
  }
 }
}
