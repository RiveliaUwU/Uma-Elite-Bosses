using Mono.Cecil;
var game=ModuleDefinition.ReadModule("../ref/RaidOverhaul/interop/Assembly-CSharp.dll");
var dll=ModuleDefinition.ReadModule("view/bin/Release/net10.0/UmaCardView.dll");
var p=dll.GetType("UmaCardView.Plugin");
var load=p.Methods.Single(x=>x.Name=="Load").Body.Instructions;
var loot=game.GetType("EFT.Interactive.LootItem");
var types=load.SkipWhile(i=>!Equals(i.Operand,"Init")).TakeWhile(i=>(i.Operand as MethodReference)?.Name!="GetMethod").Where(i=>i.OpCode.Name=="ldtoken"&&i.Operand is TypeReference).Select(i=>((TypeReference)i.Operand).FullName).ToArray();
Console.WriteLine(string.Join(" ",types));
var matches=loot.Methods.Where(m=>m.Name=="Init"&&m.ReturnType==loot&&m.Parameters.Select(q=>q.ParameterType.FullName).SequenceEqual(types)).ToList();
if(types.Length!=7||matches.Count!=1||load.Any(i=>Equals(i.Operand,"OnEnable")||(i.Operand as MethodReference)?.Name=="GetMethods"))throw new Exception("Unsafe selection");
var show=p.Methods.Single(m=>m.Name=="ShowLoot");
if(show.Parameters[1].Name!="__0"||show.Parameters[1].ParameterType.FullName!=types[0]||show.Body.Instructions.Any(i=>i.Operand is MethodReference mr&&mr.Name=="get_Item"&&mr.DeclaringType.FullName==loot.FullName))throw new Exception("Item argument");
Console.WriteLine("PASS "+dll.Assembly.Name.Version+" one typed Init only, no empty Init, no OnEnable, no LootItem.Item read");
var drag=game.GetType("EFT.UI.DragAndDrop.DraggedItemView");
foreach(var name in new[]{"Construct","OnIconChanged","RotateItem","Kill"}){
 if(drag.Methods.Count(m=>m.Name==name&&!m.IsStatic)!=1||!load.Any(i=>Equals(i.Operand,name)))throw new Exception(name);
}
foreach(var method in new[]{"Icon","DragIcon"}){
 var ops=p.Methods.Single(m=>m.Name==method).Body.Instructions;
 if(!ops.Any(i=>(i.Operand as MethodReference)?.Name=="ApplyIcon"))throw new Exception(method);
}
Console.WriteLine("PASS drag hooks and inventory/drag shared icon path");
var binder=dll.GetType("UmaCardView.Binder");
foreach(var (view,arg,hook) in new[]{("GridWindow","CompoundItem","Storage"),("ItemSpecificationPanel","ItemContext","Inspect")}){
 var target=game.GetType("EFT.UI."+view);
 var first="EFT.InventoryLogic."+arg;
 var showMethod=target.Methods.Single(x=>x.Name=="Show"&&x.IsPublic&&!x.IsStatic&&x.Parameters.Count>=4&&x.Parameters[0].ParameterType.FullName==first);
 var cb=binder.Methods.Single(m=>m.Name==hook);
 if(cb.Parameters[0].ParameterType.FullName!=target.FullName||cb.Parameters[1].ParameterType.FullName!=first)throw new Exception(hook);
 Console.WriteLine("PASS "+view+"."+showMethod.Name+" "+hook);
}
if(dll.AssemblyReferences.Any(r=>r.Name.Contains("DaCard")||r.Name.Contains("WTT")))throw new Exception("dependencies");
Console.WriteLine("PASS no DaCard or WTT reference");
bool Calls(string cls,string fn,string called)=>dll.GetType("UmaCardView."+cls).Methods.Single(m=>m.Name==fn).Body.Instructions.Any(i=>i.Operand is MethodReference mr&&mr.Name==called);
if(!Calls("Binder","Draw","AlbumArt")||Calls("Binder","Draw","Thumb")||!Calls("Plugin","AlbumArt","ReadCard")||!Calls("Plugin","ApplyIcon","Thumb")||!Calls("Binder","Hide","TrimPage"))throw new Exception("Card image routes");
Console.WriteLine("PASS album loads card art, inventory retains small icons, cleanup on close");
foreach(var (view,method,cb) in new[]{("ItemOnGrid","Show","GridIcon"),("BarterSchemePanel","UpdateDisplayedItem","OfferIcon"),("TradingRequisitePanel","Show","CostIcon"),("BarterSchemePanel","Close","CloseOffer"),("TradingRequisitePanel","Close","CloseCost")}){
 var target=game.GetType("EFT.UI."+view);
 var original=target.Methods.Single(m=>m.Name==method&&!m.IsStatic);
 var callback=p.Methods.Single(m=>m.Name==cb);
 if(!load.Any(i=>Equals(i.Operand,method))||!load.Any(i=>Equals(i.Operand,cb))||callback.Parameters[0].ParameterType.FullName!=target.FullName||callback.Parameters.Skip(1).Any(a=>a.Name!="__0"||a.ParameterType.FullName!=original.Parameters[0].ParameterType.FullName))throw new Exception(cb);
 Console.WriteLine("PASS "+view+"."+method+" -> "+cb);
}
if(!Calls("Plugin","OfferIcon","get__itemOnDisplay")||!Calls("Plugin","CostIcon","get_RequiredItem")||!Calls("Plugin","GridIcon","get_Icon")||!Calls("Plugin","GridIcon","ApplyIcon")||!Calls("Plugin","ApplyIcon","set_overrideSprite"))throw new Exception("trade");
Console.WriteLine("PASS both barter image routes");
if(!Calls("Plugin","BeforeGrid","RestoreIcon")||!Calls("Plugin","CloseOffer","BeforeGrid")||!Calls("Plugin","GridIcon","FitOffer"))throw new Exception("grid reset");
var fit=p.Methods.Single(m=>m.Name=="FitOffer").Body.Instructions;
if(fit.Count(i=>(i.Operand as MethodReference)?.Name=="SetSizeWithCurrentAnchors")!=2||!new[]{122f,183f,60f}.All(v=>fit.Any(i=>Equals(i.Operand,v))))throw new Exception("offer dimensions");
foreach(var name in new[]{"UpdateDisplayedItem","Show"}){
 var at=load.Where(i=>Equals(i.Operand,name)).ToList();
 if(!at.Any(i=>Equals(i.Next.Operand,name=="Show"?"BeforeGrid":"CloseOffer")&&i.Next.Next.OpCode.Name=="ldc.i4.1"))throw new Exception("before "+name);
}
Console.WriteLine("PASS clear old override before selection and grid sizing, fit both axes");
