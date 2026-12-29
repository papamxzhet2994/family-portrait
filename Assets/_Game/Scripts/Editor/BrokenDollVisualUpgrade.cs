using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    /// <summary>
    /// Original tactile porcelain spring-doll. Replaces only the renderable children of the
    /// existing art prefab; the clip paths, rest matrices and CharacterController never change.
    /// The six legacy body pivots and Torso/Wind-up key remain the animation controls.
    /// </summary>
    public static class BrokenDollVisualUpgrade
    {
        private const string VisualPath = "Assets/_Game/Floors/ChildhoodII/EnemyArt/GrudgeReflectionDoll/BrokenDoll.prefab";
        private const string Output = "Assets/_Game/Floors/ChildhoodII/EnemyArt/ModernBrokenDoll/";
        private static readonly string[] Paths = { "Head", "Torso", "ArmL", "ArmR", "LegL", "LegR", "Torso/Wind-up key" };
        private static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);

        private enum Surface { Biscuit, Wool, Lining, Brass, Cavity, Eye, Thread }
        private static readonly Color32[] Tints = {
            new Color32(194,176,145,255), new Color32(63,79,99,255), new Color32(109,63,69,255),
            new Color32(125,94,58,255), new Color32(30,26,27,255), new Color32(78,123,111,255),
            new Color32(177,159,119,255)
        };

        [MenuItem("Family Portrait/CHILDHOOD II/Bake broken doll visual")]
        public static void Build()
        {
            Directory.CreateDirectory(Output);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var surfaces = Enum.GetValues(typeof(Surface)).Cast<Surface>().ToDictionary(x => x, BakeSurface);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(VisualPath))
            {
                var root = scope.prefabContentsRoot.transform;
                var joints = Paths.ToDictionary(path => path, path => root.Find(path));
                if (joints.Values.Any(t => !t))
                    throw new InvalidOperationException("Broken Doll rest rig was changed. Do not rebuild on another skeleton.");
                var rests = joints.Values.ToDictionary(t=>t,t=>(t.localPosition,t.localRotation,t.localScale));

                // Only old decorative renderables are removed. A renderer cannot be a control pivot.
                var old = root.GetComponentsInChildren<MeshRenderer>(true).Select(r=>r.gameObject).Distinct().ToArray();
                if (old.Any(g => g.transform == root || joints.Values.Contains(g.transform) ||
                    joints.Values.Any(x => x.IsChildOf(g.transform))))
                    throw new InvalidOperationException("Renderers overlap existing animation controls.");
                foreach (var g in old) if (g) Object.DestroyImmediate(g);

                var groups = new Dictionary<(string,Surface), Draft>();
                Draft MeshAt(string path, Surface material)
                {
                    var key = (path, material);
                    if (!groups.TryGetValue(key,out var draft)) groups.Add(key,draft=new Draft());
                    return draft;
                }

                // Both face sockets are real oval rims; the left has lost its eye completely.
                var head = MeshAt("Head", Surface.Biscuit);
                head.Oval(V(-.006f,.135f,.008f),V(.23f,.25f,.176f),48,30,
                    (u,v)=>1f+.028f*Mathf.Sin(3*u+v)*Mathf.Cos(v) + .022f*Mathf.Cos(5*u-2*v));
                head.Oval(V(-.002f,.083f,.183f), V(.044f,.054f,.040f),24,16);
                head.Oval(V(-.132f,.075f,.125f), V(.076f,.059f,.043f),22,14);
                head.Oval(V(.115f,.071f,.139f), V(.065f,.052f,.040f),22,14);
                head.Oval(V(-.219f,.115f,-.004f), V(.039f,.069f,.034f),18,12);
                head.Oval(V(.213f,.121f,-.002f), V(.039f,.068f,.034f),18,12);

                var abyss = MeshAt("Head",Surface.Cavity);
                var eye = MeshAt("Head",Surface.Eye);
                var lining = MeshAt("Head",Surface.Lining);
                var brass = MeshAt("Head",Surface.Brass);
                var thread = MeshAt("Head",Surface.Thread);
                // The socket follows the curved facial shape. Rear/black shell is recessed relative
                // to the raised ceramic rim; a fracture interrupts the left brow.
                Vector3 Socket(float t,float side,float rx,float ry)
                {
                    float theta=t*Mathf.PI*2;
                    return V(side*.098f+rx*Mathf.Cos(theta), .177f+ry*Mathf.Sin(theta),
                        .164f + .022f*Mathf.Cos(theta)*-side -.009f*Mathf.Sin(theta));
                }
                abyss.Oval(V(-.100f,.178f,.165f),V(.087f,.087f,.036f),30,18);
                abyss.Oval(V(.099f,.177f,.164f),V(.065f,.061f,.037f),30,18);
                head.Tube(t=>Socket(t,-1,.087f,.088f),t=>.010f+.003f*Mathf.Sin(t*19),52,10);
                head.Tube(t=>Socket(t,1,.065f,.061f),t=>.008f,44,10);
                eye.Oval(V(.099f,.176f,.187f),V(.037f,.041f,.029f),24,16);
                abyss.Oval(V(.094f,.177f,.211f),V(.014f,.019f,.007f),18,12);
                // Asymmetrical torn mouth seam, cracks, half-painted cheek and repair staples.
                abyss.Tube(t=> V(-.073f+.135f*t,.012f+.016f*Mathf.Sin(t*Mathf.PI*1.6f),.168f+.031f*Mathf.Sin(t*Mathf.PI)),t=>.0058f,26,7);
                lining.Tube(t=>V(-.082f+.14f*t,.001f+.015f*Mathf.Sin(t*Mathf.PI*1.6f),.168f+.028f*Mathf.Sin(t*Mathf.PI)),t=>.007f,22,8);
                Vector3[] fracture = { V(-.154f,.342f,.085f), V(-.144f,.291f,.134f), V(-.177f,.257f,.142f),
                    V(-.161f,.212f,.177f), V(-.189f,.176f,.151f), V(-.142f,.107f,.179f),
                    V(-.160f,.041f,.132f), V(-.120f,-.011f,.127f) };
                abyss.PolyTube(fracture,.0055f,6);
                abyss.PolyTube(new[]{fracture[2],V(-.209f,.281f,.093f),V(-.220f,.237f,.071f)},.005f,6);
                abyss.PolyTube(new[]{fracture[5],V(-.096f,.075f,.175f),V(-.074f,.048f,.177f)},.0033f,6);
                for (int i=0;i<3;i++)
                {
                    var p = fracture[2+i];
                    brass.Tube(t=>p+V((t-.5f)*.048f,.005f*Mathf.Sin(t*Mathf.PI),.013f+.006f*Mathf.Sin(t*Mathf.PI)),t=>.0045f,12,8);
                }
                // Chipped painted crown, readable from the high gameplay camera. The shell
                // wraps over the top and back; a jagged fringe stops above the eye sockets.
                Vector3 Crown(float u,float v)
                {
                    float a=2*Mathf.PI*u;
                    float front=Mathf.Max(0,Mathf.Cos(a));
                    float lower=Mathf.Lerp(.04f,.78f,front)+.065f*Mathf.Sin(7*a+.3f)+.024f*Mathf.Sin(19*a);
                    float p=Mathf.Lerp(lower,Mathf.PI*.5f-.0002f,v);
                    float warp=1f+.028f*Mathf.Sin(3*a+p)*Mathf.Cos(p)+.022f*Mathf.Cos(5*a-2*p);
                    return V(-.006f+.234f*Mathf.Sin(a)*Mathf.Cos(p)*warp,
                        .135f+.252f*Mathf.Sin(p),.008f+.180f*Mathf.Cos(a)*Mathf.Cos(p)*warp);
                }
                abyss.Grid(Crown,48,13,true,false);
                lining.Tube(t=>Crown(t,.026f)+V(0,.002f,0),t=>.0035f,62,7);
                for(int i=0;i<5;i++)
                {
                    int stripe=i;
                    lining.Tube(t=>Crown(.55f+stripe*.051f,t*.63f)+V(0,.002f,0),t=>.0024f,20,6);
                }
                // A matted torn ribbon and folded knot rather than the old triangular flat patch.
                lining.Oval(V(.119f,.365f,-.021f),V(.052f,.031f,.033f),20,12);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    int s=sign;
                    lining.Grid((u,v)=>V(.119f+s*(.041f+v*.097f), .356f+v*.058f+(u-.5f)*.078f*(.36f+Mathf.Sin(v*Mathf.PI)),
                        -.018f+.025f*Mathf.Sin(u*Mathf.PI)*Mathf.Sin(v*Mathf.PI)-.060f*v),14,10,false,s<0);
                    thread.Tube(t=>V(.119f+s*(.032f+t*.126f),.374f+t*.044f,-.006f-.05f*t),t=>.0038f,20,6);
                }
                // Worn neck peg is rounded and remains on the original head pivot.
                brass.Oval(V(.002f,-.119f,-.016f),V(.078f,.070f,.068f),24,14);

                // Bodice and layered velvet canopy. The front has a genuine uneven folded gap,
                // a muted lining visible inside, and a raised embroidery seam, not planar triangles.
                var wool = MeshAt("Torso",Surface.Wool);
                var inner = MeshAt("Torso",Surface.Lining);
                var edge = MeshAt("Torso",Surface.Thread);
                var metal = MeshAt("Torso",Surface.Brass);
                var baseDark = MeshAt("Torso",Surface.Cavity);
                wool.Oval(V(-.027f,.127f,-.012f), V(.194f,.187f,.139f),40,24,
                    (u,v)=>1f + .034f*Mathf.Sin(u*5f+v)*Mathf.Cos(v));
                metal.Oval(V(.003f,.257f,-.006f),V(.055f,.090f,.048f),24,14);
                edge.Tube(t=>V(-.020f+.152f*Mathf.Sin(t*2*Mathf.PI),.230f+.018f*Mathf.Cos(t*2*Mathf.PI),.003f+.106f*Mathf.Cos(t*2*Mathf.PI)),t=>.013f,40,9);
                for (int i=0; i<3;i++)
                    metal.Oval(V(-.017f,.191f-i*.058f,.127f+i*.006f),V(.020f,.020f,.010f),16,10);

                Vector3 Skirt(float u,float v,float inset)
                {
                    float a=2*Mathf.PI*u;
                    float t=v;
                    float drape=Mathf.Sin(t*Mathf.PI*.55f);
                    float pleat=1f+(.065f+.070f*t)*Mathf.Sin(10*a+.8f*t)+.024f*Mathf.Cos(17*a-.4f*t);
                    float radius=(.166f+.267f*drape)*pleat-inset;
                    float tear=Mathf.Pow(Mathf.Max(0,Mathf.Cos(a-.52f)),24)*.140f+
                               Mathf.Pow(Mathf.Max(0,Mathf.Cos(a-4.9f)),34)*.064f;
                    float hem=.025f*Mathf.Sin(7*a+.9f)+.037f*Mathf.Sin(3*a-.6f)+tear;
                    return V(-.033f+radius*Mathf.Sin(a),.101f-.317f*t+Mathf.Pow(t,4f)*hem,
                        -.019f+radius*.69f*Mathf.Cos(a));
                }
                // Grid's vertical parameter runs down rather than up; reverse outer face.
                wool.Grid((u,v)=>Skirt(u,v,0),60,15,true,true);
                inner.Grid((u,v)=>Skirt(u,v,.013f) - V(0,.006f,0),60,15,true,false);
                edge.Grid((u,v)=>Vector3.Lerp(Skirt(u,1,0),Skirt(u,1,.013f)-V(0,.006f,0),v),60,2,true,false);
                // Subtle raised hemline with irregular gaps where the cloth has ripped.
                for (int part=0;part<7;part++)
                {
                    int i=part;
                    edge.Tube(t=>Skirt((i+.12f+t*.72f)/7,.88f, -.004f),t=>.0045f,26,7);
                }
                metal.Tube(t=>{
                    float a=t*Mathf.PI*6.2f;
                    return V(-.060f+Mathf.Sin(a)*(.114f+.054f*t),-.205f-.347f*t,
                        -.009f+Mathf.Cos(a)*(.095f+.058f*t));
                },t=>.026f+.005f*t,100,14);
                baseDark.Oval(V(-.051f,-.566f,-.004f),V(.215f,.065f,.157f),40,18);
                metal.Tube(t=> {
                    float a=t*Mathf.PI*2f;
                    return V(-.05f+.173f*Mathf.Sin(a),-.558f,.129f*Mathf.Cos(a));
                },t=>.016f,48,9);
                inner.Oval(V(-.052f,-.582f,-.005f),V(.157f,.037f,.112f),28,16);
                // Backplate for the animated key. Its geometry itself is in its own child.
                metal.Oval(V(.121f,.151f,-.147f),V(.078f,.074f,.016f),24,14);

                // Opposite hands are visibly different: one intact ceramic hand, one repaired
                // with exposed bronze spring fingers and short damaged casing. Hand silhouettes
                // remain within the original actor's swept attack envelope.
                for (int sign=-1;sign<=1;sign+=2)
                {
                    int s=sign;
                    string path=s<0?"ArmL":"ArmR";
                    var cloth=MeshAt(path,Surface.Wool);
                    var shell=MeshAt(path,Surface.Biscuit);
                    var iron=MeshAt(path,Surface.Brass);
                    var dark=MeshAt(path,Surface.Cavity);
                    cloth.Oval(V(s*.037f,-.025f,.004f),V(.105f,.084f,.087f),27,16);
                    iron.Oval(V(s*.094f,-.086f,.039f),V(.049f,.052f,.049f),20,12);
                    shell.Tube(t=>V(s*(.087f+.102f*t),-.080f-.138f*t,.036f+.084f*t),
                        t=>.047f+.012f*Mathf.Sin(t*Mathf.PI),20,14);
                    if(s<0)
                    {
                        shell.Oval(V(s*.198f,-.236f,.139f),V(.070f,.070f,.044f),24,18);
                        for (int f=0;f<4;f++)
                        {
                            int finger=f;
                            shell.Tube(t=>V(s*(.168f+finger*.023f+.006f*t),-.265f-(.048f+.007f*Mathf.Sin(finger))*t,.142f+.03f*Mathf.Sin(t*Mathf.PI)),
                                t=>Mathf.Lerp(.014f,.0095f,t),12,9);
                        }
                        shell.Tube(t=>V(-.151f+.018f*t,-.219f-.046f*t,.158f+.014f*Mathf.Sin(t*Mathf.PI)),t=>.018f-.006f*t,13,9);
                    }
                    else
                    {
                        dark.Oval(V(.183f,-.216f,.119f),V(.052f,.035f,.043f),20,12);
                        iron.Tube(t=>{
                            float a=t*Mathf.PI*4.2f;
                            return V(.187f+.067f*t+.025f*Mathf.Cos(a),-.214f-.055f*t+.026f*Mathf.Sin(a),.125f+.042f*t);
                        },t=>.011f,42,10);
                        for(int f=0;f<3;f++)
                        {
                            int finger=f;
                            iron.Tube(t=>V(.238f+.019f*finger+.040f*t,-.248f-.044f*t+.008f*finger,.164f+.021f*Mathf.Sin(t*Mathf.PI)),t=>.010f-.003f*t,12,8);
                        }
                    }
                    dark.PolyTube(new[]{V(s*.123f,-.132f,.100f),V(s*.149f,-.169f,.141f),V(s*.176f,-.193f,.148f)},.0045f,6);
                }

                // The winding handle is a solid, rounded double-loop brass key. All controls
                // in the original authored Attack/Recovery clips still target Wind-up key.
                var key = MeshAt("Torso/Wind-up key",Surface.Brass);
                key.Tube(t=>V(-.040f*t,.011f,.229f-.257f*t),t=>.021f,24,12);
                key.Tube(t=>V(-.111f+.222f*t,.003f,-.004f),t=>.017f,18,11);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int s=sign;
                    key.Tube(t=>{
                        float a=2*Mathf.PI*t;
                        return V(s*.091f+.092f*Mathf.Cos(a),.006f+.066f*Mathf.Sin(a),-.012f+.008f*Mathf.Cos(a));
                    },t=>.018f+.003f*Mathf.Sin(t*Mathf.PI*2),46,12);
                }
                key.Oval(V(0,0,-.006f),V(.032f,.032f,.029f),20,14);

                int triangles=0, vertices=0, rendererCount=0;
                // Keep one renderer per moving pivot. Material submeshes preserve every
                // surface, but Unity no longer has twenty separate render/culling objects.
                foreach(var pivot in groups.GroupBy(p=>p.Key.Item1).OrderBy(g=>g.Key,StringComparer.Ordinal))
                {
                    string path=pivot.Key;
                    var parts=pivot.OrderBy(p=>p.Key.Item2).ToArray();
                    string name="Doll "+path.Replace("/","_").Replace(" ","_")+" assembled";
                    var temporary=parts.Select(p=>p.Value.Finish(name+" "+p.Key.Item2)).ToArray();
                    var combined=new Mesh{name=name};
                    combined.indexFormat=temporary.Sum(m=>m.vertexCount)>65535?IndexFormat.UInt32:IndexFormat.UInt16;
                    combined.CombineMeshes(temporary.Select(m=>new CombineInstance{mesh=m,subMeshIndex=0,transform=Matrix4x4.identity}).ToArray(),
                        false,false,false);
                    foreach(var part in temporary)Object.DestroyImmediate(part);
                    combined.RecalculateBounds();
                    var mesh=Upsert(combined,Output+name+".asset");
                    var piece=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                    piece.transform.SetParent(joints[path],false);
                    piece.GetComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=piece.GetComponent<MeshRenderer>();
                    renderer.sharedMaterials=parts.Select(p=>surfaces[p.Key.Item2]).ToArray();
                    renderer.shadowCastingMode=ShadowCastingMode.On;
                    renderer.receiveShadows=true;
                    triangles+=mesh.triangles.Length/3;
                    vertices+=mesh.vertexCount;
                    rendererCount++;
                }
                foreach(var p in rests)
                    if(p.Key.localPosition!=p.Value.Item1 || p.Key.localRotation!=p.Value.Item2 || p.Key.localScale!=p.Value.Item3)
                        throw new InvalidOperationException("An animation rest transform changed: "+p.Key.name);
                Debug.Log($"Modern Broken Doll: {rendererCount} renderers, {vertices} vertices, {triangles} triangles; original controls preserved.");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private sealed class Draft
        {
            private readonly List<Vector3> vertices=new List<Vector3>();
            private readonly List<Vector2> uvs=new List<Vector2>();
            private readonly List<int> indices=new List<int>();
            private readonly List<(int,int)> seams=new List<(int,int)>();
            private void Add(Vector3 position,Vector2 uv){vertices.Add(position);uvs.Add(uv);}
            private void Tri(int a,int b,int c)
            {
                if (Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]).sqrMagnitude<1e-14f) return;
                indices.Add(a);indices.Add(b);indices.Add(c);
            }
            internal void Grid(Func<float,float,Vector3> at,int us,int vs,bool closedU,bool reverse)
            {
                int start=vertices.Count;
                for(int v=0;v<=vs;v++)
                {
                    for(int u=0;u<=us;u++)
                        Add(at(u/(float)us,v/(float)vs),new Vector2(u/(float)us,v/(float)vs));
                    if(closedU)seams.Add((start+v*(us+1),start+v*(us+1)+us));
                }
                for(int v=0;v<vs;v++)for(int u=0;u<us;u++)
                {
                    int a=start+v*(us+1)+u,b=a+1,c=a+us+1,d=c+1;
                    if(reverse){Tri(a,c,b);Tri(b,c,d);}
                    else{Tri(a,b,c);Tri(b,d,c);}
                }
            }
            internal void Oval(Vector3 center,Vector3 radii,int us,int vs,Func<float,float,float> warp=null)
            {
                Vector3 At(float u,float v)
                {
                    float a=2*Mathf.PI*u, p=Mathf.Lerp(-Mathf.PI*.5f+.0001f,Mathf.PI*.5f-.0001f,v);
                    float w=warp?.Invoke(a,p)??1f;
                    return center + V(radii.x*Mathf.Sin(a)*Mathf.Cos(p)*w,radii.y*Mathf.Sin(p),radii.z*Mathf.Cos(a)*Mathf.Cos(p)*w);
                }
                // Screen-size geometry: the broad forehead still has 34 sectors and 21
                // rings, while tiny pegs/eyes need fewer. Analytic silhouette is unchanged.
                Grid(At,Mathf.Max(12,Mathf.RoundToInt(us*.70f)),Mathf.Max(7,Mathf.RoundToInt(vs*.70f)),true,false);
            }
            internal void Tube(Func<float,Vector3> axis,Func<float,float> radius,int steps,int sides)
            {
                steps=Mathf.Max(6,Mathf.RoundToInt(steps*.68f));
                sides=Mathf.Max(6,Mathf.RoundToInt(sides*.75f));
                // Parallel transport keeps a tube's cross section from snapping when
                // the tangent becomes vertical, including in the closed wind-up key loops.
                var rightVectors=new Vector3[steps+1];
                var sideVectors=new Vector3[steps+1];
                for(int i=0;i<=steps;i++)
                {
                    float t=i/(float)steps;
                    Vector3 tangent=(axis(Mathf.Min(1,t+.002f))-axis(Mathf.Max(0,t-.002f))).normalized;
                    if(tangent.sqrMagnitude<.01f)tangent=Vector3.forward;
                    Vector3 right=i==0?Vector3.zero:Vector3.ProjectOnPlane(rightVectors[i-1],tangent).normalized;
                    if(right.sqrMagnitude<.01f)
                        right=Vector3.Cross(Mathf.Abs(tangent.y)>.96f?Vector3.right:Vector3.up,tangent).normalized;
                    rightVectors[i]=right;sideVectors[i]=Vector3.Cross(tangent,right);
                }
                Vector3 At(float u,float t)
                {
                    int i=Mathf.Clamp(Mathf.RoundToInt(t*steps),0,steps);
                    float a=2*Mathf.PI*u;
                    return axis(t)+radius(t)*(rightVectors[i]*Mathf.Cos(a)+sideVectors[i]*Mathf.Sin(a));
                }
                Grid(At,sides,steps,true,false);
                // Close both ends with their own caps for tangible round cross-sections.
                int start=vertices.Count;
                for(int end=0;end<=1;end++)
                {
                    int offset=vertices.Count;Add(axis(end),Vector2.one*.5f);
                    for(int i=0;i<=sides;i++)Add(At(i/(float)sides,end),new Vector2(.5f+.5f*Mathf.Cos(i*2*Mathf.PI/sides),.5f+.5f*Mathf.Sin(i*2*Mathf.PI/sides)));
                    for(int i=0;i<sides;i++)
                        if(end==0)Tri(offset,offset+i+2,offset+i+1);else Tri(offset,offset+i+1,offset+i+2);
                }
            }
            internal void PolyTube(Vector3[] points,float radius,int sides)
            {
                Tube(t=>{
                    float position=Mathf.Clamp01(t)*(points.Length-1);
                    int i=Mathf.Min(points.Length-2,Mathf.FloorToInt(position));
                    return Vector3.Lerp(points[i],points[i+1],position-i);
                },t=>radius*(.86f+.14f*Mathf.Sin(t*Mathf.PI)),(points.Length-1)*7,sides);
            }
            internal Mesh Finish(string name)
            {
                var mesh=new Mesh{name=name};
                mesh.indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
                mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                var normals=mesh.normals;
                foreach(var (a,b) in seams)
                {
                    var sum=normals[a]+normals[b];
                    if(sum.sqrMagnitude>.00001f)normals[a]=normals[b]=sum.normalized;
                }
                for(int i=0;i<normals.Length;i++) if(normals[i].sqrMagnitude<.01f)normals[i]=Vector3.up;
                mesh.normals=normals;
                mesh.RecalculateTangents();mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static T Upsert<T>(T value,string path) where T:Object
        {
            var existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!existing){AssetDatabase.CreateAsset(value,path);return value;}
            EditorUtility.CopySerialized(value,existing);Object.DestroyImmediate(value);EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Material BakeSurface(Surface kind)
        {
            const int size=512;
            var baseColor=(Color)Tints[(int)kind];
            bool cloth=kind==Surface.Wool || kind==Surface.Lining || kind==Surface.Thread;
            bool metal=kind==Surface.Brass;
            float seed=31.37f+(int)kind*13.9f;
            float Height(float x,float y)
            {
                float broad=Mathf.PerlinNoise(seed+x*.013f,y*.014f+seed*.25f);
                float speck=Mathf.PerlinNoise(seed+x*.183f,y*.181f+seed*.17f);
                float fine=Mathf.PerlinNoise(x*.63f+seed,y*.61f+seed);
                float weave=.33f*Mathf.Sin(x*Mathf.PI*.5f)*Mathf.Cos(y*Mathf.PI*.5f);
                return cloth?broad*.19f+speck*.22f+weave*.31f+fine*.08f:metal?
                    broad*.35f+speck*.21f+fine*.15f:broad*.22f+speck*.13f+fine*.054f;
            }
            var rgb=new Color32[size*size];
            var normal=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float large=Mathf.PerlinNoise(seed+x*.0103f,y*.0121f+seed);
                float mottled=Mathf.PerlinNoise(x*.046f+seed*.4f,y*.037f+seed*2);
                float fleck=Mathf.PerlinNoise(seed+x*.391f,y*.398f+2.9f);
                float value=.76f+.25f*large+.17f*mottled+(fleck-.5f)*.085f;
                Color tone=baseColor*value;
                if(cloth)
                {
                    tone*=.89f+.11f*Mathf.Cos(x*Mathf.PI*.5f)*Mathf.Cos(y*Mathf.PI*.5f);
                    if(large<.36f)tone=Color.Lerp(tone,new Color(.15f,.12f,.10f),(.36f-large)*.65f);
                }
                if(kind==Surface.Biscuit && mottled<.35f)
                    tone=Color.Lerp(tone,new Color(.36f,.25f,.17f),(.35f-mottled)*.75f+(fleck>.76f?.12f:0f));
                if(metal && large>.56f)
                    tone=Color.Lerp(tone,new Color(.29f,.19f,.10f),Mathf.Clamp01((large-.56f)*.8f+mottled*.18f));
                tone.a=1;
                rgb[y*size+x]=tone;
                float scale=cloth?2.1f:metal?2.8f:1.55f;
                var n=new Vector3((Height(x-1,y)-Height(x+1,y))*scale,
                    (Height(x,y-1)-Height(x,y+1))*scale,1f).normalized;
                normal[y*size+x]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1);
            }
            Texture2D Import(string suffix,Color32[] data,bool bump)
            {
                string path=Output+kind+suffix+".png";
                var tmp=new Texture2D(size,size,TextureFormat.RGBA32,false);
                tmp.SetPixels32(data);tmp.Apply();
                File.WriteAllBytes(path,tmp.EncodeToPNG());Object.DestroyImmediate(tmp);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=bump?TextureImporterType.NormalMap:TextureImporterType.Default;
                importer.sRGBTexture=!bump;
                importer.mipmapEnabled=true;
                importer.wrapMode=TextureWrapMode.Repeat;
                importer.filterMode=FilterMode.Trilinear;
                importer.anisoLevel=4;
                importer.textureCompression=TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Broken Doll "+kind};
            material.SetTexture("_BaseMap",Import("_Albedo",rgb,false));
            material.SetTexture("_BumpMap",Import("_Normal",normal,true));
            material.EnableKeyword("_NORMALMAP");
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor",Color.black);
            material.SetColor("_BaseColor",Color.white);
            material.SetFloat("_BumpScale",cloth?.62f:.42f);
            material.SetFloat("_Metallic",metal?.55f:0f);
            material.SetFloat("_Smoothness",cloth?.13f:metal?.36f:kind==Surface.Eye?.51f:kind==Surface.Biscuit?.36f:.16f);
            return Upsert(material,Output+kind+".mat");
        }
    }
}