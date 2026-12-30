using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    internal sealed class VisibleDiningActor : IDisposable
    {
        // Same angular rate as the existing 22 degrees per 24 Hz sample check.
        private const float MaximumDegreesPerSecond = 22f * 24f;
        // The gross rise is on the actor root. The local pelvis adjustment for foot contact
        // must not drop several centimetres and rebound within a single authored frame.
        private const float MaximumLocalHipSpeed = .02f * 30f;
        private readonly Transform model, hips, head, leftArm, rightArm;
        private readonly Transform[][] arms;
        private readonly Transform[] joints;
        private readonly Quaternion[] previous;
        private readonly Surface face, clothes;
        private readonly SkinnedMeshRenderer skin;
        private readonly int blink;
        private readonly int[][] palmVertices;
        private readonly Vector3 initialWrist;
        private readonly Quaternion initialHead;
        private readonly Vector3 initialShoulders;
        private Vector3 previousHips;
        private double previousTime;
        public float MaximumArmTravel { get; private set; }
        public float MaximumHeadTurn { get; private set; }
        public float MaximumShoulderTurn { get; private set; }
        public float FlashReaction { get; private set; }
        public string Name { get; }
        private Quaternion HeadPose => Quaternion.Inverse(model.rotation) * head.rotation;
        private Vector3 ShoulderLine => model.InverseTransformDirection(leftArm.position - rightArm.position);

        public VisibleDiningActor(Transform model, string name)
        {
            this.model = model;
            Name = name;
            var bones = model.GetComponentsInChildren<Transform>(true).ToDictionary(b => b.name);
            hips = bones["Hips"];
            head = bones["Head"];
            leftArm = bones["LeftArm"];
            rightArm = bones["RightArm"];
            initialHead = HeadPose;
            initialShoulders = ShoulderLine;
            arms = new[] { "Left", "Right" }.Select(side => new[]
            {
                bones[side + "ForeArm"], bones[side + "Hand"], bones[side + "HandIndex3"],
                bones[side + "HandPinky3"], bones[side + "HandThumb3"], bones[side + "HandMiddle3"]
            }).ToArray();
            joints = new[] { "Left", "Right" }.SelectMany(side =>
                new[] { "Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot" }.Select(part => bones[side + part])).ToArray();
            previous = new Quaternion[joints.Length];
            initialWrist = model.InverseTransformPoint(arms[0][1].position);

            // Identify face and trunk triangles on an independent bind-pose copy. The same
            // triangle indices are then tested on the deformed renderers used by the camera.
            // Sonya uses the approved MPFB portrait in Intro, not FamilyV42. Use the independent bind
            // copy of the exact source skin whose real triangles are checked below.
            string neutralPath = name == "Sonya" ? "FamilyAlbumCut/Portrait/SonyaPortrait" : "FamilyV42/" + name;
            var neutral = UnityEngine.Object.Instantiate(Resources.Load<GameObject>(neutralPath));
            try
            {
                var skeleton = neutral.GetComponentsInChildren<Transform>(true).ToDictionary(b => b.name);
                var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var rest = neutral.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                skin = renderers.Single(r => r.name.StartsWith("Anatomical head", StringComparison.Ordinal));
                blink = Enumerable.Range(0, skin.sharedMesh.blendShapeCount).Single(index =>
                {
                    string shape = skin.sharedMesh.GetBlendShapeName(index);
                    return shape == "Blink" || shape.EndsWith(".Blink", StringComparison.Ordinal);
                });
                var coat = renderers.Single(r => r.name.StartsWith("Field jacket") ||
                    r.name.StartsWith("Buttoned blouse") || r.name.StartsWith("Fisherman knit") ||
                    r.name.StartsWith("Relaxed zip hoodie", StringComparison.Ordinal));
                var left = skeleton["LeftArm"].position;
                var right = skeleton["RightArm"].position;
                var center = (left + right) * .5f;
                var side = (right - left).normalized;
                float width = Vector3.Distance(left, right) * .53f;
                face = new Surface(skin, rest.Single(r => r.name == skin.name),
                    p => p.y > skeleton["Head"].position.y - .035f && Mathf.Abs(Vector3.Dot(p-center,side)) < width);
                var restSkin = rest.Single(r => r.name == skin.name);
                palmVertices = new[] { "Left", "Right" }.Select(hand =>
                    PalmSamples(restSkin, skeleton[hand + "Hand"], skeleton[hand + "HandMiddle3"])).ToArray();
                clothes = new Surface(coat, rest.Single(r => r.name == coat.name),
                    p => p.y >= skeleton["Hips"].position.y - .04f && p.y < center.y + .10f &&
                        Mathf.Abs(Vector3.Dot(p-center, side)) < width);
            }
            finally { UnityEngine.Object.Destroy(neutral); }
        }

        public void Check(double time, bool checkSurfaces)
        {
            if (time is >= 46.15 and <= 46.32 or >= 46.65 and <= 46.8)
                Assert.That(skin.GetBlendShapeWeight(blink), Is.LessThan(5f), $"{Name} eyes closed at {time:F3}s");
            if (time is >= 46.3 and <= 46.5)
                FlashReaction = Mathf.Max(FlashReaction, skin.GetBlendShapeWeight(blink));
            float interval = (float)(time - previousTime);
            if (interval > 0)
                Assert.That(Vector3.Distance(previousHips, hips.localPosition), Is.LessThan(MaximumLocalHipSpeed * interval),
                    $"{Name} local pelvis jumps at {time:F3}s");
            previousHips = hips.localPosition;
            previousTime = time;
            MaximumHeadTurn = Mathf.Max(MaximumHeadTurn, Quaternion.Angle(initialHead, HeadPose));
            MaximumShoulderTurn = Mathf.Max(MaximumShoulderTurn, Vector3.Angle(initialShoulders, ShoulderLine));
            MaximumArmTravel = Mathf.Max(MaximumArmTravel,
                Vector3.Distance(initialWrist, model.InverseTransformPoint(arms[0][1].position)));
            for (int i = 0; i < joints.Length; ++i)
            {
                Quaternion rotation = joints[i].localRotation;
                if (interval > 0)
                    Assert.That(Quaternion.Angle(previous[i], rotation), Is.LessThan(MaximumDegreesPerSecond * interval),
                        $"{Name} {joints[i].name} snaps at {time:F3}s");
                previous[i] = rotation;
            }
            if (!checkSurfaces) return;
            face.Update();
            clothes.Update();
            for (int side = 0; side < arms.Length; ++side)
            {
                var arm = arms[side];
                for (int i = 0; i < arm.Length; ++i)
                {
                    if (i == 1) continue;
                    Vector3 a = arm[1].position, b = arm[i].position;
                    bool hitFace=face.Crosses(a,b),hitClothes=clothes.Crosses(a,b);
                    Assert.That(hitFace || hitClothes, Is.False,
                        $"{Name} {arm[i].name} crosses face or clothing at {time:F3}s face={hitFace} ({face.LastHit}) clothes={hitClothes} ({clothes.LastHit}) wrist={a} endpoint={b}");
                }
                foreach (int index in palmVertices[side])
                {
                    Vector3 point = face.VertexPosition(index);
                    Assert.That(face.Crosses(arm[1].position, point) || clothes.Crosses(arm[1].position, point),
                        Is.False, $"{Name} hand surface crosses face or clothing at {time:F3}s");
                }
            }
        }

        private static int[] PalmSamples(SkinnedMeshRenderer skin, Transform wrist, Transform finger)
        {
            var mesh = new Mesh();
            try
            {
                skin.BakeMesh(mesh);
                Vector3 axis = finger.position - wrist.position;
                var hand = mesh.vertices.Select((v, index) => (point: skin.transform.TransformPoint(v), index))
                    .Where(v => Vector3.Dot(v.point - wrist.position, axis.normalized) > .015f &&
                                Vector3.Distance(v.point, wrist.position) < 1.3f * axis.magnitude).ToArray();
                Assert.That(hand.Length, Is.GreaterThan(15));
                return new[] { wrist.right, wrist.up, wrist.forward, axis.normalized }
                    .SelectMany(d => new[] { d, -d })
                    .Select(d => hand.OrderByDescending(v => Vector3.Dot(v.point - wrist.position, d)).First().index)
                    .Distinct().ToArray();
            }
            finally { UnityEngine.Object.Destroy(mesh); }
        }

        public void Dispose()
        {
            face?.Dispose();
            clothes?.Dispose();
        }

        private sealed class Surface : IDisposable
        {
            private readonly SkinnedMeshRenderer renderer;
            private readonly Mesh mesh = new Mesh();
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly int[] triangles;
            private Bounds bounds; internal string LastHit {get; private set;}

            internal Surface(SkinnedMeshRenderer renderer, SkinnedMeshRenderer rest, Func<Vector3, bool> include)
            {
                this.renderer = renderer;
                rest.BakeMesh(mesh);
                var mask = mesh.vertices.Select(p => include(rest.transform.TransformPoint(p))).ToArray();
                var indices = mesh.triangles;
                var selected = new List<int>();
                for (int i = 0; i < indices.Length; i += 3)
                {
                    if (!mask[indices[i]] || !mask[indices[i + 1]] || !mask[indices[i + 2]]) continue;
                    selected.Add(indices[i]);
                    selected.Add(indices[i + 1]);
                    selected.Add(indices[i + 2]);
                }
                triangles = selected.ToArray();
                Assert.That(triangles.Length, Is.GreaterThan(30), renderer.name);
            }

            internal void Update()
            {
                renderer.BakeMesh(mesh);
                mesh.GetVertices(vertices);
                bounds = new Bounds(vertices[triangles[0]], Vector3.zero);
                foreach (int i in triangles) bounds.Encapsulate(vertices[i]);
            }

            internal Vector3 VertexPosition(int index) => renderer.transform.TransformPoint(vertices[index]);

            internal bool Crosses(Vector3 start, Vector3 end)
            {
                LastHit=null;
                var a = renderer.transform.InverseTransformPoint(start);
                var b = renderer.transform.InverseTransformPoint(end);
                var boundsOfSegment = new Bounds(a, Vector3.zero);
                boundsOfSegment.Encapsulate(b);
                if (!bounds.Intersects(boundsOfSegment)) return false;
                Vector3 segment = b-a;
                for (int i=0; i<triangles.Length; i+=3)
                {
                    Vector3 p = vertices[triangles[i]];
                    Vector3 u = vertices[triangles[i+1]]-p, v = vertices[triangles[i+2]]-p;
                    Vector3 cross = Vector3.Cross(segment,v);
                    float det = Vector3.Dot(u,cross);
                    if (Mathf.Abs(det) < 1e-10f) continue;
                    Vector3 delta = a-p;
                    float s = Vector3.Dot(delta,cross) / det;
                    if (s < 0 || s > 1) continue;
                    Vector3 normal = Vector3.Cross(delta,u);
                    float t = Vector3.Dot(segment,normal) / det;
                    if (t < 0 || s+t > 1) continue;
                    float along = Vector3.Dot(v,normal) / det;
                    if (along > 0 && along < 1)
                    {
                        var weights=renderer.sharedMesh.boneWeights; string Weight(int id){var w=weights[id];return string.Join(",",new[]{(w.boneIndex0,w.weight0),(w.boneIndex1,w.weight1),(w.boneIndex2,w.weight2),(w.boneIndex3,w.weight3)}.Where(x=>x.Item2>.01f).Select(x=>renderer.bones[x.Item1].name+":"+x.Item2.ToString("F2")));}
                        LastHit=renderer.name+" pos="+renderer.transform.TransformPoint(a+segment*along)+" verts="+string.Join(" | ",new[]{triangles[i],triangles[i+1],triangles[i+2]}.Select(Weight)); return true;
                    }
                }
                return false;
            }
            public void Dispose() => UnityEngine.Object.Destroy(mesh);
        }
    }
}
