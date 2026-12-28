using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    // Attach the turned pieces to the authored hinges. Keep the FBX bind basis
    // below each hinge so that its axis conversion never enters the pose curves.
    internal sealed class PuppetShell
    {
        private readonly Dictionary<string, MeshFilter> parts = new();
        private readonly Material finish;
        private readonly Vector3 right, up, forward;
        private readonly float scale;

        internal static PuppetShell Load(GameObject source, Material material)
        {
            if (!material) material = Resources.Load<Material>("Clockmaker/ClockworkFinish");
            if (!material) return null;
            return TryRead(source, material) ??
                TryRead(Resources.Load<GameObject>("Clockmaker/Clockmaker"), material);
        }

        private static PuppetShell TryRead(GameObject source, Material material)
        {
            if (!source) return null;
            try
            {
                var shell = new PuppetShell(source, material);
                return shell.scale > 0f ? shell : null;
            }
            catch (MissingReferenceException)
            {
                // A stale FBX reference can pass Unity's null check but fail on traversal.
                // Let the caller try the resource or build the procedural body.
                return null;
            }
        }

        private PuppetShell(GameObject source, Material material)
        {
            finish = material;
            foreach (var filter in source.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh && filter.name.StartsWith("FP_CM_"))
                    parts[filter.name.Substring(6).Split('.')[0]] = filter;

            foreach (string key in new[] { "Belt","Chest","Clock","Rosette","Mask","Cheek","Jaw","Yoke",
                "WingL","WingR","ArmL","ArmR","ElbowL","ElbowR","PalmL","PalmR","HipL","HipR",
                "KneeL","KneeR","BootL","BootR","Knuckle0","Knuckle1","Knuckle2","Hook0","Hook1","Hook2" })
                if (!parts.ContainsKey(key)) return;

            Vector3 Position(string name) => parts[name].transform.position;
            Vector3 span = Position("HipR") - Position("HipL");
            if (span.sqrMagnitude < 1e-10f) return;
            right = span.normalized;
            Vector3 jaw = Vector3.ProjectOnPlane(Position("Jaw") - Position("Mask"), right);
            Vector3 neck = Vector3.ProjectOnPlane(Position("Mask") - Position("Chest"), right);
            up = (neck - jaw * (.045f / .247f)).normalized;
            forward = Vector3.ProjectOnPlane(jaw, up).normalized;
            if (forward.sqrMagnitude > .99f) scale = .538f / span.magnitude;
        }

        private Vector3 Local(Vector3 v) =>
            new(Vector3.Dot(v, right), Vector3.Dot(v, up), Vector3.Dot(v, forward));

        internal void Mount(string name, Transform pivot)
        {
            MeshFilter part = parts[name];
            var skin = new GameObject("Skin_" + name, typeof(MeshFilter), typeof(MeshRenderer));
            Transform bind = part.transform;
            Vector3 x = Local(bind.TransformVector(Vector3.right));
            Vector3 y = Local(bind.TransformVector(Vector3.up));
            Vector3 z = Local(bind.TransformVector(Vector3.forward));
            skin.transform.SetParent(pivot, false);
            skin.transform.localRotation = Quaternion.LookRotation(z, y);
            float sign = Mathf.Sign(Vector3.Dot(x, Vector3.Cross(y, z)));
            skin.transform.localScale = new Vector3(x.magnitude * sign, y.magnitude, z.magnitude) * scale;
            skin.GetComponent<MeshFilter>().sharedMesh = part.sharedMesh;
            skin.GetComponent<MeshRenderer>().sharedMaterial = finish;
        }
    }
}
