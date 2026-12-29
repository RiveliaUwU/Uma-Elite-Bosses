using BepInEx;
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Unity.IL2CPP;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using UnityEngine;
using UmaCards;
using Obj=UnityEngine.Object;
using UnityUI=UnityEngine.UI;
namespace UmaCardView;
public sealed class BinderDriver:MonoBehaviour{
 public BinderDriver(IntPtr p):base(p){}
 public void Update(){try{Binder.Tick();}catch(Exception e){Binder.Stop();Plugin.Warn(e);}}
 public void OnGUI(){try{Binder.Draw();}catch(Exception e){Binder.Stop();Plugin.Warn(e);}}
 public void OnDisable(){Binder.Stop();}
}
internal static class Binder {
 static readonly AlbumIndex book=new();
 static readonly string[] states={"Tout","Possédées","Manquantes","Doublons"};
 static readonly Color navy=C(13,22,37),panel=C(23,37,56),soft=C(153,177,200),gold=C(248,209,127),white=C(238,245,251);
 static readonly Color[] colors={gold,C(104,197,245),C(210,150,255),gold};
 static Color C(int r,int g,int b)=>new Color(r/255f,g/255f,b/255f,1);
 static Behaviour host;
 static CompoundItem current;
 static bool showing;
 static GameObject shield;
 static float refresh;
 static GUIStyle label,center,input;
 static readonly Dictionary<int,(string text,int size)> tags=new();
 static GUIStyle tag;
 static float Measure(string text,int size){
  tag.fontSize=size;
  return tag.CalcSize(new GUIContent(text)).x;
 }
 static void CardName(Rect cell,int n,bool owned){
  if(!paint)return;
  if(tag==null){
   tag=new GUIStyle(center);tag.padding=new RectOffset(0,0,0,0);
   tag.clipping=TextClipping.Clip;
  }
  if(!tags.TryGetValue(n,out var t))tags[n]=t=AlbumIndex.NameTag(n,Measure);
  tag.fontSize=t.size;tag.normal.textColor=owned?white:soft;
  GUI.Label(new Rect(cell.x+1,cell.y+56,79,33),t.text,tag);
 }
 static int hover;
 static bool driverReady;
 static readonly List<int> contents=new();
 public static void Install(Plugin p,Harmony h){
  foreach(var m in typeof(BasePlugin).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)){
   if(m.Name!="AddComponent"||!m.IsGenericMethodDefinition||m.GetParameters().Length!=0)continue;
   m.MakeGenericMethod(typeof(BinderDriver)).Invoke(p,null);driverReady=true;break;
  }
  if(!driverReady)throw new InvalidOperationException("UMA album driver unavailable");
  Attach(h,typeof(GridWindow),typeof(CompoundItem),nameof(Storage));
  Attach(h,typeof(ItemSpecificationPanel),typeof(ItemContext),nameof(Inspect));
 }
 static void Attach(Harmony h,Type target,Type first,string fn){
  foreach(var m in target.GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.DeclaredOnly)){
   if(m.Name!="Show")continue;
   var args=m.GetParameters();
   if(args.Length<4||args[0].ParameterType!=first)continue;
   h.Patch(m,postfix:new HarmonyMethod(typeof(Binder),fn));return;
  }
 }
 static void Storage(GridWindow __instance,CompoundItem __0){
  try{Begin(__instance,__0);}catch(Exception e){Stop();Plugin.Warn(e);}
 }
 static void Inspect(ItemSpecificationPanel __instance,ItemContext __0){
  try{if(__0!=null&&Plugin.Number(__0.Item)==80004)Begin(__instance,__0.Item.TryCast<CompoundItem>());}
  catch(Exception e){Stop();Plugin.Warn(e);}
 }
 static void Begin(Behaviour view,CompoundItem item){
  if(view==host)Stop();
  if(item==null||Plugin.Number(item)!=80004)return;
  Stop();host=view;current=item;
  book.Query="";book.Selected=book.Page=book.Status=book.Filter=0;
  Open();
 }
 static void Read(){
  contents.Clear();
  foreach(var g in current.Grids){
   if(g==null)continue;
   var it=g.Items.GetEnumerator();
   try{while(it.MoveNext()){int n=Plugin.Number(it.Current);if(n>0)contents.Add(n);}}
   finally{it.Dispose();}
  }
  book.Read(contents);refresh=Time.unscaledTime+1;
 }
 static void Open(){
  Read();
  // Absorb pointer clicks before they reach the native stash behind the overlay.
  shield=new GameObject("UMA album input");
  var canvas=shield.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;
  shield.AddComponent<UnityUI.GraphicRaycaster>();
  var area=new GameObject("UMA album shield");
  var rt=area.AddComponent<RectTransform>();rt.SetParent(shield.transform,false);
  rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
  var image=area.AddComponent<UnityUI.Image>();image.color=new Color(0,0,0,.001f);image.raycastTarget=true;
  showing=true;book.Selected=0;
 }
 static void Hide(){
  showing=false;Plugin.TrimPage(true);
  if(shield){shield.SetActive(false);Obj.Destroy(shield);}shield=null;
 }
 public static void Stop(){Hide();host=null;current=null;}
 public static void Tick(){
  if(current==null)return;
  if(!host||!host.isActiveAndEnabled){Stop();return;}
  if(UnityInput.Current!=null&&UnityInput.Current.GetKeyDown(KeyCode.F6)){
   if(showing)Hide();else Open();return;
  }
  if(showing&&Time.unscaledTime>refresh)Read();
 }
 static bool paint;
 static void Box(Rect r,Color color){
  if(!paint)return;
  GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
 }
 static void Txt(Rect r,string value,int size,Color color,bool mid=false){
  if(!paint)return;
  var st=mid?center:label;
  st.fontSize=size;st.normal.textColor=color;GUI.Label(r,value,st);
 }
 static bool Hit(Rect r){
  var e=Event.current;
  if(e.type!=EventType.MouseDown||e.button!=0||!r.Contains(e.mousePosition))return false;
  e.Use();return true;
 }
 static bool Button(float x,float y,float w,string name,bool active=false){
  var r=new Rect(x,y,w,32);
  Box(r,active?gold:r.Contains(Event.current.mousePosition)?C(57,78,101):C(37,54,76));
  Txt(r,name,14,active?navy:white,true);return Hit(r);
 }
 static void ResetSearch(){book.Selected=book.Page=0;book.Search();}
 public static void Draw(){
  if(!showing||!host||Event.current==null)return;
  var old=GUI.matrix;var col=GUI.color;int depth=GUI.depth;
  try{
   GUI.depth=-2000;GUI.color=Color.white;
   paint=Event.current.type==EventType.Repaint;
   float f=Math.Min(Screen.width/1190f,Screen.height/742f);
   if(f<=0)return;
   GUI.matrix=Matrix4x4.identity;
   Box(new Rect(0,0,Screen.width,Screen.height),new Color(.015f,.033f,.06f,.93f));
   GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1152*f)/2,(Screen.height-704*f)/2,0),Quaternion.identity,new Vector3(f,f,1));
   if(label==null){
    label=new GUIStyle(GUI.skin.label);label.alignment=TextAnchor.MiddleLeft;label.wordWrap=false;
    center=new GUIStyle(label);center.alignment=TextAnchor.MiddleCenter;
    input=new GUIStyle(GUI.skin.textField);input.fontSize=16;
   }
   Box(new Rect(0,0,1152,704),navy);Box(new Rect(0,0,1152,3),gold);
   Txt(new Rect(24,16,600,36),"UMA    /    COLLECTION",25,gold);
   Txt(new Rect(24,52,530,23),"ALBUM     •     "+book.Filled[0]+" / 279     •     "+book.Duplicates+" doublon(s)",14,soft);
   if(Button(815,23,206,host is GridWindow?"Rangement   [F6]":"Inspection   [F6]")){Hide();return;}
   if(Button(1032,23,100,"Fermer")){
    var h=host;Stop();if(h is GridWindow g)g.Close();else if(h is ItemSpecificationPanel s)s.Close();return;
   }
   Box(new Rect(20,88,228,592),panel);
   if(paint)GUI.DrawTextureWithTexCoords(new Rect(40,108,188,282),Plugin.Atlas(false),new Rect(.502f,.003f,.496f,.494f));
   for(int i=0;i<4;i++){
    float y=407+i*52;
    Txt(new Rect(37,y,180,24),i==0?"Total":AlbumIndex.Rank[i],16,colors[i]);
    Txt(new Rect(129,y,100,24),book.Filled[i]+" / "+book.Total[i],15,white,true);
    Box(new Rect(39,y+30,190,5),navy);Box(new Rect(39,y+30,190f*book.Filled[i]/book.Total[i],5),colors[i]);
   }
   Txt(new Rect(25,628,218,30),"F6  •  Changer de vue",14,soft,true);
   if(book.Selected!=0){Detail();return;}
   var field=new Rect(266,89,325,32);
   var q=GUI.TextField(field,book.Query,56,input);
   if(q!=book.Query){book.Query=q;ResetSearch();}
   if(book.Query.Length==0)Txt(new Rect(274,90,305,30),"Nom, titre ou numéro",14,soft);
   if(Button(596,89,35,"×")){book.Query="";ResetSearch();}
   for(int i=0;i<4;i++)if(Button(642+i*69,89,65,AlbumIndex.Rank[i],book.Filter==i)){book.Filter=i;ResetSearch();}
   if(Button(925,89,206,states[book.Status]+"   >",book.Status!=0)){book.Status=(book.Status+1)%4;ResetSearch();}
   hover=0;
   if(paint)Plugin.BeginPage();
   for(int j=0;j<50;j++){
    int i=book.Page*50+j;if(i>=book.Visible.Count)break;
    int n=book.Visible[i];var r=new Rect(266+j%10*87,134+j/10*94,81,89);
    int copies=book.Count.GetValueOrDefault(n);
    bool over=r.Contains(Event.current.mousePosition);
    if(over)hover=n;
    Box(r,over?C(58,79,107):copies>0?panel:C(26,35,48));
    Box(new Rect(r.x,r.y,r.width,2),copies>0?colors[n/10000]:C(67,83,98));
    if(copies>0){
     if(paint)GUI.DrawTexture(new Rect(r.x+21,r.y+4,39,52),Plugin.AlbumArt(n),ScaleMode.ScaleToFit);
     if(copies>1){Box(new Rect(r.x+47,r.y+4,33,19),navy);Txt(new Rect(r.x+47,r.y+4,33,19),"×"+copies,12,gold,true);}
    }else{
     Box(new Rect(r.x+23,r.y+6,35,48),C(57,70,86));Box(new Rect(r.x+25,r.y+8,31,44),C(31,42,57));
     Txt(new Rect(r.x,r.y+6,81,48),AlbumIndex.Rank[n/10000],14,soft,true);
    }
    CardName(r,n,copies>0);
    if(Hit(r)){book.Selected=n;return;}
   }
   if(paint){
    if(hover!=0&&book.Count.ContainsKey(hover)){
     Box(new Rect(39,107,190,284),panel);
     GUI.DrawTexture(new Rect(39,107,190,284),Plugin.AlbumArt(hover),ScaleMode.ScaleToFit);
    }
    Plugin.TrimPage();
   }
   if(book.Visible.Count==0)Txt(new Rect(266,306,865,50),"Aucune carte pour ces filtres",19,soft,true);
   Txt(new Rect(268,605,870,28),hover!=0?Caption(hover):"Sélectionne une carte pour voir sa fiche",16,white);
   Txt(new Rect(266,645,330,32),book.Visible.Count+" cartes   •   "+states[book.Status],15,soft);
   if(Button(739,645,122,"< Précédent")&&book.Page>0)book.Page--;
   Txt(new Rect(862,645,140,32),(book.Page+1)+" / "+book.Pages,16,white,true);
   if(Button(1004,645,127,"Suivant >")&&book.Page+1<book.Pages)book.Page++;
  }finally{GUI.matrix=old;GUI.color=col;GUI.depth=depth;}
 }
 static string Caption(int n){var c=CardNames.Entries[n];return c.Character+"   "+c.Title+"   •   "+AlbumIndex.Rank[n/10000];}
 static void Detail(){
  int n=book.Selected;var c=CardNames.Entries[n];int count=book.Count.GetValueOrDefault(n);
  if(Button(270,90,164,"< Retour"))book.Selected=0;
  Box(new Rect(389,138,290,380),panel);
  if(count>0&&paint)GUI.DrawTexture(new Rect(404,155,260,346),Plugin.Art(n).texture,ScaleMode.ScaleToFit);
  if(count==0)Txt(new Rect(389,138,290,380),"Carte manquante",20,soft,true);
  Txt(new Rect(702,242,400,40),AlbumIndex.Rank[n/10000]+"    #"+n,19,colors[n/10000]);
  Txt(new Rect(702,293,426,45),c.Character,23,white);
  label.wordWrap=true;Txt(new Rect(702,338,406,90),c.Title,17,soft);label.wordWrap=false;
  Txt(new Rect(702,438,409,34),count+" exemplaire(s) dans cet album",16,gold);
 }
}
