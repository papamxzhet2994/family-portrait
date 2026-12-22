using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    // Bakes the actor's second beat into the existing Legacy clips. No runtime
    // component, separate clock, pose stacking or additional render pass.
    internal sealed class ClassicPoseImporter : AssetPostprocessor
    {
        private const string Art = "Assets/_Game/Floors/ChildhoodI/ClassicArt/";
        private const string DataPath = Art + "Editor/ClassicPosePhrases.json";
        private const string ScriptPath = Art + "Editor/ClassicPoseImporter.cs";
        private const string OptIn = "FP.ClassicPose.1";

        [Serializable] private sealed class Book { public Role[] roles; }
        [Serializable] private sealed class Role
        {
            public string name;
            public float[] step, idle, timing;
            public Joint[] joints;
        }
        [Serializable] private sealed class Joint
        {
            public string name;
            public float lag;
            public float[] idle, step, gather, contact, recoil;
        }

        // Each group contains either four quaternion components or three Euler
        // components. Default values come from the bind pose for constant axes.
        private sealed class Group
        {
            public string path, prefix;
            public Transform bone;
            public Joint joint;
            public readonly AnimationCurve[] curves = new AnimationCurve[4];
            public bool QuaternionCurves => prefix == "m_LocalRotation";
        }

        private string RoleName()
        {
            if (assetImporter.userData != OptIn || !assetPath.StartsWith(Art, StringComparison.Ordinal))
                return null;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (assetPath != Art + name + ".fbx") return null;
            switch (name)
            {
                case "Whisper": case "Watcher": case "Toy":
                case "Crawler": case "Mockery": case "Tantrum": return name;
                default: return null;
            }
        }

        private void OnPreprocessModel()
        {
            if (RoleName() == null) return;
            // Only the six opt-in assets depend on these files. Changing either
            // asset invalidates their cached imports without an editor-startup
            // ReimportAll/SaveAndReimport loop.
            context.DependsOnSourceAsset(DataPath);
            context.DependsOnSourceAsset(ScriptPath);
        }

        private Book book;

        private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            string actor = RoleName();
            if (actor == null || clip.length <= 0f) return;
            string state = clip.name;
            int pipe = state.LastIndexOf('|');
            if (pipe >= 0) state = state.Substring(pipe + 1);
            switch (state)
            {
                case "Idle": case "Chase": case "Reposition": case "Telegraph":
                case "Attack": case "Recovery": case "Hurt": break;
                default: return; // especially Death: lethal hit is still an instant rupture.
            }
            // The optional acting pass must never make the original rig fail to import.
            // Prepare and validate everything before changing the clip.
            try
            {
                BakeClip(root, clip, actor, state);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Classic pose accent skipped for " + actor + "/" + state + ": " + ex.Message);
            }
        }

        private void BakeClip(GameObject root, AnimationClip clip, string actor, string state)
        {
            book ??= JsonUtility.FromJson<Book>(File.ReadAllText(Path.Combine(Application.dataPath, DataPath.Substring(7))));
            var role = Array.Find(book.roles, r => r.name == actor);
            if (role == null) throw new InvalidDataException("Missing classic pose sheet for " + actor);

            var groups = new Dictionary<string, Group>();
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                if (b.type != typeof(Transform) || string.IsNullOrEmpty(b.path)) continue;
                int dot = b.propertyName.LastIndexOf('.');
                if (dot < 0 || dot + 2 != b.propertyName.Length) continue;
                string prefix = b.propertyName.Substring(0, dot);
                if (prefix != "m_LocalRotation" && prefix != "localEulerAnglesRaw" &&
                    prefix != "localEulerAnglesBaked" && prefix != "localEulerAngles") continue;
                int axis = "xyzw".IndexOf(b.propertyName[dot + 1]);
                if (axis < 0 || (prefix != "m_LocalRotation" && axis == 3)) continue;
                string nodeName = b.path.Substring(b.path.LastIndexOf('/') + 1);
                var joint = Array.Find(role.joints, j => j.name == nodeName);
                if (joint == null) continue;
                if (!groups.TryGetValue(b.path, out var group))
                {
                    group = new Group { path = b.path, prefix = prefix, joint = joint, bone = root.transform.Find(b.path) };
                    groups.Add(b.path, group);
                }
                // Do not mix Euler hints with true quaternion bindings.
                if (group.prefix == prefix)
                    group.curves[axis] = AnimationUtility.GetEditorCurve(clip, b);
            }

            var bindings = new List<EditorCurveBinding>();
            var baked = new List<AnimationCurve>();
            int samples = Mathf.Max(2, Mathf.RoundToInt(clip.length * clip.frameRate) + 1);
            var modified = new HashSet<string>();
            foreach (var g in groups.Values)
            {
                if (!modified.Add(g.joint.name) || g.bone == null)
                    throw new InvalidDataException("Missing or ambiguous joint " + g.joint.name + " on " + actor);
            }
            if (modified.Count != role.joints.Length)
                throw new InvalidDataException(actor + "/" + state + " did not match all authored joints; check FBX binding paths.");
            foreach (var g in groups.Values)
                BakeJoint(g, role, state, samples, clip.length, bindings, baked);
            AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), baked.ToArray());
        }

        private static void BakeJoint(Group g, Role role, string state, int samples, float length,
            List<EditorCurveBinding> bindings, List<AnimationCurve> baked)
        {
            int dimensions = g.QuaternionCurves ? 4 : 3;
            var values = new float[dimensions, samples];
            Quaternion bind = g.bone ? g.bone.localRotation : Quaternion.identity;
            Vector3 bindEuler = bind.eulerAngles;
            Quaternion previous = Quaternion.identity;
            float dt = length / (samples - 1);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / (samples - 1);
                float time = t * length;
                Vector3 angles = Offset(role, g.joint, state, t);
                float V(int axis, float fallback) => g.curves[axis] != null ? g.curves[axis].Evaluate(time) : fallback;
                if (g.QuaternionCurves)
                {
                    var q = new Quaternion(V(0, bind.x), V(1, bind.y), V(2, bind.z), V(3, bind.w)).normalized;
                    q = (q * Quaternion.Euler(angles)).normalized;
                    if (i > 0 && Quaternion.Dot(q, previous) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    previous = q;
                    for (int a = 0; a < dimensions; a++) values[a, i] = q[a];
                }
                else
                {
                    // Preserve the importer's own Euler representation and
                    // unwrapped values rather than converting via 0..360.
                    for (int a = 0; a < dimensions; a++) values[a, i] = V(a, bindEuler[a]) + angles[a];
                }
            }

            for (int a = 0; a < dimensions; a++)
            {
                var keys = new Keyframe[samples];
                for (int i = 0; i < samples; i++)
                {
                    int p = Mathf.Max(0, i - 1), n = Mathf.Min(samples - 1, i + 1);
                    float slope = (values[a, n] - values[a, p]) / ((n - p) * dt);
                    keys[i] = new Keyframe(i == samples - 1 ? length : i * dt, values[a, i], slope, slope);
                }
                bindings.Add(EditorCurveBinding.FloatCurve(g.path, typeof(Transform), g.prefix + "." + "xyzw"[a]));
                baked.Add(new AnimationCurve(keys));
            }
        }

        private static Vector3 V(float[] xyz) => new Vector3(xyz[0], xyz[1], xyz[2]);
        private static float Ease(float a, float b, float t)
        {
            float u = Mathf.Clamp01((t - a) / (b - a));
            return u * u * (3f - 2f * u);
        }
        private static float Beat(float[] points, float t)
        {
            for (int i = 2; i < points.Length; i += 2)
                if (t <= points[i]) return Mathf.LerpUnclamped(points[i - 1], points[i + 1], Ease(points[i - 2], points[i], t));
            return points[points.Length - 1];
        }
        private static Vector3 Offset(Role role, Joint j, string state, float t)
        {
            if (state == "Idle" || state == "Chase" || state == "Reposition")
            {
                bool idle = state == "Idle", reverse = state == "Reposition";
                float phase = Mathf.Repeat((reverse ? -t : t) - j.lag, 1f);
                return V(idle ? j.idle : j.step) * Beat(idle ? role.idle : role.step, phase) * (reverse ? .65f : 1f);
            }
            // Stagger shoulders/elbows, but all clips meet at the same endpoint.
            t = Mathf.Clamp01(t - j.lag * 4f * t * (1f - t));
            float[] rhythm = role.timing;
            switch (state)
            {
                case "Telegraph": return V(j.gather) * Ease(rhythm[0], rhythm[1], t);
                case "Attack":
                    float release = Ease(0f, rhythm[2], t), recoil = Ease(rhythm[3], rhythm[4], t);
                    return V(j.gather) * (1f - release) + V(j.contact) * (release * (1f - recoil))
                        + V(j.recoil) * (recoil * (1f - .55f * Ease(rhythm[4], 1f, t)));
                case "Recovery": return V(j.recoil) * (.45f * (1f - Ease(0f, .8f, t)));
                case "Hurt":
                    return V(j.recoil) * (Ease(0f, .20f, t) * (1f - Ease(.28f, .92f, t)));
                default: return Vector3.zero;
            }
        }
    }
}
