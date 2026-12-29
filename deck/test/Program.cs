using SPTarkov.Server.Core.Models.Eft.Trade;
using SPTarkov.Server.Core.Helpers.Items;
using HarmonyLib;
using SPTarkov.Server.Core.Services.Bot;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Generators.Loot;
using System.Runtime.CompilerServices;
using UmaCards;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using System.Text.Json;
void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("OK "+msg);}
var t=Activator.CreateInstance<TemplateTable>();
foreach(string name in new[]{"Items","Prices","Handbook"}){
 var p=typeof(TemplateTable).GetProperty(name)!;p.SetValue(t,Activator.CreateInstance(p.PropertyType));
}
typeof(HandbookBase).GetProperty("Items")!.SetValue(t.Handbook,new List<HandbookItem>());
var l=new LocaleTable{Global=new(){["fr"]=new(()=>new(),false),["en"]=new(()=>new(),false)},Menu=[],Languages=[]};
foreach(var id in new[]{ItemTpl.BARTER_SLIM_DIARY,ItemTpl.CONTAINER_DOCUMENT_CASE,ItemTpl.KEYCARD_TERRAGROUP_LABS_ACCESS,ItemTpl.ARENACONTAINER_ARENA_JUNKCRATE_GREEN_OPEN,ItemTpl.ARENACONTAINER_ARENA_JUNKCRATE_BLUE_OPEN,ItemTpl.ARENACONTAINER_ARENA_JUNKCRATE_VIOLET_OPEN}){
 t.Items[id]=new(){Id=id,Properties=new(){Grids=[new Grid{Name="main",Properties=new(){CellsH=4,CellsV=4}}]}};
 t.Handbook.Items.Add(new(){Id=id,Price=100});
}
T Empty<T>()=>(T)RuntimeHelpers.GetUninitializedObject(typeof(T));
var config=new SPTarkov.Server.Core.Models.Spt.Config.InventoryConfig{RandomLootContainers=[],CustomMoneyTpls=null!,DeprioritisedMoneyContainers=null!,SealedAirdropContainer=null!,SkillGainMultipliers=null!};
var c=new Cards(t,l,Empty<BotInventoryContainerService>(),Empty<SaveServer>(),Empty<ProfileHelper>(),Empty<MailSendService>(),config);
await c.OnLoadAsync(default);
Check(t.Items.Count==289&&t.Handbook.Items.Count==289&&t.Prices.Count==283,"templates, handbook and prices");
Check(l.Global.Values.All(x=>x.Value!.Count==849),"locales");
Check(CardNames.Entries.Keys.ToHashSet().SetEquals(Deck.Numbers),"279 names match all card IDs");
foreach(var (lang,loc) in l.Global){
 var labels=new HashSet<string>();
 foreach(var n in Deck.Numbers){
  var key=Cards.Key(n);var (who,title)=CardNames.Entries[n];
  var full=loc.Value![key+" Name"];
  if(!labels.Add(full)||full!=$"{who} {title} • {Cards.Labels[n/10000-1]}"||
    loc.Value[key+" ShortName"]!=who||!loc.Value[key+" Description"].Contains(n.ToString())||
    t.Items[key].Properties!.Name!=full)throw new Exception(key);
 }
 Check(labels.Count==279&&loc.Value![Cards.Key(30012)+" Name"]=="Winning Ticket [BNWinner!] • SSR",lang+" full names, short names and ID in description");
}
var g=t.Items[Cards.Album].Properties!.Grids!.Single().Properties!;
Check(g.CellsH*g.CellsV==279&&g.Filters!.Single().Filter!.SetEquals(Cards.Pools.SelectMany(x=>x))&&t.Items[ItemTpl.CONTAINER_DOCUMENT_CASE].Properties!.Grids!.Single().Properties!.CellsH==4,"album whitelist and original grid");
Check(Cards.Pools.Select(x=>x.Length).SequenceEqual(new[]{90,59,130}),"rarities");
Check(Deck.Bots.All(p=>Cards.Role(new Appearance{Head=new(){[p.Key]=1},Body=new(){[p.Value.body]=1}})==p.Value.boss)&&Cards.Role(new Appearance())==null,"12 UMA characters and unrelated bot");
var rand=new Random(42);
var o=new UmaCards.Options(BossWeights:[0,0,1],GuardChance:0).Check();
Check(Cards.Roll(o,true,rand).All(x=>Cards.Pools[2].Contains(x))&&!Cards.Roll(o,false,rand).Any(),"config 100% SSR and 0% guards");
var a=new UmaCards.Options().Check();
var sample=Enumerable.Range(0,10000).SelectMany(x=>Cards.Roll(a,true,rand)).ToArray();
Check(sample.Length==20000&&sample.Distinct().Count()==279,"20,000 simulated drops, 279 distinct");
var inv=new BotBaseInventory{Stash=new MongoId(),Items=[]};
var album=new Item{Id=new MongoId(),Template=Cards.Album,ParentId=inv.Stash.ToString()};
inv.Items.Add(album);
foreach(var id in Cards.Pools.SelectMany(x=>x))inv.Items.Add(new Item{Id=new MongoId(),Template=id,ParentId=album.Id.ToString()});
Check(Cards.Sets(inv).All(x=>x),"complete collection nested in stash");
inv.Items.Last().Template=inv.Items[1].Template;
Check(Cards.Sets(inv).SequenceEqual(new[]{true,true,false,false}),"duplicate does not count");
album.ParentId=new MongoId().ToString();
Check(!Cards.Sets(inv).Any(x=>x),"outside stash excluded");
var prof=Activator.CreateInstance<SptProfile>();prof.ExtensionData=new(){{"umaCards_test",true}};
var js=JsonSerializer.Serialize(prof);
Check(JsonSerializer.Deserialize<SptProfile>(js)!.ExtensionData!.ContainsKey("umaCards_test"),"profile reward flag JSON round trip");
var h=new Harmony("offline.test");
void Fake<T>(string name,string prefix)=>h.Patch(AccessTools.Method(typeof(T),name),prefix:new HarmonyMethod(typeof(Fakes),prefix));
Fake<BotLootGenerator>("GenerateLoot","Skip");
Fake<BotInventoryContainerService>("TryAddItemToBotContainer","Add");
Fake<GameController>("GameStart","Start");
Fake<ProfileHelper>("GetPmcProfile","Pmc");
Fake<SaveServer>("GetProfile","Profile");
Fake<MailSendService>("SendSystemMessageToPlayer","Mail");
Check(Cards.Signatures.Count==12&&Deck.Bots.Keys.All(Cards.Signatures.ContainsKey),"signature coverage");
var yes=new UmaCards.Options(BossSignatureChance:100,GuardSignatureChance:100).Check();
var no=new UmaCards.Options(BossSignatureChance:0,GuardSignatureChance:0).Check();
foreach(var (head,n) in Cards.Signatures){
 bool lead=Deck.Bots[head].boss;
 var prize=Cards.Bonus(head,lead,yes,Random.Shared)!;
 Check(prize.Template.ToString()==Cards.Key(n)&&prize.Upd!.StackObjectsCount==(n==80005?15:1)&&Cards.Bonus(head,lead,no,Random.Shared)==null,"bonus "+n);
}
string gold="0875e2157bb9c70ce7d53c4d";
foreach(int weight in new[]{1,2})Check(Cards.Role(new Appearance{Head=new(){[gold]=weight},Body=new(){[Deck.Bots[gold].body]=1}})==(weight==2),"Gold Ship role "+weight);
var b=Deck.Bots.First(x=>x.Value.boss);
var bot=Activator.CreateInstance<BotType>();bot.BotAppearance=new Appearance{Head=new(){[b.Key]=1},Body=new(){[b.Value.body]=1}};
var loot=new BotBaseInventory{Items=[]};
Empty<BotLootGenerator>().GenerateLoot(new MongoId(),new MongoId(),bot,null!,loot);
Check(loot.Items.Count is 2 or 3 or 4&&loot.Items.All(x=>x.Upd!.SpawnedInSession==true)&&loot.Items[0].Id!=loot.Items[1].Id,"loot hook with pockets full, simulated vest fallback");
var game=Empty<GameController>();var pid=new MongoId();
Fakes.pmc.Inventory=new BotBaseInventory{Stash=new MongoId(),Items=[]};
await game.GameStart("",pid,0);await game.GameStart("",pid,0);
Check(Fakes.sent.Count==2&&Fakes.sent[1].Select(x=>x.Template).ToHashSet().SetEquals(config.RandomLootContainers.Keys)&&Fakes.sent[0].Single().Template.ToString()==Cards.Album,"one album and three starter boosters per PMC on two logins");
album.ParentId=inv.Stash.ToString();inv.Items.Last().Template=Cards.Pools[2].Last();Fakes.pmc.Inventory=inv;
await game.GameStart("",pid,0);
Fakes.profile=JsonSerializer.Deserialize<SptProfile>(JsonSerializer.Serialize(Fakes.profile))!;
await game.GameStart("",pid,0);
Check(Fakes.sent.Count==6&&Fakes.sent.Skip(2).SelectMany(x=>x).Sum(x=>x.Upd!.StackObjectsCount)==9000000,"four reward mails once over two logins with JSON reload");
var weighted=new SPTarkov.Server.Core.Helpers.WeightedRandomHelper(null!,null!,new SPTarkov.Server.Core.Utils.RandomUtil(null!,null!));
Fake<PresetHelper>("HasPreset","Skip");
Fake<ItemHelper>("IsOfBaseclass","Skip");
Fake<ItemHelper>("GetItem","Lookup");
Fakes.templates=t;
var generator=new LootGenerator(null!,t,new SPTarkov.Server.Core.Utils.RandomUtil(null!,null!),Empty<ItemHelper>(),Empty<PresetHelper>(),null!,null!,weighted,null!,null!,null!);
var packs=new Boosters().Check();
for(int i=0;i<3;i++){
 var details=config.RandomLootContainers[Boosters.Id(i)];
 var pool=details.RewardTplPool!;
 Check(details.RewardCount==3&&pool.Count==279&&Enumerable.Range(0,3).All(r=>Math.Abs(Cards.Pools[r].Sum(id=>pool[id])*100/pool.Values.Sum()-packs.RarityPercent[i][r])<1e-8),"level "+(i+1)+" exact odds");
 int[] counts=[0,0,0];
 for(int j=0;j<10000;j++){
  var cards=generator.GetRandomLootContainerLoot(details).Select(group=>group.Single()).ToList();
  if(cards.Count!=3||cards.Select(x=>x.Id).Distinct().Count()!=3)throw new Exception("bad pack");
  foreach(var card in cards){
   if(!pool.ContainsKey(card.Template))throw new Exception("unregistered card");
   counts[int.Parse(card.Template.ToString()[19].ToString())-1]++;
  }
 }
 Console.WriteLine("SPT draws "+string.Join("/",counts));
 Check(Enumerable.Range(0,3).All(r=>Math.Abs(counts[r]/300d-packs.RarityPercent[i][r])<2),"level "+(i+1)+" SPT weighted sampler");
}
Check(!(packs with{BossChance=0}).Drop(true,rand).Any()&&(packs with{GuardChance=100,GuardLevels=[0,0,100]}).Drop(false,rand).Single().ToString()==Boosters.Id(2),"forced and disabled packs");
var shopLocales=new LocaleTable{Global=new(){["fr"]=new(()=>new(),false),["en"]=new(()=>new(),false)},Menu=[],Languages=[]};
var traders=new TradersTable();
traders[Traders.THERAPIST]=new Trader{Dialogue=[],Assort=null!,QuestAssort=[],Base=Empty<TraderBase>() with{Id=Traders.THERAPIST,Repair=Empty<TraderRepair>(),Insurance=Empty<TraderInsurance>(),LoyaltyLevels=[Empty<TraderLoyaltyLevel>()]}};
t.Items[ItemTpl.BARTER_PHYSICAL_BITCOIN]=t.Items[ItemTpl.BARTER_SLIM_DIARY] with{Id=ItemTpl.BARTER_PHYSICAL_BITCOIN};
t.Handbook.Items.Add(new(){Id=ItemTpl.BARTER_PHYSICAL_BITCOIN,Price=100});
var tc=Empty<SPTarkov.Server.Core.Models.Spt.Config.TraderConfig>() with{UpdateTime=[]};
var routes=new SPTarkov.Server.Core.Services.Image.ImageRouterService();
var shop=new Tazuna(t,shopLocales,traders,tc,new SPTarkov.Server.Core.Routers.ImageRouter(null!,routes,null!),null!,Empty<MailSendService>());
await shop.OnLoadAsync(default);
var merchant=traders[Tazuna.Id];
Check(merchant.Base!.ItemsBuy!.IdList!.Count==279&&traders.Count==2&&tc.UpdateTime.Count==1,"Tazuna registered and whitelist");
Check(routes.GetByKey("/files/trader/avatar/"+Tazuna.Id).EndsWith("Tazuna.png")&&shopLocales.Global["fr"].Value![Tazuna.Id+" Nickname"]=="Tazuna","Tazuna avatar route and locale");
var coin=Tazuna.Money(300);
var ruby=new Item{Id=new MongoId(),Template=ItemTpl.MONEY_ROUBLES,Upd=new(){StackObjectsCount=500000}};
inv.Items!.AddRange([coin,ruby]);
foreach(var offer in merchant.Assort!.Items!){
 var cost=merchant.Assort.BarterScheme![offer.Id].Single().Single();
 Check(cost.Template==Tazuna.Carat&&cost.Count>0,"Carat only "+cost.Count);
 var buy=Empty<ProcessBuyTradeRequestData>() with{TransactionId=Tazuna.Id,ItemId=offer.Id,Count=2,SchemeItems=[new IdWithCount{Id=coin.Id,Count=cost.Count*2}]};
 Check(shop.ValidBuy(Fakes.pmc,buy)&&!shop.ValidBuy(Fakes.pmc,buy with{SchemeItems=[new IdWithCount{Id=ruby.Id,Count=cost.Count*2}]})&&!shop.ValidBuy(Fakes.pmc,buy with{SchemeItems=[new IdWithCount{Id=coin.Id,Count=1}]}),"double purchase accepted, rubles and underpayment refused");
}
var batch=Empty<ProcessSellTradeRequestData>() with{TransactionId=Tazuna.Id,Price=999999,Items=Cards.Pools.Select(arr=>new SoldItem{Id=inv.Items.First(x=>x.Template==arr.First()).Id,Count=1}).ToList()};
Check(Tazuna.Quote(Fakes.pmc,batch)==65&&Tazuna.Quote(Fakes.pmc,batch with{Items=[batch.Items![0],batch.Items[0]]})==0&&Tazuna.Quote(Fakes.pmc,batch with{Items=[new SoldItem{Id=coin.Id,Count=1}]})==0,"server quote ignores fake price, rejects duplicate IDs and coins");
int before=Fakes.sent.Count;
var argsSell=new object?[]{Fakes.pmc,batch,pid,null};
Check((bool)AccessTools.Method(typeof(Tazuna),"Sell").Invoke(null,argsSell)!,"trade approved");
var pay=Empty<PaymentService>();
pay.GiveProfileMoney(Fakes.pmc,999999,batch,null!,pid);
pay.GiveProfileMoney(Fakes.pmc,999999,batch,null!,pid);
Check(Fakes.sent.Count==before+1&&Fakes.sent.Last().Single().Template==Tazuna.Carat&&Fakes.sent.Last().Single().Upd!.StackObjectsCount==65,"single mail, exactly 65 carats");

class Fakes {
 public static TemplateTable templates=null!;
 public static bool Lookup(MongoId __0,ref KeyValuePair<bool,TemplateItem> __result){__result=new(true,templates.Items[__0]);return false;}
 public static PmcData pmc=Activator.CreateInstance<PmcData>() with {Id=new MongoId()};
 public static SptProfile profile=Activator.CreateInstance<SptProfile>();
 public static List<List<Item>> sent=[];
 public static bool Pmc(ref PmcData __result){__result=pmc;return false;}
 public static bool Profile(ref SptProfile __result){__result=profile;return false;}
 public static bool Mail(List<Item> __2){sent.Add(__2);return false;}
 public static bool Skip()=>false;
 public static bool Start(ref Task __result){__result=Task.CompletedTask;return false;}
 public static bool Add(EquipmentSlots __1,List<Item> __2,BotBaseInventory __3,ref ItemAddedResult __result){
  __result=ItemAddedResult.NO_SPACE;
  if(__1==EquipmentSlots.TacticalVest){__3.Items!.AddRange(__2);__result=ItemAddedResult.SUCCESS;}
  return false;
 }
}
