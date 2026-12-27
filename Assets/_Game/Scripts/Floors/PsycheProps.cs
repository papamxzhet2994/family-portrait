using FamilyPortrait.Childhood;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Floors
{
    internal static class PsycheProps
    {
        private static readonly int Warm = Shader.PropertyToID("_Warm");
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int Contact = Shader.PropertyToID("_Contact");

        internal static Transform Place(Transform parent, string name, Vector3 position, bool warm,
            float rotation = 0f, float size = 1f)
        {
            var prefab = Resources.Load<GameObject>("PsycheRooms/" + name);
            if (!prefab)
            {
                Debug.LogWarning($"Missing psyche room model {name}", parent);
                return Stage04BossSculpt.Joint(parent, name, position);
            }
            var part = Object.Instantiate(prefab, parent, false);
            part.name = name;
            part.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, rotation, 0));
            part.transform.localScale = Vector3.one * size;
            var properties = new MaterialPropertyBlock();
            properties.SetFloat(Warm, warm ? 1f : .03f);
            foreach (var renderer in part.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.SetPropertyBlock(properties);
            }
            return part.transform;
        }

        // A feathered floor shadow and light falloff keep these small objects grounded
        // even in rooms that already use the full local-light budget.
        internal static void Spill(Transform parent, Vector3 position, Vector2 size, Color light, float shadow)
        {
            var surface = Stage04BossSculpt.Joint(parent, "Reflected light", position);
            surface.localRotation = Quaternion.Euler(90f, 0, 0);
            surface.localScale = new Vector3(size.x, size.y, 1);
            var mesh = new Mesh { name = "Pool", hideFlags = HideFlags.DontSave };
            mesh.vertices = new[] { new Vector3(-.5f,-.5f), new Vector3(.5f,-.5f),
                new Vector3(.5f,.5f), new Vector3(-.5f,.5f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            var owner = parent.GetComponentInParent<Stage04BossMeshLease>(true);
            if (!owner) owner = surface.gameObject.AddComponent<Stage04BossMeshLease>();
            owner.Own(mesh);
            surface.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = surface.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("PsycheRooms/LampSpill");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetColor(Tint, light);
            block.SetFloat(Contact, shadow);
            renderer.SetPropertyBlock(block);
        }

        internal static Color Lamp(bool warm, bool red = true) => warm
            ? new Color(1f, .57f, .22f, .26f) : red ? new Color(.93f, .15f, .06f, .24f)
                : new Color(.17f, .61f, .78f, .19f);
    }
}
