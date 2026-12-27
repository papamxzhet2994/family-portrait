using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    // One temporary skin for the entire broken silhouette. Each triangle moves with
    // exactly one joint, even at seams. The source rig and imported mesh stay intact.
    internal sealed class BossFragments
    {
        private const int Pieces = 24;
        private readonly Transform[] joints = new Transform[Pieces];
        private readonly Vector3[] pivots = new Vector3[Pieces];
        private readonly Vector3[] landing = new Vector3[Pieces];
        private readonly float[] travel = new float[Pieces];
        private readonly Mesh skin = new() { name = "Final pose / fracture" };
        private GameObject holder;
        internal Vector3? Center { get; }

        internal BossFragments(Transform owner, Transform body, Vector3 origin, Bounds room, float force)
        {
            var live = body.GetComponentInChildren<SkinnedMeshRenderer>();
            Material[] materials;
            Matrix4x4 toWorld;
            if (live && live.sharedMesh)
            {
                live.BakeMesh(skin, false);
                toWorld = live.localToWorldMatrix;
                materials = live.sharedMaterials;
            }
            else
            {
                // Puppet Master consists of separate carved pieces sharing one vertex paint material.
                var parts = body.GetComponentsInChildren<MeshFilter>();
                var group = new List<CombineInstance>(parts.Length);
                Material paint = null;
                foreach (var part in parts)
                {
                    if (!part.sharedMesh || !part.sharedMesh.isReadable ||
                        !part.TryGetComponent<MeshRenderer>(out var view) || !view.enabled) continue;
                    if (!paint) paint = view.sharedMaterial;
                    if (view.sharedMaterial != paint) continue;
                    group.Add(new CombineInstance { mesh = part.sharedMesh, transform = part.transform.localToWorldMatrix });
                }
                if (group.Count == 0) return;
                skin.indexFormat = IndexFormat.UInt32;
                skin.CombineMeshes(group.ToArray());
                materials = new[] { paint };
                toWorld = Matrix4x4.identity;
            }

            var points = skin.vertices;
            if (points.Length == 0) return;
            holder = new GameObject("Breaking silhouette");
            holder.transform.SetParent(owner, false);
            var viewSkin = holder.AddComponent<SkinnedMeshRenderer>();
            var local = holder.transform.worldToLocalMatrix * toWorld;
            var bounds = new Bounds(local.MultiplyPoint3x4(points[0]), Vector3.zero);
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = local.MultiplyPoint3x4(points[i]);
                bounds.Encapsulate(points[i]);
            }
            Center = holder.transform.TransformPoint(bounds.center);
            var vertices = new List<Vector3>(points.Length);
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var colors = new List<Color32>();
            var weights = new List<BoneWeight>(points.Length);
            var split = new Dictionary<int, int>(points.Length);
            var sourceNormals = skin.normals;
            var sourceUV = skin.uv;
            var sourcePaint = skin.colors32;
            var normalTransform = local.inverse.transpose;
            var counts = new int[Pieces];
            var indices = new int[skin.subMeshCount][];
            for (int part = 0; part < indices.Length; part++)
            {
                var triangles = indices[part] = skin.GetTriangles(part);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 middle = (points[triangles[i]] + points[triangles[i+1]] + points[triangles[i+2]]) / 3f;
                    Vector3 q = bounds.ClosestPoint(middle) - bounds.center;
                    // Jog the cut planes so the cloth tears along an uneven diagonal.
                    int x = Cell(q.x + q.y*.18f, bounds.size.x, 3);
                    int y = Cell(q.y - q.z*.27f, bounds.size.y, 4);
                    int z = Cell(q.z + q.x*.24f, bounds.size.z, 2);
                    int piece = x + 3*y + 12*z;
                    for (int corner = i; corner < i+3; corner++)
                    {
                        int id = triangles[corner];
                        int key = id*Pieces + piece;
                        if (!split.TryGetValue(key, out int index))
                        {
                            split.Add(key, index = vertices.Count);
                            vertices.Add(points[id]);
                            if (sourceNormals.Length > 0) normals.Add(normalTransform.MultiplyVector(sourceNormals[id]).normalized);
                            if (sourceUV.Length > 0) uv.Add(sourceUV[id]);
                            if (sourcePaint.Length > 0) colors.Add(sourcePaint[id]);
                            weights.Add(new BoneWeight { boneIndex0 = piece, weight0 = 1f });
                            pivots[piece] += points[id];
                            counts[piece]++;
                        }
                        triangles[corner] = index;
                    }
                }
            }

            skin.Clear(false);
            if (vertices.Count > 65535) skin.indexFormat = IndexFormat.UInt32;
            skin.SetVertices(vertices);
            if (normals.Count > 0) skin.SetNormals(normals);
            if (uv.Count > 0) skin.SetUVs(0, uv);
            if (colors.Count > 0) skin.SetColors(colors);
            skin.subMeshCount = indices.Length;
            for (int part = 0; part < indices.Length; part++) skin.SetTriangles(indices[part], part, false);
            if (normals.Count == 0) skin.RecalculateNormals();
            if (uv.Count > 0) skin.RecalculateTangents();

            var bind = new Matrix4x4[Pieces];
            for (int i = 0; i < Pieces; i++)
            {
                pivots[i] /= Mathf.Max(1, counts[i]);
                var joint = joints[i] = new GameObject("Fragment").transform;
                joint.SetParent(holder.transform, false);
                joint.localPosition = pivots[i];
                bind[i] = Matrix4x4.Translate(-pivots[i]);
                var at = joint.position;
                var dir = Vector3.ProjectOnPlane(at - origin, Vector3.up).normalized;
                dir = (dir + Quaternion.Euler(0, i*137.51f, 0) * Vector3.forward * .67f).normalized;
                float variation = .5f + .5f*Mathf.Sin(3.71f*i);
                travel[i] = .52f + .22f*variation + .07f*Mathf.Clamp01(at.y - origin.y);
                landing[i] = BossFinale.InRoom(at + dir * (force * (1.14f + 1.7f*variation)), room, origin.y + .1f);
                pivots[i] = at;
            }
            skin.bindposes = bind;
            skin.boneWeights = weights.ToArray();
            skin.RecalculateBounds();
            viewSkin.sharedMaterials = materials;
            viewSkin.bones = joints;
            viewSkin.rootBone = holder.transform;
            viewSkin.sharedMesh = skin;
            viewSkin.localBounds = new Bounds(bounds.center, Vector3.one * 14f);
            viewSkin.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static int Cell(float p, float extent, int n) =>
            Mathf.Clamp(Mathf.FloorToInt(n*(.5f + p/Mathf.Max(.001f,extent))), 0, n-1);

        internal void Draw(float age)
        {
            if (!holder) return;
            for (int i = 0; i < Pieces; i++)
            {
                float t = Mathf.Clamp01(age/travel[i]);
                float arc = 4*t*(1-t);
                var at = Vector3.Lerp(pivots[i], landing[i], t*(1.55f-.55f*t));
                at.y = Mathf.Lerp(pivots[i].y, landing[i].y, t) + arc*(.38f + .16f*(i%5));
                var joint = joints[i];
                joint.position = at;
                joint.localRotation = Quaternion.Euler(t*(115+31*(i%6)), t*(i%2 == 0 ? 190 : -215), t*(i%7-3)*64);
                joint.localScale = Vector3.one * Mathf.Max(.001f, 1-Mathf.SmoothStep(0,1,(t-.09f)/.91f));
            }
        }

        internal void Release()
        {
            if (holder) Object.Destroy(holder);
            if (skin) Object.Destroy(skin);
        }
    }
}
