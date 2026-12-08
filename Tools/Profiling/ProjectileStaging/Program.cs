using FamilyPortrait.Combat;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
namespace UnityEngine
{
 public static class Mathf{
  public const float PI=MathF.PI;
  public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
  public static float Clamp01(float x)=>Clamp(x,0,1);
  public static float Lerp(float a,float b,float x)=>a+(b-a)*Clamp01(x);
  public static float InverseLerp(float a,float b,float x)=>a==b?0:Clamp01((x-a)/(b-a));
  public static float Max(float x,float y)=>MathF.Max(x,y);
  public static float Min(float x,float y)=>MathF.Min(x,y);
  public static float Abs(float x)=>MathF.Abs(x);
  public static float Sin(float x)=>MathF.Sin(x);
  public static float Cos(float x)=>MathF.Cos(x);
  public static float SmoothStep(float a,float b,float x){x=Clamp01(x);return Lerp(a,b,x*x*(3-2*x));}
  public static int RoundToInt(float x)=>(int)MathF.Round(x);
 }
 public record struct Color(float r,float g,float b,float a=1){public static Color Lerp(Color x,Color y,float t)=>new(Mathf.Lerp(x.r,y.r,t),Mathf.Lerp(x.g,y.g,t),Mathf.Lerp(x.b,y.b,t),Mathf.Lerp(x.a,y.a,t));}
 public record struct Vector4(float x,float y,float z,float w){public static Vector4 zero=>default;}
 public record struct Vector3(float x,float y,float z){
  public static Vector3 up=>new(0,1,0);public static Vector3 down=>new(0,-1,0);public static Vector3 right=>new(1,0,0);public static Vector3 forward=>new(0,0,1);public static Vector3 back=>new(0,0,-1);
  public float sqrMagnitude=>x*x+y*y+z*z;
  public float magnitude=>MathF.Sqrt(sqrMagnitude);
  public Vector3 normalized=>magnitude>.00001f?this*(1f/magnitude):default;
  public static Vector3 operator*(Vector3 a,float f)=>new(a.x*f,a.y*f,a.z*f);
  public static Vector3 operator+(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
  public static Vector3 operator-(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
  public static Vector3 operator-(Vector3 a)=>new(-a.x,-a.y,-a.z);
  public static Vector3 Cross(Vector3 a,Vector3 b)=>new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
  public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>new(Mathf.Lerp(a.x,b.x,t),Mathf.Lerp(a.y,b.y,t),Mathf.Lerp(a.z,b.z,t));
 }
 public sealed class Mesh{
  public int Hash; public static bool Hashing;
  public void Clear(){Hash=17;}
  private void Add(float x)=>Hash=unchecked(Hash*31+BitConverter.SingleToInt32Bits(x));
  public void SetVertices(List<Vector3> x){if(Hashing) foreach(var v in x){Add(v.x);Add(v.y);Add(v.z);}}
  public void SetColors(List<Color> x){if(Hashing)foreach(var v in x){Add(v.r);Add(v.g);Add(v.b);Add(v.a);}}
  public void SetUVs(int c,List<Vector4> x){if(Hashing)foreach(var v in x){Add(v.x);Add(v.y);Add(v.z);Add(v.w);}}
  public void SetTriangles(List<int> x,int s,bool bounds){if(Hashing)foreach(int v in x)Hash=unchecked(Hash*31+v);}
 }
 public class Light{public float intensity;}
}
namespace FamilyPortrait.Combat
{
 public enum HostileShot{Shard,Spit,Laughter,Shockwave,Mockery,Broadcast}
 public enum AccessibilityColorMode{Standard}
 public static class AccessibilitySettings{public static float FlashIntensity=1f; public static AccessibilityColorMode ColorMode;}
 public static class CombatVisuals{
  public static float Density=1f, Contrast=1f;
  public static float DangerEdge=>Contrast;
  public static float Flash(float floor=0f)=>Mathf.Lerp(floor,1,AccessibilitySettings.FlashIntensity);
  public static int Details(int full,int min=0)=>Mathf.RoundToInt(Mathf.Lerp(min,full,Density));
  public static Color Hazard(Color ink)=>ink;
 }
}
static class Probe
{
 static CombatProjectile[] Make(int n){var pool=new CombatProjectile.DrawingBuffer();var a=new CombatProjectile[n];for(int i=0;i<n;++i)a[i]=new(pool);return a;}
 static void Work(CombatProjectile[] a,int frames){
    for(int f=0;f<frames;++f)for(int i=0;i<a.Length;++i)a[i].Frame((i+f)%15,(i+f)%24<7?1:(i+f)%24==8?2:0,.14f+(f%89)*.001f);
 }
 static void Main(){
  var warm=Make(96);Work(warm,180);
  int checksum=17,maxV=0,maxI=0,minVC=int.MaxValue,maxVC=0,minIC=int.MaxValue,maxIC=0;
  Mesh.Hashing=true;
  foreach(float density in new[]{.03f,.25f,.56f,1f})foreach(float flash in new[]{0f,.65f,1f})
  foreach(float contrast in new[]{0f,1f})foreach(int kind in Enumerable.Range(0,15))
  foreach(int mode in Enumerable.Range(0,3))foreach(float time in new[]{.015f,.075f,.125f,.25f,.31f}){
    var p=warm[(kind+mode)%warm.Length];CombatVisuals.Density=density;CombatVisuals.Contrast=contrast;
    AccessibilitySettings.FlashIntensity=flash;
    p.Frame(kind,mode,time);
    checksum=unchecked(checksum*31+p.Hash);maxV=Math.Max(maxV,p.V);maxI=Math.Max(maxI,p.I);
    minVC=Math.Min(minVC,p.VertexCapacity);maxVC=Math.Max(maxVC,p.VertexCapacity);
    minIC=Math.Min(minIC,p.IndexCapacity);maxIC=Math.Max(maxIC,p.IndexCapacity);
  }
  Mesh.Hashing=false; CombatVisuals.Density=CombatVisuals.Contrast=AccessibilitySettings.FlashIntensity=1;
  foreach(int count in new[]{40,96}){
   var starts=new long[7];var first=new long[7];var later=new long[7];
   for(int r=0;r<7;++r){
    long zero=GC.GetAllocatedBytesForCurrentThread();var slots=Make(count);
    starts[r]=GC.GetAllocatedBytesForCurrentThread()-zero;zero=GC.GetAllocatedBytesForCurrentThread();
    Work(slots,32);first[r]=GC.GetAllocatedBytesForCurrentThread()-zero;
    zero=GC.GetAllocatedBytesForCurrentThread();Work(slots,240);
    later[r]=GC.GetAllocatedBytesForCurrentThread()-zero;
   }
   Array.Sort(starts);Array.Sort(first);Array.Sort(later);
   Console.WriteLine($"slots={count}, startup bytes={starts[3]}, first 32 frames bytes={first[3]}, warm 240 frames bytes={later[3]}");
  }
  Console.WriteLine($"5400 combinations checksum {checksum}, V={maxV} I={maxI}, Vcap={minVC}..{maxVC}, Icap={minIC}..{maxIC}");
 }
}
