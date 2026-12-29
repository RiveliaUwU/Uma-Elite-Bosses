using HarmonyLib;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Trade;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Routers;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Helpers.Commerce;
using SPTarkov.Server.Core.Utils;
using System.Runtime.CompilerServices;
namespace UmaCards;
[Injectable(InjectionType=InjectionType.Singleton,TypePriority=OnLoadOrder.TraderRegistration+31)]
public class Tazuna(TemplateTable t,LocaleTable locales,TradersTable traders,TraderConfig config,ImageRouter images,HttpResponseUtil errors,MailSendService mail):IOnLoad {
 public static readonly MongoId Id=Cards.Key(90001),Carat=Cards.Key(80005);
 static readonly Dictionary<MongoId,int> Prices=new(){[Cards.Album]=75,[Boosters.Id(0)]=35,[Boosters.Id(1)]=60,[Boosters.Id(2)]=100};
 static readonly Dictionary<MongoId,int> Values=Deck.Numbers.ToDictionary(n=>new MongoId(Cards.Key(n)),n=>(n/10000) switch{1=>5,2=>15,_=>45});
 static Tazuna? active;
 record Sale(int Amount,MongoId Session);
 static readonly ConditionalWeakTable<ProcessSellTradeRequestData,Sale> sales=new();
 public Task OnLoadAsync(CancellationToken token){
  Register();
  var path=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Tazuna).Assembly.Location)!,"Tazuna.png");
  images.AddRoute("/files/trader/avatar/"+Id,path);
  active=this;
  var h=new Harmony("rivalia.umacards.tazuna");
  h.Patch(AccessTools.Method(typeof(PaymentService),"GiveProfileMoney"),prefix:new HarmonyMethod(typeof(Tazuna),nameof(Pay)));
  h.Patch(AccessTools.Method(typeof(TradeHelper),"SellItem"),prefix:new HarmonyMethod(typeof(Tazuna),nameof(Sell)));
  h.Patch(AccessTools.Method(typeof(TradeHelper),"BuyItem"),prefix:new HarmonyMethod(typeof(Tazuna),nameof(Buy)));
  Console.WriteLine("[UmaCards] Tazuna • 4 Carat offers, 279 cards accepted");
  return Task.CompletedTask;
 }
 public void Register(){
  var src=t.Items[ItemTpl.BARTER_PHYSICAL_BITCOIN];
  t.Items.Add(Carat,src with{Id=Carat,Name="UMA Carat",Properties=src.Properties! with{
   Name="UMA Carat",ShortName="Carat",Description="UMA Carat",StackMaxSize=99999,Width=1,Height=1,Weight=.0001,
   BackgroundColor="violet",ExaminedByDefault=true,CanSellOnRagfair=false,CanRequireOnRagfair=false}});
  t.Handbook.Items.Add(t.Handbook.Items.First(x=>x.Id.Equals(src.Id)) with{Id=Carat,Price=100});
  t.Prices[Carat]=100;
  var seed=traders[Traders.THERAPIST];
  var b=seed.Base!;
  var assortment=new TraderAssort{Items=[],BarterScheme=[],LoyalLevelItems=[],NextResupply=0};
  int k=91000;
  foreach(var (tpl,cost) in Prices){
   if(!t.Items.ContainsKey(tpl))throw new InvalidOperationException("Missing UMA item "+tpl);
   MongoId offer=Cards.Key(++k);
   assortment.Items.Add(new Item{Id=offer,Template=tpl,ParentId="hideout",SlotId="hideout",Upd=new(){StackObjectsCount=99999,UnlimitedCount=true}});
   assortment.BarterScheme[offer]=[[new BarterScheme{Template=Carat,Count=cost}]];
   assortment.LoyalLevelItems[offer]=1;
  }
  var empty=new ItemBuyData{Category=[],IdList=[]};
  var trader=b with{
   Id=Id,Name="Tazuna",Surname="Hayakawa",Nickname="Tazuna",Location="Tracen Academy",Avatar="/files/trader/avatar/"+Id+".png",
   Currency=CurrencyType.RUB,Medic=false,CustomizationSeller=false,UnlockedByDefault=true,AvailableInRaid=false,IsAvailableInPVE=true,
   IsCanTransferItems=false,IsCanTransferItemsFromPve=false,RefreshTraderRagfairOffers=false,NextResupply=0,
   Repair=b.Repair is null?null:b.Repair with{Availability=false},Insurance=b.Insurance is null?null:b.Insurance with{Availability=false},
   ItemsBuy=new ItemBuyData{Category=[],IdList=Values.Keys.ToHashSet()},ItemsBuyProhibited=empty,ItemsSell=[],SellCategory=[],
   LoyaltyLevels=[b.LoyaltyLevels!.First() with{MinLevel=1,MinSalesSum=0,MinStanding=0,BuyPriceCoefficient=50}],
   MainDialogue="",ExtensionData=[]
  };
  traders.Add(Id,new Trader{Base=trader,Assort=assortment,QuestAssort=new(){["started"]=[],["success"]=[],["fail"]=[]},Dialogue=[],Suits=[],Services=[]});
  config.UpdateTime.Add(new UpdateTime{Name="Tazuna",TraderId=Id,Seconds=new(3600,3600)});
  foreach(var (lang,loc) in locales.Global)loc.AddTransformer(data=>{
   if(data==null)return data;
   bool fr=lang=="fr";
   data[Carat+" Name"]="Carat UMA";data[Carat+" ShortName"]="Carat";
   data[Carat+" Description"]=fr?"Monnaie de Tazuna. Vends tes cartes UMA pour recevoir des carats par messagerie.":"Tazuna's currency. Sell UMA cards for Carats delivered by mail.";
   data[Id+" FullName"]="Tazuna Hayakawa";data[Id+" FirstName"]="Tazuna";data[Id+" LastName"]="Hayakawa";
   data[Id+" Nickname"]="Tazuna";data[Id+" Location"]="Tracen Academy";
   data[Id+" Description"]=fr?"Rachat des cartes en carats par courrier • R 5 / SR 15 / SSR 45":"Cards paid in Carats by mail • R 5 / SR 15 / SSR 45";
   foreach(var (card,amount) in Values){
    string key=card+" Description";
    data[key]=data.GetValueOrDefault(key)+"\nTazuna • "+amount+" carats";
   }
   return data;
  });
 }
 public bool ValidBuy(PmcData pmc,ProcessBuyTradeRequestData req){
  if(req.Count is not (>0 and <=99999)||req.SchemeItems is not {Count:>0})return false;
  var offer=traders[Id].Assort!.Items!.FirstOrDefault(x=>x.Id.Equals(req.ItemId));
  if(offer==null||!Prices.TryGetValue(offer.Template,out int unit))return false;
  var seen=new HashSet<MongoId>();double paid=0;
  foreach(var line in req.SchemeItems){
   if(!seen.Add(line.Id)||line.Count is not (>0 and <=99999)||line.Count!=Math.Truncate(line.Count.Value))return false;
   var stack=pmc.Inventory!.Items!.FirstOrDefault(i=>i.Id.Equals(line.Id));
   if(stack==null||!stack.Template.Equals(Carat)||(stack.Upd?.StackObjectsCount??1)<line.Count)return false;
   paid+=line.Count.Value;
  }
  return paid==unit*req.Count.Value;
 }
 public static int Quote(PmcData pmc,ProcessSellTradeRequestData req){
  if(req.Items is not {Count:>0})return 0;
  var seen=new HashSet<MongoId>();int sum=0;
  foreach(var line in req.Items){
   var item=pmc.Inventory!.Items!.FirstOrDefault(x=>x.Id.Equals(line.Id));
   if(item==null||!seen.Add(line.Id)||(line.Count??1)!=1||!Values.TryGetValue(item.Template,out int value))return 0;
   sum+=value;
  }
  return sum;
 }
 static bool Buy(PmcData __0,ProcessBuyTradeRequestData __1,ItemEventRouterResponse __4){
  if(!__1.TransactionId.Equals(Id)||active!.ValidBuy(__0,__1))return true;
  active.errors.AppendErrorToOutput(__4,"Tazuna • Carats only");return false;
 }
 static bool Sell(PmcData __0,ProcessSellTradeRequestData __2,MongoId __3,ItemEventRouterResponse __4){
  if(!__2.TransactionId.Equals(Id))return true;
  int amount=Quote(__0,__2);
  if(amount<=0){active!.errors.AppendErrorToOutput(__4,"Tazuna • UMA cards only");return false;}
  sales.AddOrUpdate(__2,new Sale(amount,__3));return true;
 }
 static bool Pay(ProcessSellTradeRequestData __2,MongoId __4){
  if(!__2.TransactionId.Equals(Id))return true;
  if(!sales.TryGetValue(__2,out var sale)||!sale.Session.Equals(__4))return false;
  sales.Remove(__2);
  active!.mail.SendSystemMessageToPlayer(__4,"Tazuna • +"+sale.Amount+" carats",[Money(sale.Amount)],31536000,null);
  return false;
 }
 public static Item Money(int amount)=>new(){Id=new MongoId(),Template=Carat,Upd=new(){StackObjectsCount=amount,SpawnedInSession=false}};
 readonly HttpResponseUtil errors=errors;
 readonly MailSendService mail=mail;
}
