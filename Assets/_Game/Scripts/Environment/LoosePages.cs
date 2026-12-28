using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // One static batch per set. Seeds are local to the art and never touch gameplay RNG.
    internal static class LoosePages
    {
        // Paper should tell us what this room was for. More varied three-dimensional
        // belongings are handled separately; keep non-study rooms quiet.
        internal static int GroupBudget(string id, Vector2 size)
        {
            if (string.IsNullOrEmpty(id)) return 1;
            int byArea = Mathf.Clamp(Mathf.RoundToInt((size.x+size.y)*.19f),1,5);
            int budget = id switch
            {
                "storage-paper" or "sonya-stacks" or "ch2-static-archive" or
                "school1-locked-library" or "school1-reading-room" or "school1-records-cage" or "school1-yearbook" => 5,
                "school1-classroom" or "school1-two-blackboards" or "school1-computer-lab" or
                "school1-staff-room" or "school1-principal" or "school1-chemistry" or "school1-biology" or
                "bedroom" or "sonya-window" or "ch2-drawing-wall" or "ch2-double-bedroom" => 3,
                "school1-vestibule" or "school1-long-corridor" or "school1-returning-corridor" or
                "school1-glass-corridor" or "school1-cloakroom" or "school1-back-stairs" or
                "school1-gym" or "school1-gym-trial" or "school1-toilets" or "school1-canteen" or
                "school1-medical" or "ch2-sideways-kitchen" or "ch2-missing-water" => 1,
                _ => 2
            };
            return Mathf.Min(budget,byArea);
        }

        internal static Mesh Build(Transform parent, Mesh mesh, Material material, string id,
            Vector2 size, ReadOnlySpan<Vector4> cutouts)
        {
            if (!material || Mathf.Min(size.x,size.y) < 2) return mesh;
            if (!mesh)
            {
                var node = new GameObject("Loose pages",typeof(MeshFilter),typeof(MeshRenderer));
                node.transform.SetParent(parent,false);
                mesh = new Mesh { name = "Torn notebook leaves" };
                node.GetComponent<MeshFilter>().sharedMesh = mesh;
                var surface = node.GetComponent<MeshRenderer>();
                surface.sharedMaterial = material;
                surface.shadowCastingMode = ShadowCastingMode.Off;
            }
            else mesh.Clear();

            int seed = 43;
            unchecked
            {
                foreach (char c in id) seed = seed*31+c;
                // Floor-layout coordinates are stable across a revisit, unlike an
                // instance ID or the current gameplay RNG.
                Vector3 p = parent.parent ? parent.parent.position : parent.position;
                seed=seed*31+Mathf.RoundToInt(p.x);
                seed=seed*31+Mathf.RoundToInt(p.z);
            }
            var random = new System.Random(seed);
            float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
            int groups = GroupBudget(id,size);
            const int columns = 5, rows = 8;
            int capacity = groups*4*(columns+1)*(rows+1);
            var points = new List<Vector3>(capacity);
            var uv = new List<Vector2>(capacity);
            var indices = new List<int>(groups*4*columns*rows*6);
            int side = random.Next(4);
            // School finishes and painted lines sit above the structural floor.
            float floor = id.StartsWith("school1-",StringComparison.Ordinal) ? .055f : .012f;
            var centers = new List<Vector2>(groups);
            for (int attempt = 0; attempt < 16 && centers.Count < groups; attempt++)
            {
                // Leave both door axes and recessed corners empty.
                side = (side+1)%4;
                float sx = side < 2 ? -1 : 1, sz = side == 0 || side == 3 ? 1 : -1;
                bool lateral = (side%2 == 0) != ((attempt/4 & 1) != 0);
                float x = sx*size.x*(lateral ? .381f : Range(.19f,.32f));
                float z = sz*size.y*(!lateral ? .381f : Range(.19f,.32f));
                bool outside = false;
                foreach (var cut in cutouts)
                    if (x > cut.x-.56f && x < cut.z+.56f && z > cut.y-.56f && z < cut.w+.56f)
                        outside = true;
                if (outside || Mathf.Abs(x) < 1.25f || Mathf.Abs(z) < 1.25f) continue;
                var center = new Vector2(x,z);
                if (centers.Exists(prior => (prior-center).sqrMagnitude < .64f)) continue;
                centers.Add(center);
                float angle = Range(-180,180);
                int count = random.Next(2,5);
                for (int i = 0; i < count; i++)
                {
                    float scale = i == 0 ? Range(.19f,.27f) : Range(.06f,.15f);
                    float curl = Range(.06f,.18f);
                    float width = i == 0 ? .73f : Range(.25f,.64f);
                    float offset = .105f*i;
                    Vector3 origin = new(x+offset*sx*.5f,floor+i*.002f,z-offset*sz*.72f);
                    Quaternion rotation = Quaternion.Euler(0,angle+Range(-38,38),0);
                    int first = points.Count;
                    for (int r = 0; r <= rows; r++)
                    for (int c = 0; c <= columns; c++)
                    {
                        float u = (float)c/columns, v = (float)r/rows;
                        float tear = c == 0 ? Range(0,.1f) : 0;
                        float tip = Mathf.Max(0,(u+v-1.32f)/.68f);
                        float arch = curl*tip*tip + .018f*Mathf.Abs(2*u-1);
                        points.Add(origin+rotation*new Vector3((u-.5f+tear)*width,arch,v-.5f)*scale);
                        uv.Add(new Vector2((u+tear)*width/.73f,v));
                        if (r == 0 || c == 0) continue;
                        int d = first+r*(columns+1)+c, a = d-columns-2;
                        indices.Add(a); indices.Add(d-1); indices.Add(d);
                        indices.Add(a); indices.Add(d); indices.Add(a+1);
                    }
                }
            }
            mesh.SetVertices(points);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            if (points.Count > 0)
            {
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
            }
            return mesh;
        }
    }
}
