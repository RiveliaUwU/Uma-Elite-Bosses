using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using ES=EFT.InventoryLogic.EquipmentSlot;
namespace UmaSpacing;
public sealed partial class Driver {
 sealed class Kit {
  public DeadBody source;
  public Func<bool> pending;
  public string expected,gun;
  public ES slot;
  public bool armor;
  public int mags;
  public float next,until,checkAt;
  public bool dry,aborted,waitingSwitch;
 }
 static readonly ES[] arms={ES.FirstPrimaryWeapon,ES.SecondPrimaryWeapon,ES.Holster};
 static readonly ES[] bags={ES.TacticalVest,ES.Pockets,ES.Backpack};
 static Weapon Gun(InventoryEquipment eq,ES where)=>eq.GetSlot(where)?.ContainedItem?.TryCast<Weapon>();
 static bool Loaded(Weapon w){
  if(w==null||w.IsStationaryWeapon||w.IsFlareGun||w.IsGrenadeLauncher||w.Repairable?.Durability<=0)return false;
  if(w.MissingVitalParts?.GetEnumerator().MoveNext()==true)return false;
  var m=w.GetCurrentMagazine();
  return w.ChamberAmmoCount>0||m!=null&&m.Count>0&&m.IsAmmoCompatible(w.Chambers);
 }
 static IEnumerable<Magazine> Magazines(InventoryEquipment eq){
  foreach(var slot in bags){
   var grids=eq.GetSlot(slot)?.ContainedItem?.TryCast<CompoundItem>()?.Grids;
   if(grids==null)continue;
   for(int i=0;i<grids.Length;i++){
    var items=grids[i].Items.GetEnumerator();
    while(items.MoveNext()){
     var mag=items.Current?.TryCast<Magazine>();
     if(mag!=null&&mag.Count>0)yield return mag;
    }
   }
  }
 }
 static bool Transfer(Unit u,Kit k,Item item,ItemAddress dest,Item old,float now){
  var ic=u.bot.InventoryController;
  if(ic==null||item.CurrentAddress==null||dest==null)return false;
  Diz.LanguageExtensions.OperationResult transaction;
  if(old==null){
   var move=ItemManipulator.Move(item,dest,ic,true);
   if(!move.Succeeded||move.Value.ItemsDestroyRequired)return false;
   transaction=move;
  }else{
   var swap=ItemManipulator.Swap(item,dest,old,item.CurrentAddress,ic,true);
   if(!swap.Succeeded||swap.Value.ItemsDestroyRequired)return false;
   transaction=swap;
  }
  var id=item.Id;
  var task=ic.TryRunNetworkTransaction(transaction,null);
  if(task==null)return false;
  k.expected=id;k.checkAt=now+5;
  k.pending=()=>task.IsCompleted;
  return true;
 }
 static bool Pack(Unit u,Kit k,InventoryEquipment own,InventoryEquipment body,Weapon w,float now){
  var inlet=w?.GetMagazineSlot();
  if(inlet==null)return false;
  foreach(var m in Magazines(body)){
   if(!inlet.CheckCompatibility(m)||!m.IsAmmoCompatible(w.Chambers))continue;
   foreach(var slot in new[]{ES.TacticalVest,ES.Pockets}){
    var grids=own.GetSlot(slot)?.ContainedItem?.TryCast<CompoundItem>()?.Grids;
    if(grids==null)continue;
    for(int j=0;j<grids.Length;j++){
     var loc=grids[j].FindLocationForItem(m);
     if(loc!=null&&Transfer(u,k,m,loc,null,now))return true;
    }
   }
  }
  return false;
 }
 static bool Acquire(Unit u,Kit k,InventoryEquipment own,InventoryEquipment body,float now){
  foreach(bool exchange in new[]{false,true})
   foreach(var place in arms){
    var gun=Gun(body,place);if(!Loaded(gun))continue;
    foreach(var slot in arms){
     var dest=own.GetSlot(slot);
     if(dest==null||!dest.CheckCompatibility(gun))continue;
     var old=Gun(own,slot);
     if(exchange!=(old!=null))continue;
     if(exchange&&(old.ChamberAmmoCount>0||old.GetCurrentMagazineCount()>0||!body.GetSlot(place).CheckCompatibility(old)))continue;
     if(!Transfer(u,k,gun,dest.CreateItemAddress(),old,now))continue;
     k.slot=slot;k.gun=gun.Id;return true;
    }
   }
  return false;
 }
 static void EndKit(Unit u,Step s,float now,bool failed){
  var k=s.kit;
  k.source=null;k.gun=null;k.mags=0;k.waitingSwitch=false;k.next=now+1;
  s.moving=false;s.inspectAt=now+(failed?2:6);s.due=now+.5f;
  if(failed){s.heading+=Rand(2,4);Log("Searching another body "+u.id);}
 }
 static bool Rearm(Unit u,Step s,float now,bool busy,bool danger){
  var k=s.kit;var wm=u.owner.WeaponManager;
  if(k.pending!=null){
   if(danger)k.aborted=true;
   if(!k.pending()){
    if(now<k.checkAt)return !danger;
    k.aborted=true;return false; // no second transfer while an operation is pending
   }
   k.pending=null;
   var equipment=u.bot.Inventory?.Equipment;
   if(k.armor){k.armor=false;k.aborted=false;if(equipment?.GetSlot(k.slot)?.ContainedItem?.Id==k.expected)Log("Armor verified "+u.id);k.expected=null;return false;}
   bool received=false;
   if(equipment!=null){
    if(k.gun==k.expected)received=Gun(equipment,k.slot)?.Id==k.expected;
    else foreach(var m in Magazines(equipment))if(m.Id==k.expected){received=true;k.mags++;break;}
   }
   if(!received){EndKit(u,s,now,true);return false;}
   wm.UpdateWeaponsList();wm.Selector?.UpdateWeaponsList();
   Log("Verified inventory transfer "+u.id);
  }
  if(k.source!=null&&(danger||k.aborted||now>k.until)){
   EndKit(u,s,now,true);return false;
  }
  if(busy||wm?.Selector==null)return false;
  if(now<k.next)return k.source!=null;
  k.next=now+.7f;
  var own=u.bot.Inventory?.Equipment;
  if(own==null){if(k.source!=null)EndKit(u,s,now,true);return false;}
  var current=wm.CurrentWeapon;
  if(k.source==null){
   k.dry=(wm.Reload==null||wm.Reload.BulletCount<=0)&&!wm.HaveBullets;
   if(!k.dry)return false;
   if(current!=null&&wm.Reload!=null&&wm.Reload.CanReload(false)&&wm.Reload.TryReload()){k.next=now+2;return true;}
   foreach(var slot in arms){
    var side=Gun(own,slot);
    if(side!=null&&side.Id!=current?.Id&&Loaded(side)&&wm.Selector.TryChangeToSlot(slot,slot==ES.FirstPrimaryWeapon,null)){
     k.next=now+2;return true;
    }
   }
   return false;
  }
  var corpse=k.source.Player?.Corpse;
  var body=corpse?.Item?.TryCast<InventoryEquipment>();
  if(body==null||corpse.UnlootableCorpseOnDeath||!k.source.IsFreeFor(u.owner)||Distance(u.pos,k.source.Position)>2.2f){
   EndKit(u,s,now,true);return false;
  }
  if(k.gun==null){
   if(k.mags>0){
    bool ok=wm.Reload?.TryReload()==true;EndKit(u,s,now,!ok);return ok;
   }
   if(Pack(u,k,own,body,current,now)||Acquire(u,k,own,body,now))return true;
   EndKit(u,s,now,true);return false;
  }
  var picked=Gun(own,k.slot);
  if(picked?.Id!=k.gun){EndKit(u,s,now,true);return false;}
  if(k.mags<2&&!k.waitingSwitch&&Pack(u,k,own,body,picked,now))return true;
  if(current?.Id==k.gun&&wm.Reload?.BulletCount>0){
   k.dry=false;Log("Rearmed "+u.id);EndKit(u,s,now,false);return false;
  }
  k.waitingSwitch=true;
  wm.Selector.TryChangeToSlot(k.slot,k.slot==ES.FirstPrimaryWeapon,null);
  k.next=now+1.6f;return true;
 }
 static bool BeginKit(Step s,DeadBody body,float now){
  if(!s.kit.dry||s.kit.pending!=null)return false;
  s.kit.source=body;s.kit.next=now;s.kit.until=now+14;s.kit.aborted=false;
  return true;
 }
}
