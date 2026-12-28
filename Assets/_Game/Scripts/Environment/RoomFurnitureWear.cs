using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // One static lit layer of actual edge wear, not damage planes or gameplay props.
    // The school native room mesh is readable; use its own tabletop triangles so
    // rotated desks, resized shells and Tetris cutouts need no guessed positions.
    [ExecuteAlways, DisallowMultipleComponent]
    internal sealed class RoomFurnitureWear : MonoBehaviour
    {
        private Mesh generated;
        private const string Marker = "Room furniture wear";
        private const string MaterialPath = "Furniture exposed veneer";
        private const int MaxProps = 20;
        private const int MaxChipsPerProp = 3;

        private sealed class PatchEdge
        {
            internal Vector3 a, b, opposite, normal;
            internal int count;
            internal float Length => Vector3.Distance(a,b);
        }
        private sealed class Surface
        {
            internal Bounds box;
            internal readonly Dictionary<(Vector3Int,Vector3Int),PatchEdge> edges = new();
        }

        internal static void Build(Transform parent, string id, Vector2 size,
            ReadOnlySpan<Vector4> cutouts)
        {
            if (!parent || !parent.parent || id == null ||
                !id.StartsWith("school1-", StringComparison.Ordinal) ||
                id == "school1-assembly-hall") return;
            var material = Resources.Load<Material>(MaterialPath);
            if (!material) return;
            var existing = parent.Find(Marker);
            var room = parent.parent;
            MeshFilter filter = null;
            foreach (var f in room.GetComponentsInChildren<MeshFilter>(true))
                if (f.name == "School architecture and furniture" && f.sharedMesh && f.sharedMesh.isReadable)
                { filter = f; break; }
            if (!filter) return;
            var source = filter.sharedMesh;
            var sourceRenderer = filter.GetComponent<MeshRenderer>();
            if (!sourceRenderer) return;

            var surfaces = new List<Surface>(MaxProps);
            foreach (var solid in room.GetComponentsInChildren<BoxCollider>(true))
            {
                if (surfaces.Count >= MaxProps) break;
                if (!Selected(solid.name) || solid.isTrigger || !solid.enabled) continue;
                // Collider.bounds is empty on an inactive prewarmed room.
                Matrix4x4 m = parent.worldToLocalMatrix * solid.transform.localToWorldMatrix;
                var b = new Bounds(m.MultiplyPoint3x4(solid.center), Vector3.zero);
                Vector3 extents = solid.size*.5f;
                for (int i=0;i<8;i++)
                    b.Encapsulate(m.MultiplyPoint3x4(solid.center+Vector3.Scale(extents,
                        new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
                if (b.size.y < .22f || b.size.x < .22f || b.size.z < .22f) continue;
                surfaces.Add(new Surface { box=b });
            }

            var v = source.vertices;
            var normals = source.normals;
            if (normals.Length != v.Length) return;
            var local = parent.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            // Do not touch material instances, index streams or collision shape.
            for (int i=0;i<v.Length;i++) v[i]=local.MultiplyPoint3x4(v[i]);
            var mats=sourceRenderer.sharedMaterials;
            for (int sm=0;sm<Mathf.Min(mats.Length,source.subMeshCount);sm++)
            {
                var mat=mats[sm];
                if (!mat || (mat.name!="wood" && mat.name!="varnish")) continue;
                int[] tri=source.GetTriangles(sm);
                for (int i=0;i+2<tri.Length;i+=3)
                {
                    int ia=tri[i], ib=tri[i+1], ic=tri[i+2];
                    if (local.MultiplyVector(normals[ia]+normals[ib]+normals[ic]).normalized.y < .84f) continue;
                    Vector3 a=v[ia],b=v[ib],c=v[ic];
                    var n=Vector3.Cross(b-a,c-a);
                    if (n.sqrMagnitude < 1e-10f) continue;
                    n.Normalize(); if (n.y<0) n=-n;
                    if (n.y<.85f) continue;
                    Vector3 mid=(a+b+c)/3f;
                    foreach (var s in surfaces)
                    {
                        Bounds box=s.box;
                        if (mid.y < box.max.y-.095f || mid.y > box.max.y+.06f ||
                            !NearTop(a,box) || !NearTop(b,box) || !NearTop(c,box)) continue;
                        Add(s,a,b,c,n); Add(s,b,c,a,n); Add(s,c,a,b,n);
                    }
                }
            }

            var vertices = new List<Vector3>(MaxProps*MaxChipsPerProp*6);
            var ns = new List<Vector3>(vertices.Capacity);
            var indices = new List<int>(MaxProps*MaxChipsPerProp*12);
            int seed=811; unchecked { foreach(char c in id) seed=seed*31+c; }
            var random=new System.Random(seed);
            foreach(var s in surfaces)
            {
                // Shared, coplanar top edges occur twice and are not exposed.
                var exposed=new List<PatchEdge>();
                foreach(var e in s.edges.Values)
                    if(e.count==1 && e.Length>.075f) exposed.Add(e);
                exposed.Sort((a,b)=>b.Length.CompareTo(a.Length));
                int number=0;
                foreach(var edge in exposed)
                {
                    if(number>=MaxChipsPerProp) break;
                    // Select long exterior edges close to a projected furniture corner,
                    // avoid interior seams and never paint across a top triangulation.
                    Vector3 edgeMid=(edge.a+edge.b)*.5f;
                    var box=s.box;
                    float dist=Mathf.Min(Mathf.Min(Mathf.Abs(edgeMid.x-box.min.x),Mathf.Abs(edgeMid.x-box.max.x)),
                        Mathf.Min(Mathf.Abs(edgeMid.z-box.min.z),Mathf.Abs(edgeMid.z-box.max.z)));
                    if(dist>.17f) continue;
                    if(Chip(edge,random,vertices,ns,indices,cutouts,size)) number++;
                }
            }

            if (vertices.Count==0)
            {
                if(existing && existing.TryGetComponent<RoomFurnitureWear>(out var old) && old.generated)
                    old.generated.Clear();
                return;
            }
            RoomFurnitureWear owner;
            if(existing)
                owner=existing.GetComponent<RoomFurnitureWear>();
            else
            {
                var child=new GameObject(Marker,typeof(MeshFilter),typeof(MeshRenderer));
                child.transform.SetParent(parent,false);
                owner=child.AddComponent<RoomFurnitureWear>();
                child.GetComponent<MeshRenderer>().sharedMaterial=material;
                child.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                child.GetComponent<MeshRenderer>().receiveShadows=true;
            }
            if(!owner) return;
            if(!owner.generated)
            {
                owner.generated=new Mesh { name="Exposed furniture corner veneer",hideFlags=HideFlags.DontSave };
                owner.GetComponent<MeshFilter>().sharedMesh=owner.generated;
            }
            else owner.generated.Clear();
            owner.generated.SetVertices(vertices);
            owner.generated.SetNormals(ns);
            owner.generated.SetTriangles(indices,0);
            owner.generated.RecalculateBounds();
        }

        private static bool Selected(string name) =>
            name is "School prop: teacher-desk" or "School prop: double-desk" or
            "School prop: pupil-desk" or "School prop: gym-balance-bench" or
            "School prop: tall-cupboard" or "School prop: glass-cupboard" or
            "School prop: library-shelf" or "School prop: library-cart" or
            "School prop: workshop-vice-bench" or "School prop: lectern";

        private static bool NearTop(Vector3 p,Bounds b) =>
            p.x>=b.min.x-.045f && p.x<=b.max.x+.045f &&
            p.z>=b.min.z-.045f && p.z<=b.max.z+.045f &&
            p.y>=b.max.y-.12f && p.y<=b.max.y+.065f;

        private static Vector3Int Key(Vector3 p) => new(
            Mathf.RoundToInt(p.x*10000),Mathf.RoundToInt(p.y*10000),Mathf.RoundToInt(p.z*10000));

        private static bool Before(Vector3Int a,Vector3Int b) =>
            a.x<b.x || (a.x==b.x && (a.y<b.y || (a.y==b.y && a.z<b.z)));

        private static void Add(Surface s,Vector3 a,Vector3 b,Vector3 opposite,Vector3 normal)
        {
            var ka=Key(a); var kb=Key(b);
            var key=Before(ka,kb)?(ka,kb):(kb,ka);
            if(s.edges.TryGetValue(key,out var edge)) edge.count++;
            else s.edges.Add(key,new PatchEdge{a=a,b=b,opposite=opposite,normal=normal,count=1});
        }

        private static bool Chip(PatchEdge edge,System.Random rng,List<Vector3> v,
            List<Vector3> normals,List<int> indices,ReadOnlySpan<Vector4> holes,Vector2 size)
        {
            // Rough polygon wholly inside the original top triangle. Thin patch
            // follows the actual plane rather than floating over a rotated box.
            Vector3 a=edge.a,b=edge.b,c=edge.opposite;
            if(rng.Next(2)==0) (a,b)=(b,a);
            float len=edge.Length;
            float altitude=Vector3.Cross(b-a,c-a).magnitude/len;
            if(altitude<.035f) return false;
            float along=Mathf.Min(.18f,len*.46f);
            float t0=.05f,t1=t0+along/len;
            float width=Mathf.Min(.032f+(float)rng.NextDouble()*.016f,altitude*.24f);
            Vector3 P(float t,float depth)=>Vector3.Lerp(Vector3.Lerp(a,b,t),c,depth/altitude)
                +edge.normal*.0016f;
            Vector3[] patch={P(t0,.003f),P(t1,.003f),P(t1-.03f,width*.38f),
                P(Mathf.Lerp(t0,t1,.70f),width),P(Mathf.Lerp(t0,t1,.30f),width*.56f),P(t0+.025f,width*.22f)};
            foreach(var p in patch)
            {
                if(Mathf.Abs(p.x)>size.x*.5f+.01f || Mathf.Abs(p.z)>size.y*.5f+.01f) return false;
                foreach(var h in holes)
                    if(p.x>h.x && p.x<h.z && p.z>h.y && p.z<h.w) return false;
            }
            int first=v.Count; v.AddRange(patch);
            for(int i=0;i<patch.Length;i++) normals.Add(edge.normal);
            for(int i=1;i<patch.Length-1;i++)
            {
                indices.Add(first);
                if(Vector3.Dot(Vector3.Cross(patch[i]-patch[0],patch[i+1]-patch[0]),edge.normal)>0)
                { indices.Add(first+i); indices.Add(first+i+1); }
                else { indices.Add(first+i+1); indices.Add(first+i); }
            }
            return true;
        }

        private void OnDestroy()
        {
            if(!generated) return;
            if(Application.isPlaying) Destroy(generated); else DestroyImmediate(generated);
        }
    }
}
