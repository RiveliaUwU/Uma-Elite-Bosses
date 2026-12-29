using System;
using System.Collections.Generic;
namespace UmaCardView;
public class Shape {
 public readonly List<(float x,float y,float z,float u,float v)> points=new();
 public readonly List<int> triangles=new();
 // Local height = 1. Front faces -Z. Back half rotates around Y.
 void Grid(int nx,int ny,Func<float,float,(float x,float y,float z,float u,float v)> f){
  int start=points.Count;
  for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
   points.Add(f((float)i/nx,(float)j/ny));
   if(i==nx||j==ny)continue;
   int a=start+i+j*(nx+1),b=a+nx+1;
   triangles.AddRange(new[]{a,b,a+1,a+1,b,b+1});
  }
 }
 public Shape(bool album,bool back){
  if(!album){
   Grid(96,48,(u,v)=>{
    float edge=MathF.Min(v,1-v),side=MathF.Min(u,1-u);
    float seal=Math.Clamp((.067f-edge)*70,0,1);
    float swell=MathF.Min(1,side*14)*Math.Clamp((edge-.055f)*13,0,1);
    float y=v-.5f+(v<.5f?1:-1)*MathF.Max(0,1-edge*50)*.0028f*MathF.Abs(MathF.Sin(48*MathF.PI*u));
    float z=-swell*(.026f+.002f*MathF.Sin(u*27+v*9))-.0014f*seal*(1+MathF.Cos(84*MathF.PI*u))*MathF.Min(1,side*20);
    if(u==0||u==1||v==0||v==1)z=0;
    return ((u-.5f)*.66667f,y,z,u,v);
   });
   return;
  }
  // Ribbed page block between two stiff covers, rounded spine and gold bands.
  const float w=.35f;
  Grid(1,1,(u,v)=>((2*u-1)*w,v-.5f,-.062f,u,v));
  foreach(int s in new[]{-1,1}){
   Grid(1,1,(u,v)=>(s*w,(v-.5f)*s,-.062f+.012f*u,.09f,.18f));
   Grid(1,1,(u,v)=>((u-.5f)*2*w*s,s*.5f,-.062f+.012f*v,.09f,.18f));
  }
  Grid(1,1,(u,v)=>((1-2*u)*w,v-.5f,-.05f,.09f,.18f));
  if(back)return;
  // Exposed edges of the individual leaves.
  foreach(int s in new[]{-1,1})
   Grid(1,64,(u,v)=>((u-.5f)*.68f*s,s*(.485f-.002f*MathF.Abs(MathF.Sin(v*32*MathF.PI))),.1f*(v-.5f),.26f,.864f));
  Grid(64,1,(u,v)=>(.34f-.002f*MathF.Abs(MathF.Sin(u*32*MathF.PI)),v*.97f-.485f,.1f*(u-.5f),.26f,.864f));
  Grid(24,1,(u,v)=>(-w-.036f*MathF.Sin(u*MathF.PI),v-.5f,.062f*MathF.Cos(u*MathF.PI),.09f,.18f));
  foreach(float y in new[]{-.433f,-.408f,.408f,.433f})
   Grid(24,1,(u,v)=>(-w-.0375f*MathF.Sin(u*MathF.PI),y+v*.008f,.063f*MathF.Cos(u*MathF.PI),.063f,.969f));
  foreach(int s in new[]{-1,1}){
   int start=points.Count;points.Add((-w,s*.5f,0,.09f,.18f));
   for(int j=0;j<=24;j++){float a=j*MathF.PI/24;points.Add((-w-.036f*MathF.Sin(a),s*.5f,s*.062f*MathF.Cos(a),.09f,.18f));if(j>0)triangles.AddRange(new[]{start,start+j+1,start+j});}
  }
 }
}
