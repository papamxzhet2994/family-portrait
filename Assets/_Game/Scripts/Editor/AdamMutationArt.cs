using System.IO;
using FamilyPortrait.Characters;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Editor
{
    internal static class AdamMutationArt
    {
        private const string Data = "Assets/_Game/Resources/AdamMutations";
        private const string Art = "Assets/_Game/Art/Models/AdamMutations";
        private const string Player = "Assets/_Game/Prefabs/Characters/YoungManGameplay.prefab";

        [MenuItem("Family Portrait/Items/Build Adam mutation visuals")]
        internal static void Build()
        {
            Directory.CreateDirectory(Data);
            Directory.CreateDirectory(Art);
            AssetDatabase.Refresh();
            var actor = AssetDatabase.LoadAssetAtPath<GameObject>(Player);
            var hero = actor.GetComponentInChildren<HeroRig>(true);
            var mounts = actor.GetComponentInChildren<AdamMutationMounts>(true);
            if (hero == null || mounts == null)
                throw new System.InvalidOperationException("The gameplay hero has no mutation mounts.");

            var mic = CreateVisual("MicResonator", hero, mounts, AdamMutationSlot.Chest,
                new Vector3(.10f,-.04f,.068f), DrawMicrophone);
            var gift = CreateVisual("SonyaKnot", hero, mounts, AdamMutationSlot.Waist,
                new Vector3(-.15f,-.085f,.085f), DrawGift);

            var distortion = CreateVisual("DistortionJawTape", hero, mounts, AdamMutationSlot.Face,
                new Vector3(-.085f,-.062f,.042f), DrawDistortion);
            string path = Data + "/RunMutationCatalog.asset";
            var existing = AssetDatabase.LoadAssetAtPath<AdamMutationCatalog>(path);
            if (existing != null)
            {
                var oldData = new SerializedObject(existing);
                var oldEntries = oldData.FindProperty("entries");
                for (int i=0;i<oldEntries.arraySize;i++)
                {
                    var item = oldEntries.GetArrayElementAtIndex(i);
                    var visual = item.FindPropertyRelative("visual");
                    if (item.FindPropertyRelative("itemId").stringValue != "distortion" || visual.objectReferenceValue != null)
                        continue;
                    visual.objectReferenceValue = distortion;
                    item.FindPropertyRelative("slot").enumValueIndex = (int)AdamMutationSlot.Face;
                }
                AddCheckedInVisuals(oldEntries);
                RestoreLegacySkinData(oldData, oldEntries);
                oldData.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                return;
            }
            var catalog = ScriptableObject.CreateInstance<AdamMutationCatalog>();
            AssetDatabase.CreateAsset(catalog,path);
            var data = new SerializedObject(catalog);
            var entries = data.FindProperty("entries");
            entries.arraySize = 3;
            Entry(entries.GetArrayElementAtIndex(0),"broken_microphone",AdamMutationSlot.Chest,mic,10,"Mutation_ThroatTension",26f,false);
            Entry(entries.GetArrayElementAtIndex(1),"distortion",AdamMutationSlot.Face,distortion,10,"Mutation_JawDistention",34f,false);
            Entry(entries.GetArrayElementAtIndex(2),"sister_gift",AdamMutationSlot.Waist,gift,10,string.Empty,0f,true);
            AddCheckedInVisuals(entries);
            RestoreLegacySkinData(data, entries);
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void AddCheckedInVisuals(SerializedProperty entries)
        {
            AddCheckedInVisual(entries,"delay","DelayHeadphoneWire",AdamMutationSlot.Head,10,string.Empty,0f);
            AddCheckedInVisual(entries,"fuzz","FuzzCharcoalMark",AdamMutationSlot.Face,8,"Mutation_JawDistention",16f);
            AddCheckedInVisual(entries,"broken_jaw","BrokenJawBrace",AdamMutationSlot.Face,12,"Mutation_JawDistention",52f);
        }

        private static void RestoreLegacySkinData(SerializedObject data, SerializedProperty entries)
        {
            AssignSkinTexture(data,"legacyBase","Assets/_Game/Cinematics/Intro/Young Man Opening Color.png");
            AssignSkinTexture(data,"muteSkin",Data+"/AdamMuteSkin.png");
            AssignSkinTexture(data,"screamSkin",Data+"/AdamScreamSkin.png");
            AssignSkinTexture(data,"combinedSkin",Data+"/AdamCombinedSkin.png");
            AddSkinEntry(entries,"mute",AdamSkinMarks.Mute);
            AddSkinEntry(entries,"screaming_inside",AdamSkinMarks.ScreamInside);
        }

        private static void AssignSkinTexture(SerializedObject data,string property,string path)
        {
            var target = data.FindProperty(property);
            if (target.objectReferenceValue == null)
                target.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void AddSkinEntry(SerializedProperty entries,string id,AdamSkinMarks skin)
        {
            for (int i=0;i<entries.arraySize;i++)
                if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("itemId").stringValue == id)
                    return;
            int index=entries.arraySize;
            entries.arraySize++;
            var item=entries.GetArrayElementAtIndex(index);
            Entry(item,id,AdamMutationSlot.Face,null,0,string.Empty,0f,false);
            item.FindPropertyRelative("skinMarks").intValue=(int)skin;
        }

        private static void AddCheckedInVisual(SerializedProperty entries,string id,string prefab,AdamMutationSlot slot,
            int priority,string shape,float weight)
        {
            var visual = AssetDatabase.LoadAssetAtPath<GameObject>(Art+"/"+prefab+".prefab");
            if (visual == null)
                return;
            for (int i=0;i<entries.arraySize;i++)
            {
                var old = entries.GetArrayElementAtIndex(i);
                if (old.FindPropertyRelative("itemId").stringValue != id)
                    continue;
                if (old.FindPropertyRelative("visual").objectReferenceValue == null)
                    old.FindPropertyRelative("visual").objectReferenceValue = visual;
                return;
            }
            int next=entries.arraySize;
            entries.arraySize++;
            Entry(entries.GetArrayElementAtIndex(next),id,slot,visual,priority,shape,weight,false);
        }

        private static void Entry(SerializedProperty entry,string id,AdamMutationSlot slot,GameObject visual,
            int priority,string shape,float weight,bool expires)
        {
            entry.FindPropertyRelative("itemId").stringValue = id;
            entry.FindPropertyRelative("slot").enumValueIndex = (int)slot;
            entry.FindPropertyRelative("visual").objectReferenceValue = visual;
            entry.FindPropertyRelative("priority").intValue = priority;
            entry.FindPropertyRelative("skinMarks").intValue = 0;
            entry.FindPropertyRelative("shape").stringValue = shape;
            entry.FindPropertyRelative("weight").floatValue = weight;
            entry.FindPropertyRelative("hideAfterGiftSpent").boolValue = expires;
        }

        private static GameObject CreateVisual(string key,HeroRig hero,AdamMutationMounts mounts,AdamMutationSlot slot,
            Vector3 localOffset,System.Action<Transform> draw)
        {
            string path=Art+"/"+key+".prefab";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(prefab!=null)
                return prefab;
            if(!mounts.TryGetMount(slot,out var mount))
                throw new System.InvalidOperationException("No bind-pose socket "+slot);
            var root=new GameObject(key);
            root.transform.localRotation = Quaternion.Inverse(mount.rotation) * hero.transform.rotation;
            root.transform.localPosition = mount.InverseTransformVector(hero.transform.TransformDirection(localOffset));
            Vector3 scale=mount.lossyScale;
            root.transform.localScale = new Vector3(1f/Mathf.Abs(scale.x),1f/Mathf.Abs(scale.y),1f/Mathf.Abs(scale.z));
            Debug.Log($"Adam visual {key}: scale={scale}, mount={hero.transform.InverseTransformPoint(mount.position)}, fit={root.transform.localPosition}");
            draw(root.transform);
            prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void DrawMicrophone(Transform root)
        {
            var shell=Material("Graphite",new Color32(38,39,39,255));
            var nickel=Material("Tarnished nickel",new Color32(184,155,105,255));
            var red=Material("Oxide insulation",new Color32(160,63,38,255));
            Box(root,"Cloth clip",new(0,.01f,-.015f),new(.095f,.166f,.034f),shell,Quaternion.Euler(0,0,-13));
            Box(root,"Split receiver shell",new(.009f,.018f,.007f),new(.074f,.134f,.046f),red,Quaternion.Euler(0,0,-13));
            Dial(root,"Damaged grille",new(-.001f,.075f,.037f),.041f,.025f,nickel);
            for(int i=0;i<4;i++)
                Box(root,"Dented grille wire "+i,new(-.001f,.055f+i*.014f,.056f),new(.056f,.007f,.008f),shell,
                    Quaternion.Euler(0,0,(i%2==0?4:-5)));
            Dial(root,"Plug",new(.024f,-.056f,.030f),.017f,.020f,shell);
            Vector3[] cable={new(.024f,-.062f,.027f),new(.052f,-.124f,.033f),new(.029f,-.167f,.045f),
                new(-.027f,-.179f,.033f),new(-.066f,-.149f,.019f)};
            for(int i=1;i<cable.Length;i++)
                Wire(root,"Red cable "+i,cable[i-1],cable[i],.016f,red);
        }

        private static void DrawDistortion(Transform root)
        {
            var backing=Material("Violet cloth",new Color32(81,58,77,255));
            var worn=Material("Abraded tape",new Color32(167,139,145,255));
            var copper=Material("Throat thread",new Color32(193,93,67,255));
            Box(root,"Cheek tape",new(-.006f,.009f,0f),new(.041f,.087f,.015f),backing,
                Quaternion.Euler(0,-29,-26));
            Box(root,"Frayed strip",new(.005f,-.014f,.009f),new(.027f,.074f,.013f),worn,
                Quaternion.Euler(0,-36,-52));
            Box(root,"Stitch above jaw",new(-.016f,-.052f,.015f),new(.028f,.012f,.007f),copper,
                Quaternion.Euler(0,-32,7));
        }

        private static void DrawGift(Transform root)
        {
            var stringColor=Material("Waxed thread",new Color32(115,66,79,255));
            var coral=Material("Rose beads",new Color32(210,119,124,255));
            var teal=Material("Jade bead",new Color32(112,164,141,255));
            var paper=Material("Ivory beads",new Color32(227,206,157,255));
            Box(root,"Folded safety loop",new(0,.034f,0),new(.041f,.083f,.028f),stringColor,
                Quaternion.Euler(0,0,13));
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6f;
                Vector3 pos=new(Mathf.Cos(a)*.058f,-.041f+Mathf.Sin(a)*.068f,Mathf.Cos(a)*.015f+.015f);
                Part(root,"Painted bead "+i,PrimitiveType.Sphere,pos,new(.031f,.029f,.029f),Quaternion.identity,
                    i%4==0?teal:i%3==0?paper:coral);
            }
            Box(root,"Left painted heart",new(-.012f,-.112f,.033f),new(.039f,.041f,.023f),coral,
                Quaternion.Euler(0,0,40));
            Box(root,"Right painted heart",new(.012f,-.112f,.033f),new(.039f,.041f,.023f),coral,
                Quaternion.Euler(0,0,-40));
        }

        private static Material Material(string key,Color32 color)
        {
            string path=Art+"/"+key+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material!=null)
                return material;
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=key,color=color};
            material.SetFloat("_Smoothness",.27f);
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        private static void Dial(Transform root,string label,Vector3 position,float radius,float depth,Material material) =>
            Part(root,label,PrimitiveType.Cylinder,position,new Vector3(radius*2,depth*.5f,radius*2),
                Quaternion.Euler(90,0,0),material);

        private static void Box(Transform root,string label,Vector3 position,Vector3 size,Material material,Quaternion? turn=null) =>
            Part(root,label,PrimitiveType.Cube,position,size,turn??Quaternion.identity,material);

        private static void Wire(Transform root,string label,Vector3 from,Vector3 to,float width,Material material)
        {
            Vector3 delta=to-from;
            Part(root,label,PrimitiveType.Cylinder,(from+to)*.5f,new Vector3(width,delta.magnitude*.52f,width),
                Quaternion.FromToRotation(Vector3.up,delta.normalized),material);
        }

        private static void Part(Transform root,string label,PrimitiveType type,Vector3 position,Vector3 size,
            Quaternion turn,Material material)
        {
            var part=GameObject.CreatePrimitive(type);
            part.name=label;
            part.transform.SetParent(root,false);
            part.transform.SetLocalPositionAndRotation(position,turn);
            part.transform.localScale=size;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            var renderer=part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}