using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    // Character-space controls are separate from animation tracks and from the FBX bind transforms.
    internal sealed class FoeRig
    {
        private readonly struct Joint
        {
            public readonly Transform Pivot;
            public readonly Quaternion Rest;
            public Joint(Transform pivot) { Pivot = pivot; Rest = pivot.localRotation; }
        }

        private readonly Dictionary<string, Joint> joints = new();
        internal readonly Transform Root;
        private readonly Vector3 leftSole, rightSole;
        private struct Pose
        {
            public Transform Joint;
            public Quaternion Rotation, Lead;
            public Vector3 Position;
            public bool Follows;
        }
        private readonly Pose[] poses;
        private readonly Transform steering;
        private float lastPose = float.NegativeInfinity;
        private float facing, angularVelocity;

        internal FoeRig(Transform root, string steeringJoint = null, bool includeNamedHinges = false)
        {
            Root = root;
            var controls = new List<Pose>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                joints[t.name] = new Joint(t);
                // Skin_* transforms contain the FBX bind orientation and never move locally.
                if (t.name.StartsWith("Skin_") || (!includeNamedHinges && t.name.Contains(" ")) || t.name == "Skin") continue;
                controls.Add(new Pose { Joint = t, Follows = t.name is "EarL" or "EarR" or
                    "AntennaL" or "AntennaR" or "Loop" or "Plug" or "Wires" or "Jaw" or "Witness" });
            }
            poses = controls.ToArray();
            if (steeringJoint != null) steering = this[steeringJoint];
            if (joints.ContainsKey("FootL"))
            {
                leftSole = Sole(this["FootL"]);
                rightSole = Sole(this["FootR"]);
            }
        }

        internal Transform this[string key] => joints[key].Pivot;

        // Two exponential stages keep the speed continuous when a take changes, even
        // if a wall cut a charge short. Only local presentation is filtered. The
        // controller, target direction, hit clock and projectile origin stay exact.
        internal void Settle(float dt, float contact)
        {
            if (dt <= 0f) return;
            // A paused game advances frameCount, but should resume the saved pose.
            bool reset = Time.time-lastPose > .36f;
            lastPose = Time.time;
            float blend = 1f - Mathf.Exp(-dt * Mathf.Lerp(36f,59f,contact));
            float loose = 1f - Mathf.Exp(-dt * 26f);
            for (int i=0; i<poses.Length; i++)
            {
                ref Pose pose = ref poses[i];
                Transform joint = pose.Joint;
                if (reset)
                {
                    pose.Lead = pose.Rotation = joint.localRotation;
                    pose.Position = joint.localPosition;
                    continue;
                }
                float weight = pose.Follows ? loose : blend;
                pose.Lead = Quaternion.SlerpUnclamped(pose.Lead,joint.localRotation,weight);
                pose.Rotation = Quaternion.SlerpUnclamped(pose.Rotation,pose.Lead,weight);
                pose.Position = Vector3.LerpUnclamped(pose.Position,joint.localPosition,blend);
                joint.SetLocalPositionAndRotation(pose.Position,pose.Rotation);
            }
            // A boss can lock its aim in one frame when the player crosses behind it.
            // Rotate the central bone into that heading while leaving the lane fixed.
            if (steering)
            {
                float target = Root.parent.eulerAngles.y;
                if (reset) { facing = target; angularVelocity = 0f; }
                facing = Mathf.SmoothDampAngle(facing,target,ref angularVelocity,.075f,1260f,dt);
                steering.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(target,facing),Vector3.up)*steering.rotation;
            }
        }

        private Vector3 Sole(Transform foot)
        {
            var p = Root.InverseTransformPoint(foot.position);
            p.y = 0f;
            return foot.InverseTransformPoint(Root.TransformPoint(p));
        }

        internal void Plant(float ground, float strength = 1f)
        {
            float low = Mathf.Min(this["FootL"].TransformPoint(leftSole).y,this["FootR"].TransformPoint(rightSole).y);
            Root.position += Vector3.up * (Mathf.Clamp(ground-low,-.24f,.28f)*strength);
        }

        internal void Turn(string key, float pitch, float yaw = 0, float roll = 0)
        {
            Joint joint = joints[key];
            joint.Pivot.localRotation = joint.Rest * Quaternion.Euler(pitch,yaw,roll);
        }

        // Apply after Turn, which always starts at bind pose. Never accumulate across frames.
        internal void Accent(string key,string track,float gain)
        {
            var source = joints[track];
            var delta = Quaternion.Inverse(source.Rest)*source.Pivot.localRotation;
            this[key].localRotation *= Quaternion.SlerpUnclamped(Quaternion.identity,delta,gain);
        }

        internal static float Ease(float from, float to, float t) =>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(from,to,t));

        internal static float Beat(float t, float start, float contact, float end) =>
            Ease(start,contact,t) * (1f-Ease(contact,end,t));
    }
}
