using System;
using System.IO;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using EFT.UI.DragAndDrop;
using EFT.UI.WeaponModding;
using Item=EFT.InventoryLogic.Item;
using Loot=EFT.Interactive.LootItem;
using Obj=UnityEngine.Object;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
namespace UmaCardView;

[BepInPlugin("rivalia.umacards.view","UMA Card View","1.3.2")]
public sealed class Plugin:BasePlugin {
 static string folder;
 static readonly Dictionary<int,Sprite> cache=new();
 static readonly Dictionary<int,Sprite> thumbs=new();
 static readonly Dictionary<IntPtr,(UnityEngine.UI.Image img,Sprite previous,bool aspect,Sprite ours)> icons=new();
 static readonly Dictionary<IntPtr,int> requested=new();
 static readonly Dictionary<IntPtr,Display> shown=new();
 static readonly HashSet<string> errors=new();
 internal static void Warn(Exception e){if(errors.Add(e.Message))Console.WriteLine("[UmaCardView] "+e.GetBaseException());}
 public override void Load(){
  folder=Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location),"Art");
  var h=new Harmony("rivalia.umacards.view");
  // Trading and currency views are restricted to Tazuna.
  void Hook(Type t,string name,string fn,bool before=false){
   try{
    var m=new HarmonyMethod(t==typeof(TradingItemView)||t==typeof(EFT.UI.TraderDealScreen)?typeof(CaratDisplay):typeof(Plugin),fn);
    h.Patch(AccessTools.Method(t,name),prefix:before?m:null,postfix:before?null:m);
   }catch(Exception e){Warn(e);}
  }
  // The parameterless Init is a shared IL2CPP stub. Never patch by name.
  if(!File.Exists(Path.Combine(folder,"DisableGround.txt")))try{
   var flags=System.Reflection.BindingFlags.DeclaredOnly|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance;
   var init=typeof(Loot).GetMethod("Init",flags,null,new Type[]{
    typeof(Item),typeof(string),typeof(EFT.GameWorld),typeof(bool),
    typeof(Il2CppReferenceArray<EFT.MongoID>),typeof(string),typeof(bool)},null);
   var kill=typeof(Loot).GetMethod("Kill",flags,null,Type.EmptyTypes,null);
   if(init!=null&&init.ReturnType==typeof(Loot)&&kill!=null&&kill.ReturnType==typeof(void)){
    h.Patch(kill,prefix:new HarmonyMethod(typeof(Plugin),nameof(RemoveLoot)));
    h.Patch(init,postfix:new HarmonyMethod(typeof(Plugin),nameof(ShowLoot)));
   }
  }catch(Exception e){Warn(e);}
  // The barter screen uses ItemOnGrid on both sides, independent of ItemView.
  Hook(typeof(EFT.UI.BarterSchemePanel),"UpdateDisplayedItem",nameof(CloseOffer),true);
  Hook(typeof(EFT.UI.ItemOnGrid),"Show",nameof(BeforeGrid),true);
  Hook(typeof(EFT.UI.ItemOnGrid),"Show",nameof(GridIcon));
  Hook(typeof(EFT.UI.BarterSchemePanel),"UpdateDisplayedItem",nameof(OfferIcon));
  Hook(typeof(EFT.UI.TradingRequisitePanel),"Show",nameof(CostIcon));
  Hook(typeof(EFT.UI.TradingRequisitePanel),"Close",nameof(CloseCost),true);
  Hook(typeof(EFT.UI.BarterSchemePanel),"Close",nameof(CloseOffer),true);
  Hook(typeof(TradingItemView),"SetPrice",nameof(CaratDisplay.Price));
  Hook(typeof(EFT.UI.TraderDealScreen),"UpdateDealButton",nameof(CaratDisplay.Total));
  Hook(typeof(ItemView),"Kill",nameof(Reset),true);
  Hook(typeof(ItemView),"RefreshIcon",nameof(Icon));
  Hook(typeof(ItemView),"IconChangedHandler",nameof(Icon));
  Hook(typeof(DraggedItemView),"Construct",nameof(DragIcon));
  Hook(typeof(DraggedItemView),"OnIconChanged",nameof(DragIcon));
  Hook(typeof(DraggedItemView),"RotateItem",nameof(DragIcon));
  Hook(typeof(DraggedItemView),"Kill",nameof(DragReset),true);
  Hook(typeof(WeaponPreview),"Hide",nameof(Close),true);
  Hook(typeof(WeaponPreview),"OnDisable",nameof(Close),true);
  Hook(typeof(WeaponPreview),"DestroyOriginalObject",nameof(Clear),true);
  Hook(typeof(WeaponPreview),"SetupItemPreview",nameof(Begin),true);
  Hook(typeof(WeaponPreview),"PositionGameObject",nameof(Position));
  try{if(!File.Exists(Path.Combine(folder,"DisableBinder.txt")))Binder.Install(this,h);}catch(Exception e){Warn(e);}
 }
 internal static int Number(Item item){
  if(item==null)return 0;
  string s=item.TemplateId.ToString();
  if(s=="75a11aca0000000000000000")return 80004;
  return s.Length==24&&s.StartsWith("75a11aca00000000000",StringComparison.Ordinal)&&int.TryParse(s.Substring(19),out int n)&&((n>=10000&&n<40000)||((n>=80001&&n<=80003)||n==80005))?n:0;
 }
 internal static Sprite Art(int n){
  if(cache.TryGetValue(n,out var sprite)&&sprite)return sprite;
  if(n>=80001){
   var atlas=Atlas(false);
   int index=n-80001;
   sprite=Sprite.Create(atlas,new Rect(index%2*512+2,(1-index/2)*768+2,508,764),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
   sprite.hideFlags=HideFlags.DontUnloadUnusedAsset;return cache[n]=sprite;
  }
  var tex=ReadCard(n,false);
  try{
   sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
   tex.hideFlags=sprite.hideFlags=HideFlags.DontUnloadUnusedAsset;
   return cache[n]=sprite;
  }catch{Obj.Destroy(tex);throw;}
 }
 static Texture2D ReadCard(int n,bool mipmaps){
  var bytes=File.ReadAllBytes(Path.Combine(folder,n+".png"));
  var tex=new Texture2D(2,2,TextureFormat.RGBA32,mipmaps);
  try{
   if(!ImageConversion.LoadImage(tex,new Il2CppStructArray<byte>(bytes),true))throw new IOException("Invalid art "+n);
   tex.wrapMode=TextureWrapMode.Clamp;
   if(mipmaps){tex.filterMode=FilterMode.Trilinear;tex.mipMapBias=-.35f;}
   return tex;
  }catch{Obj.Destroy(tex);throw;}
 }
 // Keep the album independent of the meshes currently being inspected.
 static readonly Dictionary<int,Texture2D> previews=new();
 static readonly HashSet<int> visible=new(),failed=new();
 static readonly List<int> expired=new();
 static int budget;
 internal static void BeginPage(){
  visible.Clear();budget=4;
 }
 internal static Texture2D AlbumArt(int n){
  visible.Add(n);
  if(previews.TryGetValue(n,out var t)&&t)return t;
  if(budget>0&&!failed.Contains(n)){
   budget--;
   try{return previews[n]=ReadCard(n,true);}
   catch(Exception e){failed.Add(n);Warn(e);}
  }
  return Thumb(n).texture;
 }
 internal static void TrimPage(bool close=false){
  if(!close&&previews.Count<=64)return;
  expired.Clear();
  foreach(var pair in previews)if(close||!visible.Contains(pair.Key))expired.Add(pair.Key);
  foreach(var key in expired)if(previews.Remove(key,out var t)&&t)Obj.Destroy(t);
  if(close){visible.Clear();failed.Clear();}
 }
 // The inventory uses native pixel dimensions. Never put inspection textures in these views.
 internal static Sprite Thumb(int n){
  if(thumbs.TryGetValue(n,out var sprite)&&sprite)return sprite;
  var bytes=File.ReadAllBytes(Path.Combine(folder,"..","Icons",n+".png"));
  var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
  try{
   if(!ImageConversion.LoadImage(tex,new Il2CppStructArray<byte>(bytes),true)||
      tex.width>(n==80004?122:60)||tex.height>(n==80004?184:60))
    throw new IOException("Unexpected UMA icon size "+n);
   tex.wrapMode=TextureWrapMode.Clamp;
   sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
   tex.hideFlags=sprite.hideFlags=HideFlags.DontUnloadUnusedAsset;
   return thumbs[n]=sprite;
  }catch{Obj.Destroy(tex);throw;}
 }
 static void RestoreIcon(IntPtr key){
  try{if(icons.Remove(key,out var x)&&x.img){
   if(x.img.overrideSprite==x.ours)x.img.overrideSprite=x.previous;
   x.img.preserveAspect=x.aspect;
  }}catch(Exception e){Warn(e);}
 }
 static void Reset(ItemView __instance)=>RestoreIcon(__instance.Pointer);
 static void DragReset(DraggedItemView __instance)=>RestoreIcon(__instance.Pointer);
 static void ApplyIcon(IntPtr key,int n,UnityEngine.UI.Image img){
  RestoreIcon(key);
  if(n==0||!img)return;
  var s=Thumb(n);
  icons[key]=(img,img.overrideSprite==img.sprite?null:img.overrideSprite,img.preserveAspect,s);
  img.preserveAspect=true;img.overrideSprite=s;
 }
 // The same display is recycled. Clear the override before native sizing reads the prior sprite.
 static readonly Dictionary<IntPtr,(RectTransform rect,Vector2 size,Vector3 scale)> sizes=new();
 static void BeforeGrid(EFT.UI.ItemOnGrid __instance){
  try{
   if(!__instance)return;
   var key=__instance.Pointer;
   RestoreIcon(key);
   if(sizes.Remove(key,out var old)&&old.rect){
    old.rect.sizeDelta=old.size;
    old.rect.localScale=old.scale;
   }
  }catch(Exception e){Warn(e);}
 }
 static void FitOffer(EFT.UI.ItemOnGrid grid,int n){
  if(n<80001||n>80004||!grid.Icon)return;
  var r=grid.Icon.rectTransform;
  if(!r||r.Pointer==grid.transform.Pointer)return;
  sizes.TryAdd(grid.Pointer,(r,r.sizeDelta,r.localScale));
  r.localScale=Vector3.one;
  r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,n==80004?122f:60f);
  r.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,n==80004?183f:60f);
 }
 static void GridIcon(EFT.UI.ItemOnGrid __instance,Item __0){
  try{
   if(!__instance)return;
   int n=Number(__0);
   if(n>=80001&&n<=80005){ApplyIcon(__instance.Pointer,n,__instance.Icon);FitOffer(__instance,n);}
   else RestoreIcon(__instance.Pointer);
  }catch(Exception e){Warn(e);}
 }
 static void CostIcon(EFT.UI.TradingRequisitePanel __instance,EFT.Trading.Requisite __0){
  try{GridIcon(__instance,__0?.RequiredItem);}catch(Exception e){Warn(e);}
 }
 static void OfferIcon(EFT.UI.BarterSchemePanel __instance,Item __0){
  try{GridIcon(__instance._itemOnDisplay,__0);}catch(Exception e){Warn(e);}
 }
 static void CloseCost(EFT.UI.TradingRequisitePanel __instance)=>RestoreIcon(__instance.Pointer);
 static void CloseOffer(EFT.UI.BarterSchemePanel __instance){
  try{BeforeGrid(__instance._itemOnDisplay);}catch(Exception e){Warn(e);}
 }
 static void Icon(ItemView __instance){
  try{ApplyIcon(__instance.Pointer,Number(__instance.Item),__instance.MainImage);}
  catch(Exception e){Warn(e);}
 }
 static void DragIcon(DraggedItemView __instance){
  try{ApplyIcon(__instance.Pointer,Number(__instance._item),__instance._mainImage);}
  catch(Exception e){Warn(e);}
 }
 sealed class Display{
  public GameObject root;
  public Material mat;
  public Material reverse;
  public List<Renderer> forced=new();
  public List<Renderer> hidden=new();
  public void Restore(){
   foreach(var r in hidden)if(r)r.enabled=true;
   if(root){root.SetActive(false);Obj.Destroy(root);}
   if(mat)Obj.Destroy(mat);
   if(reverse)Obj.Destroy(reverse);
   foreach(var r in forced)if(r)r.forceRenderingOff=false;
  }
 }
 static void Clear(WeaponPreview __instance){
  try{if(shown.Remove(__instance.Pointer,out var d))d.Restore();}catch(Exception e){Warn(e);}
 }
 static void Close(WeaponPreview __instance){
  Clear(__instance);requested.Remove(__instance.Pointer);
 }
 static void Begin(WeaponPreview __instance,Item __0){
  Close(__instance);
  try{int n=Number(__0);if(n!=0)requested[__instance.Pointer]=n;}catch(Exception e){Warn(e);}
 }
 static void Position(WeaponPreview __instance,GameObject __0){
  if(!requested.TryGetValue(__instance.Pointer,out var n)||!__0)return;
  Clear(__instance);
  var d=new Display();
  try{
   var cam=__instance.WeaponPreviewCamera;
   if(!cam)return;
   var bounds=new Bounds();
   foreach(var r in __0.GetComponentsInChildren<Renderer>(false))if(r&&r.enabled){
    if(d.hidden.Count==0)bounds=r.bounds;else bounds.Encapsulate(r.bounds);
    d.hidden.Add(r);
   }
   if(d.hidden.Count==0)return;
   if(n>=80001){
    Model(d,n,__0.transform,bounds.center,cam.transform.rotation,Mathf.Clamp(bounds.size.magnitude*.74f,.12f,.55f),d.hidden[0].gameObject.layer);
    foreach(var r in d.hidden)r.enabled=false;
    shown[__instance.Pointer]=d;return;
   }
   var tex=Art(n).texture;
   var shader=Shader.Find("Unlit/Texture")??Shader.Find("Sprites/Default");
   if(!shader)throw new Exception("No inspection shader");
   d.mat=new Material(shader);d.mat.mainTexture=tex;
   d.root=new GameObject("UMA "+n);
   var tr=d.root.transform;
   tr.position=bounds.center;tr.rotation=cam.transform.rotation;
   float height=Mathf.Clamp(bounds.size.magnitude*.78f,.06f,.15f);
   float width=height*tex.width/tex.height;
   foreach(int side in new[]{1,-1}){
    var face=GameObject.CreatePrimitive(PrimitiveType.Quad);
    face.transform.SetParent(tr,false);
    face.layer=d.hidden[0].gameObject.layer;
    var c=face.GetComponent<Collider>();if(c)c.enabled=false;
    face.transform.localScale=new Vector3(width,height,1);
    face.transform.localRotation=Quaternion.Euler(0,side==1?0:180,0);
    face.transform.localPosition=new Vector3(0,0,-side*.0003f);
    face.GetComponent<Renderer>().sharedMaterial=d.mat;
   }
   tr.SetParent(__0.transform,true);
   foreach(var r in d.hidden)r.enabled=false;
   shown[__instance.Pointer]=d;
  }catch(Exception e){d.Restore();Warn(e);}
 }
 static readonly Texture2D[] atlases=new Texture2D[2];
 internal static Texture2D Atlas(bool back){
  int k=back?1:0;
  if(atlases[k])return atlases[k];
  var bytes=File.ReadAllBytes(Path.Combine(folder,back?"Back.png":"Front.png"));
  var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
  if(!ImageConversion.LoadImage(t,new Il2CppStructArray<byte>(bytes),true)||t.width!=1024||t.height!=1536){
   Obj.Destroy(t);throw new IOException("Unexpected UMA atlas dimensions");
  }
  t.wrapMode=TextureWrapMode.Clamp;t.hideFlags=HideFlags.DontUnloadUnusedAsset;
  return atlases[k]=t;
 }
 static readonly Dictionary<int,Mesh> meshes=new();
 static Mesh Surface(int n,bool back){
  int k=back?-n:n;
  if(meshes.TryGetValue(k,out var mesh)&&mesh)return mesh;
  int i=n-80001;
  var shape=new Shape(n==80004,back);
  var xyz=new Vector3[shape.points.Count];var uv=new Vector2[xyz.Length];
  for(int j=0;j<xyz.Length;j++){
   var p=shape.points[j];xyz[j]=new Vector3(p.x,p.y,p.z);
   uv[j]=new Vector2((i%2*512+2+508*p.u)/1024f,((1-i/2)*768+2+764*p.v)/1536f);
  }
  mesh=new Mesh();mesh.name="UMA "+k;
  mesh.vertices=new Il2CppStructArray<Vector3>(xyz);
  mesh.uv=new Il2CppStructArray<Vector2>(uv);
  mesh.triangles=new Il2CppStructArray<int>(shape.triangles.ToArray());
  mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.hideFlags=HideFlags.DontUnloadUnusedAsset;
  return meshes[k]=mesh;
 }
 static void Model(Display d,int n,Transform parent,Vector3 center,Quaternion rotation,float height,int layer){
  if(n==80005){d.root=CaratDisplay.Make(parent,center,rotation,height,layer);return;}
  var shader=Shader.Find("Unlit/Texture")??Shader.Find("Sprites/Default");
  if(!shader)throw new Exception("No UMA surface shader");
  d.root=new GameObject("UMA packaging "+n);
  var t=d.root.transform;t.position=center;t.rotation=rotation;t.localScale=Vector3.one*height;
  foreach(bool back in new[]{false,true}){
   var obj=new GameObject(back?"Reverse":"Front");
   obj.layer=layer;obj.transform.SetParent(t,false);
   if(back)obj.transform.localRotation=Quaternion.Euler(0,180,0);
   obj.AddComponent<MeshFilter>().sharedMesh=Surface(n,back);
   var m=new Material(shader);
   if(back)d.reverse=m;else d.mat=m;
   m.mainTexture=Atlas(back);
   obj.AddComponent<MeshRenderer>().sharedMaterial=m;
  }
  t.SetParent(parent,true);
 }
 static readonly Dictionary<IntPtr,Display> drops=new();
 static void RemoveLoot(Loot __instance){
  try{if(drops.Remove(__instance.Pointer,out var d))d.Restore();}catch(Exception e){Warn(e);}
 }
 static void ShowLoot(Loot __instance,Item __0,Loot __result){
  if(!__instance||!__result||__result.Pointer!=__instance.Pointer)return;
  RemoveLoot(__instance);
  var d=new Display();
  try{
   int n=Number(__0);if(n<80001)return;
   var t=__instance.transform;
   var b=new Bounds();
   foreach(var r in t.GetComponentsInChildren<Renderer>(false))if(r&&r.enabled&&!r.forceRenderingOff){
    if(d.forced.Count==0)b=r.bounds;else b.Encapsulate(r.bounds);
    d.forced.Add(r);
   }
   if(d.forced.Count==0)return;
   var layer=d.forced[0].gameObject.layer;
   Model(d,n,t,b.center,t.rotation*Quaternion.Euler(90,0,0),n==80004?.31f:.145f,layer);
   foreach(var r in d.forced)r.forceRenderingOff=true;
   drops[__instance.Pointer]=d;
  }catch(Exception e){d.Restore();Warn(e);}
 }
}
