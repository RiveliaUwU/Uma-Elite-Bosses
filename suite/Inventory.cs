global using EFT.InventoryLogic;
using Diz.LanguageExtensions;
namespace Diz.LanguageExtensions {
 public class OperationResult{
  public Action apply;public bool Succeeded=true,ItemsDestroyRequired;
  public OperationResult Value=>this;
 }
}
namespace EFT.InventoryLogic {
 public enum EquipmentSlot{FirstPrimaryWeapon,SecondPrimaryWeapon,Holster,TacticalVest,Pockets,Backpack}
 public class ItemAddress {public Action<Item> put;}
 public class Item {
  public string Id=Guid.NewGuid().ToString();
  public ItemAddress CurrentAddress;
  public T TryCast<T>() where T:class=>this as T;
 }
 public class CompoundItem:Item{public Grid[] Grids=new[]{new Grid()};}
 public class Magazine:Item {
  public int Count=20,caliber=1,model=1;
  public bool IsAmmoCompatible(int chambers)=>caliber==chambers;
 }
 public class Weapon:Item {
  public string WeapClass;
  public bool IsStationaryWeapon,IsFlareGun,IsGrenadeLauncher,pistol;
  public Weapon Repairable=>this;
  public float Durability=100;
  public List<int> MissingVitalParts=new();
  public int ChamberAmmoCount,Chambers=1;
  public Magazine loaded;
  public Slot inlet=new(){model=1};
  public Slot GetMagazineSlot()=>inlet;
  public Magazine GetCurrentMagazine()=>loaded;
  public int GetCurrentMagazineCount()=>loaded?.Count??0;
 }
 public class Grid {
  public List<Item> Items=new();public int cap=6;
  public void Store(Item it){
   Items.Add(it);it.CurrentAddress=new(){put=other=>{Items.Remove(it);if(other!=null)Store(other);}};
  }
  public ItemAddress FindLocationForItem(Item it)=>Items.Count>=cap?null:new(){put=Store};
 }
 public class Slot{
  public int model;public bool pistol;
  public Item ContainedItem;
  public bool CheckCompatibility(Item i)=>i is Weapon w?w.pistol==pistol:i is Magazine m&&m.model==model;
  public ItemAddress CreateItemAddress()=>new(){put=Put};
  public void Put(Item i){ContainedItem=i;if(i!=null)i.CurrentAddress=CreateItemAddress();}
 }
 public class InventoryEquipment:Item{
  public Slot[] slots=Enumerable.Range(0,6).Select(i=>new Slot{pistol=i==2}).ToArray();
  public Slot GetSlot(EquipmentSlot slot)=>slots[(int)slot];
  public Grid Rig{get{slots[3].ContainedItem??=new CompoundItem();return ((CompoundItem)slots[3].ContainedItem).Grids[0];}}
 }
 public class Inventory{public InventoryEquipment Equipment=new();}
 public class Controller{
  public bool refuse;public int attempts;
  public Task TryRunNetworkTransaction(OperationResult op,object cb){attempts++;if(!refuse)op.apply();return Task.CompletedTask;}
 }
 public static class ItemManipulator{
  public static OperationResult Move(Item i,ItemAddress dest,Controller c,bool sim)=>new(){apply=()=>{i.CurrentAddress.put(null);dest.put(i);}};
  public static OperationResult Swap(Item i,ItemAddress dest,Item old,ItemAddress origin,Controller c,bool sim)=>new(){apply=()=>{origin.put(old);dest.put(i);}};
 }
}
public partial class Gear{
 public Gear Selector=>this;
 public Weapon CurrentWeapon;
 public InventoryEquipment equipped;
 public bool HaveBullets=>BulletCount>0;
 public bool CanReload(bool b)=>equipped!=null&&equipped.Rig.Items.OfType<Magazine>().Any(m=>m.Count>0&&CurrentWeapon.GetMagazineSlot().CheckCompatibility(m)&&m.IsAmmoCompatible(CurrentWeapon.Chambers));
 public bool TryReload(){
  if(!CanReload(false))return false;
  var m=equipped.Rig.Items.OfType<Magazine>().First();
  equipped.Rig.Items.Remove(m);CurrentWeapon.loaded=m;BulletCount=m.Count;return true;
 }
 public void UpdateWeaponsList(){}
 public bool TryChangeToSlot(EquipmentSlot slot,bool b,object cb){
  var w=equipped.GetSlot(slot).ContainedItem as Weapon;
  if(w==null)return false;
  CurrentWeapon=w;BulletCount=w.GetCurrentMagazineCount()+w.ChamberAmmoCount;return true;
 }
}
