using System;
using System.Linq;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodInteriorBuilder
    {
        private const string PropArt = "Assets/_Game/Art/Environment/Stage04/";
        private const string PropAudio = "Assets/_Game/Audio/Stage02/Television Switch.wav";

        [MenuItem("Family Portrait/Stage 04/Install Childhood Interactions")]
        public static void InstallChildhoodInteractions()
        {
            foreach (string id in new[] { "storage-stacks", "storage-paper", "televisions-single", "televisions-twins" })
            {
                string path = $"Assets/_Game/Floors/ChildhoodI/Rooms/{id}.prefab";
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (AuthorChildhoodProps(id, prefab.transform.Find("Stage 04 Interior")))
                        PrefabUtility.SaveAsPrefabAsset(prefab, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefab);
                }
            }
        }

        private static bool AuthorChildhoodProps(string id, Transform interior)
        {
            if (id is not ("storage-stacks" or "storage-paper" or "televisions-single" or "televisions-twins"))
                return false;
            if (interior == null)
                throw new InvalidOperationException($"Missing furnished interior: {id}");
            var candidates = interior.GetComponentsInChildren<Transform>(true);
            if (id.StartsWith("storage-", StringComparison.Ordinal))
            {
                Transform box = candidates.Single(x => x.name == "KenneyClosedBox");
                if (box.parent.GetComponent<BreakableTarget>() != null)
                    return false;
                AuthorBox(box);
                return true;
            }

            var televisions = candidates.Where(x => x.name is "WoodTelevision" or "SaggingTelevision").ToArray();
            if (televisions.Length != (id == "televisions-single" ? 1 : 2))
                throw new InvalidOperationException($"Unexpected CRT count: {id} ({televisions.Length}).");
            bool changed = AuthorElectricalFault(id, interior);
            foreach (Transform model in televisions)
            {
                if (model.parent.GetComponent<ChildhoodTelevision>() != null)
                    continue;
                AuthorTelevision(model);
                changed = true;
            }
            return changed;
        }

        private static bool AuthorElectricalFault(string id, Transform interior)
        {
            if (interior.GetComponentInChildren<ChildhoodElectricalFault>(true) != null)
                return false;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(PropArt + "Electronics/PowerStrip.fbx");
            var charging = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Stage02/Fault Charge.wav");
            var pulse = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Stage02/Fault Pulse.wav");
            if (model == null || charging == null || pulse == null)
                throw new InvalidOperationException("Electrical fault assets are missing.");

            // Stay out of the central corridors, doorway landings and authored enemy anchors.
            var zone = new GameObject("Damaged extension cord");
            zone.transform.SetParent(interior, false);
            zone.transform.localPosition = id == "televisions-single"
                ? new Vector3(-2.10f, 0f, 1.08f) : new Vector3(2.10f, 0f, 1.08f);
            var cord = (GameObject)PrefabUtility.InstantiatePrefab(model, zone.transform);
            cord.transform.localScale *= 1.35f;
            FitToBase(cord);
            foreach (var part in cord.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = LayerMask.NameToLayer("EnvironmentDecoration");

            var settings = new SerializedObject(zone.AddComponent<ChildhoodElectricalFault>());
            settings.FindProperty("chargingCue").objectReferenceValue = charging;
            settings.FindProperty("dischargeCue").objectReferenceValue = pulse;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static void AuthorBox(Transform model)
        {
            Transform root = model.parent;
            model.localScale *= 1.14f;
            Bounds bounds = BoundsIn(model.gameObject, root);
            root.gameObject.layer = LayerMask.NameToLayer("EnvironmentBreakable");
            var collision = root.gameObject.AddComponent<BoxCollider>();
            collision.center = bounds.center;
            collision.size = bounds.size;
            var health = root.gameObject.AddComponent<Health>();
            var healthData = new SerializedObject(health);
            healthData.FindProperty("maximum").floatValue = 5f;
            healthData.FindProperty("invulnerability").floatValue = 0f;
            healthData.ApplyModifiedPropertiesWithoutUndo();

            var pad = new GameObject("Flattened cardboard").transform;
            pad.SetParent(root, false);
            var scatter = pad.gameObject.AddComponent<CardboardScatter>();
            var pieces = new SerializedObject(scatter);
            var elements = pieces.FindProperty("pieces");
            elements.arraySize = 5;
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Environment/Stage02/Carton Fluted Board.mat");
            if (material == null)
                throw new InvalidOperationException("Missing cardboard material.");
            for (int i = 0; i < elements.arraySize; i++)
            {
                GameObject shard = MakePrimitive(PrimitiveType.Cube, pad, "Bent flap " + (i + 1), material);
                shard.transform.localScale = new Vector3(.21f + .035f * i, .024f, .29f - .024f * i);
                shard.transform.localPosition = new Vector3(.04f * i, .23f, -.06f * i);
                elements.GetArrayElementAtIndex(i).objectReferenceValue = shard.transform;
            }
            pieces.ApplyModifiedPropertiesWithoutUndo();
            pad.gameObject.SetActive(false);

            var data = new SerializedObject(root.gameObject.AddComponent<BreakableTarget>());
            data.FindProperty("intact").objectReferenceValue = model.gameObject;
            data.FindProperty("broken").objectReferenceValue = pad.gameObject;
            data.FindProperty("obstruction").objectReferenceValue = collision;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AuthorTelevision(Transform model)
        {
            bool sagging = model.name == "SaggingTelevision";
            Transform root = model.parent;
            string materialPath = PropArt + "ChildhoodCrt.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(PropArt + "ChildhoodCrt.shader");
                if (shader == null)
                    throw new InvalidOperationException("Missing CRT screen shader.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            AudioClip click = AssetDatabase.LoadAssetAtPath<AudioClip>(PropAudio);
            if (click == null)
                throw new InvalidOperationException("Missing CRT switch sound.");

            var screen = MakePrimitive(PrimitiveType.Quad, root, "CRT / Lost channel", material);
            // Dimensions and front plane from the original television FBX source, furniture.py / belongings.py.
            screen.transform.localPosition = model.localPosition +
                new Vector3(sagging ? -.02f : 0f, sagging ? .337f : .41f, sagging ? -.312f : -.342f);
            screen.transform.localScale = sagging ? new Vector3(.47f, .23f, 1f) : new Vector3(.487f, .373f, 1f);
            screen.SetActive(false);
            var spill = new GameObject("Screen spill").AddComponent<Light>();
            spill.transform.SetParent(root, false);
            spill.transform.localPosition = screen.transform.localPosition + new Vector3(0, .04f, -.39f);
            spill.type = LightType.Point;
            spill.range = 2.45f;
            spill.intensity = .85f;
            spill.color = new Color(.36f, .72f, .74f);
            spill.shadows = LightShadows.None;
            spill.enabled = false;

            var data = new SerializedObject(root.gameObject.AddComponent<ChildhoodTelevision>());
            data.FindProperty("picture").objectReferenceValue = screen;
            data.FindProperty("spill").objectReferenceValue = spill;
            data.FindProperty("switchClick").objectReferenceValue = click;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject MakePrimitive(PrimitiveType kind, Transform parent, string name, Material material)
        {
            var obj = GameObject.CreatePrimitive(kind);
            obj.name = name;
            obj.layer = LayerMask.NameToLayer("EnvironmentDecoration");
            obj.transform.SetParent(parent, false);
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return obj;
        }
    }
}