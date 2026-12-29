using System;
using System.IO;
using UnityEngine;
using EFT.UI;
using EFT.UI.DragAndDrop;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Obj=UnityEngine.Object;
namespace UmaCardView;
internal static class CaratDisplay {
 const string Tazuna="75a11aca0000000000090001";
 static int Rate(int n)=>(n/10000) switch {1=>5,2=>15,3=>45,_=>0};
 internal static void Price(TradingItemView __instance){
  try{
   if(__instance.Trader==null||__instance.Trader.Id!=Tazuna||!__instance._price)return;
   int value=Rate(Plugin.Number(__instance.Item));
   if(value==0)return;
   __instance._price.text=value.ToString();
   if(__instance._currency)__instance._currency.text="CT";
  }catch(Exception e){Plugin.Warn(e);}
 }
 internal static void Total(TraderDealScreen __instance){
  try{
   if(__instance._trader==null||__instance._trader.Id!=Tazuna||__instance.TradeMode!=ETradeMode.Sale)return;
   var grid=__instance._trader.CurrentAssortment?.SellingTableGrid;
   if(grid==null||__instance._equivalentSumValue==null)return;
   int sum=0;var en=grid.Items.GetEnumerator();
   try{while(en.MoveNext())sum+=Rate(Plugin.Number(en.Current));}finally{en.Dispose();}
   foreach(var label in __instance._equivalentSumValue)if(label)label.text=sum+" CT";
  }catch(Exception e){Plugin.Warn(e);}
 }
 static readonly Mesh[] parts=new Mesh[3];
 static readonly Material[] mats=new Material[3];
 static void Load(){
  if(mats[2]&&parts[2])return;
  var dir=Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location),"Carat");
  var shader=Shader.Find("Unlit/Texture")??Shader.Find("Sprites/Default");
  if(!shader)throw new IOException("Missing Carat shader");
  using var reader=new BinaryReader(File.OpenRead(Path.Combine(dir,"Carat.bin")));
  for(int part=0;part<3;part++){
   int count=reader.ReadInt32(),length=reader.ReadInt32();
   if(count<3||count>10000||length<3||length>50000||length%3!=0)throw new InvalidDataException();
   var verts=new Vector3[count];var uv=new Vector2[count];var indices=new int[length*2];
   for(int i=0;i<count;i++){
    verts[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
    uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
   }
   for(int j=0;j<length;j++){
    int idx=reader.ReadUInt16();if(idx>=count)throw new InvalidDataException();
    indices[j]=indices[2*length-1-j]=idx;
   }
   var mesh=new Mesh();mesh.name="UMA Carat "+part;
   mesh.vertices=new Il2CppStructArray<Vector3>(verts);mesh.uv=new Il2CppStructArray<Vector2>(uv);
   mesh.triangles=new Il2CppStructArray<int>(indices);mesh.RecalculateBounds();
   var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
   if(!ImageConversion.LoadImage(tex,new Il2CppStructArray<byte>(File.ReadAllBytes(Path.Combine(dir,part+".png"))),true))throw new InvalidDataException();
   var mat=new Material(shader);mat.mainTexture=tex;
   mesh.hideFlags=tex.hideFlags=mat.hideFlags=HideFlags.DontUnloadUnusedAsset;
   parts[part]=mesh;mats[part]=mat;
  }
 }
 internal static GameObject Make(Transform parent,Vector3 center,Quaternion rotation,float height,int layer){
  Load();var root=new GameObject("UMA Carat");var t=root.transform;
  try{
   t.position=center;t.rotation=rotation;t.localScale=Vector3.one*Mathf.Clamp(height,.06f,.15f);
   for(int i=0;i<3;i++){
    var obj=new GameObject("Carat "+i);obj.layer=layer;obj.transform.SetParent(t,false);
    obj.AddComponent<MeshFilter>().sharedMesh=parts[i];obj.AddComponent<MeshRenderer>().sharedMaterial=mats[i];
   }
   t.SetParent(parent,true);return root;
  }catch{Obj.Destroy(root);throw;}
 }
}
