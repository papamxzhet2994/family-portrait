using System;
namespace UnityEngine {
public class GameObject {}
public enum HideFlags { HideAndDontSave }
public class ScriptableObject {public HideFlags hideFlags; public static T Instantiate<T>(T value)=>value; public static T CreateInstance<T>() where T:new()=>new T(); }
public class SerializeField:Attribute{}
public class MinAttribute:Attribute{public MinAttribute(float n){}}
public class RangeAttribute:Attribute{public RangeAttribute(float a,float b){}}
public class TooltipAttribute:Attribute{public TooltipAttribute(string s){}}
public class CreateAssetMenuAttribute:Attribute{public string menuName;}
public struct Color {public static Color white=>new();}
public record struct Vector2(float x,float y);
public record struct Vector3(float x,float y,float z) {public static Vector3 operator-(Vector3 a)=>new(-a.x,-a.y,-a.z);public float sqrMagnitude=>Dot(this,this);public Vector3 normalized { get { float d=MathF.Sqrt(sqrMagnitude); return d>1e-5f?new(x/d,y/d,z/d):default; } }public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;}
public record struct Vector2Int(int x,int y) {
 public static Vector2Int zero=>new(); public static Vector2Int one=>new(1,1);
 public static Vector2Int up=>new(0,1);public static Vector2Int right=>new(1,0);public static Vector2Int down=>new(0,-1);public static Vector2Int left=>new(-1,0);
 public static Vector2Int operator+(Vector2Int a,Vector2Int b)=>new(a.x+b.x,a.y+b.y);
 public static Vector2Int operator-(Vector2Int a,Vector2Int b)=>new(a.x-b.x,a.y-b.y);
}
public static class Mathf {
public static int Min(params int[] a)=>System.Linq.Enumerable.Min(a); public static int Max(params int[] a)=>System.Linq.Enumerable.Max(a); public static float Min(float a,float b)=>Math.Min(a,b);public static float Max(float a,float b)=>Math.Max(a,b);
public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
public static int RoundToInt(float x)=>(int)Math.Round(x);public static int CeilToInt(float x)=>(int)Math.Ceiling(x);
public static float Lerp(float a,float b,float t)=>a+(b-a)*Math.Clamp(t,0,1);
public static float InverseLerp(float a,float b,float x)=>a==b?0:Math.Clamp((x-a)/(b-a),0,1);
}
public static class Resources {public static T Load<T>(string name) where T:class=>null;}
}
namespace FamilyPortrait.Enemies {
public class Stage02Enemy {
 public enum Archetype { Whisper, Watcher, Toy, Crawler, Mockery, Tantrum, Puppet, Hollow, Twins, Grudge, Reflection, BrokenDoll, Mite, Fly, Dustling, WindUp, Tick, Spitter, Popper, Splitter, SplitterWhelp, ButtonEye, JackSpring, TinSkate, Viewfinder, SeamDoll, PullCord, SeamScrap }
 public Archetype EnemyType {get;set;}
}
}
namespace FamilyPortrait.Saving {public enum RunDifficulty{Normal,Hard}}
