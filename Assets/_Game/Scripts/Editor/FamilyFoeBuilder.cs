using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Build editable prefabs, keeping the FBX skin, its original bind matrices and the actor clip paths.
    internal static class FamilyFoeBuilder
    {
        internal const string Art = "Assets/_Game/Art/Models/FamilyFoes/";
        private const string Floor = "Assets/_Game/Floors/ChildhoodII/";
        private const string Actors = Floor + "EnemyActors/";
        private static readonly string[] Cast = { "Puppet", "Hollow", "TwinMelee", "TwinRanged", "Grudge",
            "Reflection", "MrCuddles", "NoSignal", "Uninvited" };

        internal static string PathFor(string id) => Art + id + "/" + id + ".prefab";

        [MenuItem("Family Portrait/Combat/Bake family foes")]
        internal static void Bake()
        {
            foreach (string id in Cast)
                BakeSkin(id);
            BindActors();
            AssetDatabase.SaveAssets();
            Debug.Log("Family foes: rebuilt nine skins and bound the five enemy actors.");
        }

        private static T Asset<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException(path);

        private static void BakeSkin(string id)
        {
            string path = Art + id + "/" + id;
            var importer = (ModelImporter)AssetImporter.GetAtPath(path + ".fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = false;
            importer.importCameras = importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.SaveAndReimport();

            Texture2D Texture(string suffix)
            {
                string file = path + suffix + ".png";
                var t = (TextureImporter)AssetImporter.GetAtPath(file);
                t.sRGBTexture = suffix == "Color";
                t.textureType = suffix == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                t.alphaSource = suffix == "Surface" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                t.mipmapEnabled = true;
                t.anisoLevel = 4;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                t.SaveAndReimport();
                return Asset<Texture2D>(file);
            }

            var color = Texture("Color");
            var normal = Texture("Normal");
            var surface = Texture("Surface");
            Material Finish(bool glass)
            {
                string file = path + (glass ? "Glass" : "") + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(file);
                if (!m)
                {
                    m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(m, file);
                }
                if (glass && id=="NoSignal")
                {
                    m.shader=Asset<Shader>("Assets/_Game/Art/Shaders/ReceiverGlass.shader");
                    m.SetTexture("_BaseMap",color);
                    m.SetColor("_EmissionColor",new Color(.36f,.51f,.54f));
                    EditorUtility.SetDirty(m);
                    return m;
                }
                m.SetTexture("_BaseMap",color);
                m.SetTexture("_BumpMap",normal);
                m.SetTexture("_MetallicGlossMap",surface);
                m.SetTexture("_EmissionMap",color);
                m.EnableKeyword("_NORMALMAP");
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.EnableKeyword("_EMISSION");
                m.SetFloat("_BumpScale",.76f);
                m.SetFloat("_Smoothness",glass ? 1f : .76f);
                m.SetColor("_BaseColor",Color.white);
                m.SetColor("_EmissionColor",glass ? new Color(.36f,.51f,.54f) :
                    id is "Reflection" or "Hollow" ? new Color(.13f,.18f,.21f) : new Color(.15f,.127f,.112f));
                // URP validates the keyword again on import. The characters are dynamic
                // and do not contribute to lightmaps, but the surfaces stay legible in shadow.
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                EditorUtility.SetDirty(m);
                return m;
            }

            var root = new GameObject(id);
            try
            {
                var model = Object.Instantiate(Asset<GameObject>(path + ".fbx"),root.transform,false);
                model.name = "Skin";
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
                if (!skin || skin.sharedMesh.subMeshCount != (id == "NoSignal" ? 2 : 1))
                    throw new InvalidOperationException($"Unexpected skin on {id}, renderer={skin}, slots={skin?.sharedMesh.subMeshCount}");
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                    Object.DestroyImmediate(animator);
                skin.sharedMaterials = id == "NoSignal" ? new[]{Finish(false),Finish(true)} : new[]{Finish(false)};
                skin.quality = SkinQuality.Bone4;
                skin.shadowCastingMode = ShadowCastingMode.On;
                string clipName = id switch { "TwinMelee" => "TwinLeft", "TwinRanged" => "TwinRight", _ => id };
                bool actor = id is not ("MrCuddles" or "NoSignal" or "Uninvited");
                Transform reference = actor ? Asset<GameObject>(Floor + "EnemyArt/" +
                    (id is "Reflection" or "Grudge" ? "GrudgeReflectionDoll/" : "PuppetHollowTwins/") +
                    clipName + ".prefab").transform : null;

                var joints = new Dictionary<string, Transform>();
                // A zero-rotation pivot per joint lets authoring and combat work in character axes.
                // Keep the FBX bones underneath so no mesh data needs to be copied or rewritten.
                var original = model.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Skin_")).ToArray();
                // Blender's -Y front may arrive as -Z depending on FBX axis conversion.
                var axis = original.Single(t=>t.name == (id=="NoSignal" ? "Skin_Cable" : "Skin_ArmR"));
                if (axis.position.x < 0f) model.transform.Rotate(0,180f,0,Space.World);
                var parents = original.ToDictionary(b=>b,b=>b.parent.name);
                foreach (var bone in original)
                {
                    string key = bone.name.Substring(5);
                    string parent = parents[bone];
                    bool driven = actor && key is "Torso" or "Head" or "ArmL" or "ArmR" or "LegL" or "LegR";
                    Transform frame = driven || !parent.StartsWith("Skin_") ? root.transform : joints[parent.Substring(5)];
                    if (driven)
                    {
                        var track = Joint(frame,key,bone.position);
                        track.localRotation = reference.Find(key).localRotation;
                        frame = track;
                    }
                    var pivot = Joint(frame,driven ? key+"Flex" : key,bone.position);
                    joints.Add(key,pivot);
                    bone.SetParent(pivot,true);
                }
                skin.rootBone = root.transform;
                float size = actor ? 1.95f : 3.2f;
                skin.localBounds = new Bounds(Vector3.up * size*.41f,Vector3.one*size*2.15f);
                if (actor) BindDetailTracks(root.transform,reference);
                if (id=="Puppet")
                    StringUp(root,joints);
                if (id=="NoSignal")
                    Joint(joints["Cabinet"],"Port",new Vector3(-.18f,1.42f,.66f));
                if (!PrefabUtility.SaveAsPrefabAsset(root, PathFor(id)))
                    throw new InvalidOperationException(id);
                Debug.Log($"Family skin {id} · {original.Length} joints, {skin.sharedMesh.vertexCount} vertices, " +
                    $"bounds {skin.sharedMesh.bounds}, head {(joints.TryGetValue("Head",out var head) ? head.position : Vector3.zero)}");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent,false);
            t.SetPositionAndRotation(position,Quaternion.identity);
            return t;
        }

        private static void BindDetailTracks(Transform root, Transform reference)
        {
            // Secondary animation is keyed relative to the old controls. Transfer just
            // their rest transforms, leaving all obsolete geometry out of the prefab.
            foreach (var path in new[] { "Control bar","Head/Hinged jaw","Head/Inner glaze",
                "ArmL/Striker knuckles","ArmR/Receiver bell","Torso/Coat fold","Torso/Lagging shard 1",
                "Torso/Lagging shard 2","Torso/Lagging shard 3","Torso/Lagging shard 4" })
            {
                var from = reference.Find(path);
                if (!from) continue;
                var parent = from.parent==reference ? root : root.Find(from.parent.name);
                var track = new GameObject(from.name).transform;
                track.SetParent(parent,false);
                track.SetLocalPositionAndRotation(from.localPosition,from.localRotation);
            }
        }

        private static void StringUp(GameObject root,Dictionary<string,Transform> joints)
        {
            var so = new SerializedObject(root.AddComponent<PuppetStrings>());
            so.FindProperty("crossbar").objectReferenceValue = joints["Bar"];
            var pegs = so.FindProperty("pegs");
            var anchors = so.FindProperty("anchors");
            var threads = so.FindProperty("threads");
            string[] targets = { "HandL","HandR","KneeL","KneeR","Head" };
            pegs.arraySize = anchors.arraySize = threads.arraySize = targets.Length;
            for (int i=0;i<targets.Length;i++)
            {
                var anchor = joints[targets[i]];
                float side = i%2==0 ? -1 : 1;
                Vector3 peg = i==4 ? Vector3.zero : i<2 ? new Vector3(.24f*side,0,0) : new Vector3(.15f*side,0,-.15f);
                var line = Joint(root.transform,"Thread "+targets[i],Vector3.zero).gameObject.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.sharedMaterial = Asset<Material>(Actors+"Thread of the Twins.mat");
                line.startColor = line.endColor = new Color(.69f,.56f,.44f,.83f);
                line.widthMultiplier = .009f;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                pegs.GetArrayElementAtIndex(i).vector3Value = peg;
                anchors.GetArrayElementAtIndex(i).objectReferenceValue = anchor;
                threads.GetArrayElementAtIndex(i).objectReferenceValue = line;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            root.GetComponent<PuppetStrings>().Refresh();
        }

        internal static void BindActors()
        {
            foreach (string name in new[] { "Puppet","Hollow","Twins","Grudge","Reflection" })
                ReplaceActor(name);
        }

        private static void ReplaceActor(string name)
        {
            string file = Actors + name + ".prefab";
            var source = Asset<GameObject>(file);
            if (!source.GetComponent<Stage02Enemy>())
                throw new InvalidOperationException("Cannot resolve Stage02Enemy on " + file);
            if (source.transform.Find("Visual/Acting root").GetChild(0).Find("Hips")) return;
            using var editing = new PrefabUtility.EditPrefabContentsScope(file);
            var actor = editing.prefabContentsRoot;
            var parent = actor.transform.Find("Visual/Acting root");
            while (parent.childCount > 0) Object.DestroyImmediate(parent.GetChild(0).gameObject);
            GameObject Attach(string id,string label)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(PathFor(id)),parent);
                go.name = label;
                return go;
            }
            if (name!="Twins") Attach(name,name);
            else
            {
                var so = new SerializedObject(actor.GetComponent<Stage02Enemy>());
                so.FindProperty("twinLeftArt").objectReferenceValue = Attach("TwinMelee","TwinLeft");
                var other = Attach("TwinRanged","TwinRight");
                other.SetActive(false);
                so.FindProperty("twinRightArt").objectReferenceValue = other;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
