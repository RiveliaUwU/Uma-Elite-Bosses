global using System.Collections.Generic;
using System;
using System.Linq;
using UmaCards;
namespace UmaCardView;
public sealed class AlbumIndex {
 public static (string text,int size) NameTag(int id,Func<string,int,float> measure){
  string name=CardNames.Entries[id].Character;
  if(measure(name,13)<=77)return (name,13);
  string best=name;
  float width=float.MaxValue;
  for(int i=1;i<name.Length-1;i++){
   if(name[i]!=' ')continue;
   string a=name[..i],b=name[(i+1)..];
   float test=Math.Max(measure(a,12),measure(b,12));
   if(test<width){best=a+"\n"+b;width=test;}
  }
  if(width>77){
   // Long single-word names need a break inside the word.
   int mid=name.Length/2;
   best=name[..mid]+"\n"+name[mid..];
  }
  for(int size=12;size>=9;size--)
   if(best.Split('\n').All(line=>measure(line,size)<=77))return (best,size);
  return (best,8);
 }
 public const int PageSize=50;
 public static readonly int[] Ids=CardNames.Entries.Keys.OrderBy(n=>n).ToArray();
 public static readonly string[] Rank={"Toutes","R","SR","SSR"};
 public readonly Dictionary<int,int> Count=new();
 public readonly int[] Filled=new int[4],Total=new int[4];
 public readonly List<int> Visible=new();
 public int Duplicates,Page,Filter,Status,Selected;
 public string Query="";
 public int Pages=>Math.Max(1,(Visible.Count+PageSize-1)/PageSize);
 public AlbumIndex(){foreach(var id in Ids){Total[0]++;Total[id/10000]++;}Search();}
 public void Read(IEnumerable<int> cards){
  Count.Clear();Array.Clear(Filled);Duplicates=0;
  foreach(int n in cards){
   if(!CardNames.Entries.ContainsKey(n))continue;
   if(Count.TryGetValue(n,out int k)){Count[n]=k+1;Duplicates++;}
   else{Count[n]=1;Filled[0]++;Filled[n/10000]++;}
  }
  Search();
 }
 public void Search(){
  Visible.Clear();
  string q=Query.Trim();
  foreach(int n in Ids){
   if(Filter!=0&&n/10000!=Filter)continue;
   bool owned=Count.ContainsKey(n);
   if(Status==1&&!owned||Status==2&&owned||Status==3&&Count.GetValueOrDefault(n)<2)continue;
   var c=CardNames.Entries[n];
   if(q.Length>0&&!c.Character.Contains(q,StringComparison.OrdinalIgnoreCase)&&!c.Title.Contains(q,StringComparison.OrdinalIgnoreCase)&&!n.ToString().Contains(q))continue;
   Visible.Add(n);
  }
  Page=Math.Clamp(Page,0,Pages-1);
 }
}
