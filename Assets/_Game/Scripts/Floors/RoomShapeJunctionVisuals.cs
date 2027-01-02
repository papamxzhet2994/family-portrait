using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    // Geometry-only join treatment for CHILDHOOD I and II shaped rooms. The original
    // modular colliders intentionally overlap for a continuous physical boundary.
    // Only the rendered terminal cross-sections are mitred, leaving the transforms,
    // doors, frame, room footprint, floor, and collision unchanged.
    internal sealed class RoomShapeJunctionVisuals : MonoBehaviour
    {
        private readonly List<Mesh> owned = new();
        private readonly struct End
        {
            public readonly Vector3 Point, Along, Other;
            public End(Vector3 point, Vector3 along, Vector3 other)
            { Point = point; Along = along; Other = other; }
        }

        internal static void Fit(Transform walls, Transform returns, Vector4[] cuts, float halfX, float halfZ, float thickness)
        {
            var ends = new Dictionary<Transform, List<End>>();
            float h = thickness * .5f;
            foreach (var cut in cuts)
            {
                bool west = cut.x < 0f, north = cut.y > 0f;
                Vector3 outwardX = west ? Vector3.left : Vector3.right;
                Vector3 outwardZ = north ? Vector3.forward : Vector3.back;
                float innerX = (west ? cut.z : cut.x) + outwardX.x * h;
                float innerZ = (north ? cut.y : cut.w) + outwardZ.z * h;
                float outerX = outwardX.x * (halfX + h), outerZ = outwardZ.z * (halfZ + h);
                // The two returns share a convex corner inside the playable floor.
                Join(new Vector3(innerX,0,innerZ), outwardX, outwardZ, returns, returns);
                // At each outer connection the original straight wall turns into the recess.
                Join(new Vector3(outerX,0,innerZ), -outwardX, -outwardZ, returns, walls.Find(west ? "West" : "East"));
                Join(new Vector3(innerX,0,outerZ), -outwardZ, -outwardX, returns, walls.Find(north ? "North" : "South"));
            }
            if (ends.Count == 0) return;
            var owner = walls.gameObject.AddComponent<RoomShapeJunctionVisuals>();
            foreach (var pair in ends)
            {
                foreach (var filter in pair.Key.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!filter.sharedMesh || !filter.sharedMesh.isReadable)
                        continue; // Never mutate the imported prefab or a non-readable third-party mesh.
                    if (filter.name is not ("WallStraight Mesh" or "WallPlinth Mesh" or "Baseboard Mesh"))
                        continue;
                    owner.Mitre(walls, filter, pair.Value);
                }
            }

            void Join(Vector3 point, Vector3 a, Vector3 b, Transform groupA, Transform groupB)
            {
                var first = Terminal(groupA, point, a);
                var second = Terminal(groupB, point, b);
                if (!first || !second || first == second) return;
                Add(first, new End(point,a,b));
                Add(second, new End(point,b,a));
            }
            void Add(Transform module, End end)
            {
                if (!ends.TryGetValue(module, out var list)) ends[module] = list = new List<End>(2);
                list.Add(end);
            }
            Transform Terminal(Transform group, Vector3 point, Vector3 along)
            {
                if (!group) return null;
                Transform result = null;
                float best = .45f; // source end faces can reach past the centre line by .22m.
                foreach (Transform child in group)
                {
                    if (!child.gameObject.activeSelf || child.name is not ("WallStraight" or "WallStraightCut") ||
                        !child.TryGetComponent<BoxCollider>(out var box)) continue;
                    Vector3 axis = walls.InverseTransformVector(child.TransformVector(Vector3.right));
                    if (axis.sqrMagnitude < .000001f || Mathf.Abs(Vector3.Dot(axis.normalized,along)) < .999f) continue;
                    Vector3 delta = walls.InverseTransformPoint(child.TransformPoint(box.center)) - point;
                    delta.y = 0f;
                    float distance = Vector3.Dot(delta,along);
                    if (distance <= 0f || (delta-along*distance).sqrMagnitude > .0009f) continue;
                    float error = Mathf.Abs(distance - axis.magnitude*box.size.x*.5f);
                    if (error >= best) continue;
                    best = error; result = child;
                }
                return result;
            }
        }

        private void Mitre(Transform walls, MeshFilter filter, List<End> ends)
        {
            Mesh source = filter.sharedMesh;
            Matrix4x4 toWall = walls.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            Matrix4x4 fromWall = toWall.inverse;
            var vertices = source.vertices;
            var normals = source.normals;
            var tangents = source.tangents;
            bool hasNormals = normals.Length == vertices.Length;
            bool hasTangents = tangents.Length == vertices.Length;
            if (vertices.Length == 0) return;
            // Each end is a shear toward the neighbouring wall. All vertices on
            // the old endpoint lie on dot(Along - Other, p - Point) == 0 afterwards.
            // Opposite endpoints remain fixed, preserving the original tile/UV cadence.
            for (int j = 0; j < ends.Count; ++j)
            {
                End end = ends[j];
                float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
                foreach (Vector3 v in vertices)
                {
                    float t = Vector3.Dot(toWall.MultiplyPoint3x4(v)-end.Point,end.Along);
                    lo = Mathf.Min(lo,t); hi = Mathf.Max(hi,t);
                }
                float span = hi-lo;
                if (span < .001f) continue;
                for (int i = 0; i < vertices.Length; ++i)
                {
                    Vector3 point = toWall.MultiplyPoint3x4(vertices[i]);
                    Vector3 delta = point-end.Point;
                    float t = Vector3.Dot(delta,end.Along), q = Vector3.Dot(delta,end.Other);
                    float w = Mathf.Clamp01((hi-t)/span);
                    float shift = q-lo;
                    // Analytic Jacobian of p' = p + Along * w(t)*(q-lo).
                    // Transform the original normal and tangent rather than smoothing
                    // hard bevels or changing the authored UV seams.
                    Vector3 gradient = end.Other*w - end.Along*(shift/span);
                    float determinant = 1f + Vector3.Dot(end.Along,gradient);
                    vertices[i] = fromWall.MultiplyPoint3x4(point+end.Along*(w*shift));
                    if (Mathf.Abs(determinant) < .02f) continue;
                    if (hasNormals)
                    {
                        Vector3 n = fromWall.transpose.MultiplyVector(normals[i]).normalized;
                        n -= gradient*(Vector3.Dot(end.Along,n)/determinant);
                        normals[i] = toWall.transpose.MultiplyVector(n).normalized;
                    }
                    if (hasTangents)
                    {
                        Vector4 original = tangents[i];
                        Vector3 v = toWall.MultiplyVector(new Vector3(original.x,original.y,original.z));
                        v += end.Along*Vector3.Dot(gradient,v);
                        v = fromWall.MultiplyVector(v);
                        if (hasNormals) v = Vector3.ProjectOnPlane(v,normals[i]);
                        v.Normalize();
                        tangents[i] = new Vector4(v.x,v.y,v.z,original.w);
                    }
                }
            }
            Mesh mesh = Instantiate(source);
            mesh.name = source.name + " · mitred junction";
            mesh.hideFlags = HideFlags.DontSave;
            mesh.vertices = vertices;
            if (hasNormals) mesh.normals = normals; else mesh.RecalculateNormals();
            if (hasTangents) mesh.tangents = tangents; else if (mesh.uv.Length == vertices.Length) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
            owned.Add(mesh);
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in owned)
                if (mesh)
                {
                    if (Application.isPlaying) Destroy(mesh);
                    else DestroyImmediate(mesh);
                }
            owned.Clear();
        }
    }
}
