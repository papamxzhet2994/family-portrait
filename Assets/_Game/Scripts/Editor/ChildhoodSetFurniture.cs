using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodSetBuilder
    {
        // Reuse the apartment's own FBX assets. Keep them linked and individually
        // editable. The whole arrangement owns one solid and no interaction scripts.
        private sealed class Group
        {
            public readonly GameObject root;

            public Group(string name) => root = new GameObject(name);

            // x,z describe the centre of the base. Stack the next item at the returned height.
            public float Put(string name, float x = 0, float z = 0, float y = 0,
                float yaw = 0, float scale = 1)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"Assets/_Game/Resources/ChildhoodIFurniture/{name}/Model.fbx");
                if (!asset) throw new System.InvalidOperationException(name);
                var pivot = new GameObject(name + " · set").transform;
                pivot.SetParent(root.transform, false);
                var prop = (GameObject)PrefabUtility.InstantiatePrefab(asset, pivot);
                var parts = prop.GetComponentsInChildren<MeshRenderer>();
                Bounds bounds = parts[0].bounds;
                foreach (var part in parts) bounds.Encapsulate(part.bounds);
                prop.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                pivot.localScale = Vector3.one * scale;
                pivot.SetLocalPositionAndRotation(new Vector3(x,y,z), Quaternion.Euler(0,yaw,0));
                return y + bounds.size.y * scale;
            }

            public void Lamp(float x, float y, float z, float power)
            {
                var point = new GameObject("Лампа · свет").AddComponent<Light>();
                point.transform.SetParent(root.transform, false);
                point.transform.localPosition = new Vector3(x,y,z);
                point.type = LightType.Point;
                point.color = new Color(1f, .64f, .31f);
                point.intensity = power;
                point.shadows = LightShadows.None;
                point.range = 3.45f;
            }
        }

        private static GameObject Set(string name, float width, float height, float depth,
            System.Action<Group> build)
        {
            var group = new Group(name);
            try
            {
                build(group);
                group.root.layer = LayerMask.NameToLayer("EnvironmentSolid");
                var box = group.root.AddComponent<BoxCollider>();
                box.center = Vector3.up * (height * .5f);
                box.size = new Vector3(width, height, depth);
                return PrefabUtility.SaveAsPrefabAsset(group.root, Root + name + ".prefab");
            }
            finally { Object.DestroyImmediate(group.root); }
        }
    }
}
