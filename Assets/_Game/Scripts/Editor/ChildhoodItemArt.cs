using System.IO;
using FamilyPortrait.Childhood;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodItemArt
    {
        private const string Root = "Assets/_Game/Resources/ChildhoodRewards";
        private const string Models = "Assets/_Game/Art/Models/ChildhoodRewards";

        private enum Ink { Cabinet, Oxide, Rubber, Steel, Paper, Lamp }

        [MenuItem("Family Portrait/Items/Build Feedback and Delay assets")]
        internal static void Build()
        {
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(Models);
            AssetDatabase.Refresh();
            CatalogPickup feedback = BuildItem(true);
            CatalogPickup delay = BuildItem(false);

            string path = Root + "/ItemRewardCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<ItemRewardCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ItemRewardCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            var data = new SerializedObject(catalog);
            data.FindProperty("feedback").objectReferenceValue = feedback;
            data.FindProperty("delay").objectReferenceValue = delay;
            data.FindProperty("chorus").objectReferenceValue = BuildAlternate(true);
            data.FindProperty("secondVoice").objectReferenceValue = BuildAlternate(false);
            data.FindProperty("distortion").objectReferenceValue = BuildChargeItem(false);
            data.FindProperty("overdrive").objectReferenceValue = BuildChargeItem(true);
            data.FindProperty("sisterGift").objectReferenceValue = BuildFamilyItem(true);
            data.FindProperty("lastCookie").objectReferenceValue = BuildFamilyItem(false);
            var octaverPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/Octaver.prefab");
            if (octaverPrefab != null)
                data.FindProperty("octaver").objectReferenceValue = octaverPrefab.GetComponent<CatalogPickup>();
            var resonancePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/Resonance.prefab");
            if (resonancePrefab != null)
                data.FindProperty("resonance").objectReferenceValue = resonancePrefab.GetComponent<CatalogPickup>();
            var speakerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/BrokenSpeaker.prefab");
            if (speakerPrefab != null)
                data.FindProperty("brokenSpeaker").objectReferenceValue = speakerPrefab.GetComponent<CatalogPickup>();
            var sweaterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/MothersSweater.prefab");
            if (sweaterPrefab != null)
                data.FindProperty("mothersSweater").objectReferenceValue = sweaterPrefab.GetComponent<CatalogPickup>();
            var backpackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/OldBackpack.prefab");
            if (backpackPrefab != null)
                data.FindProperty("oldBackpack").objectReferenceValue = backpackPrefab.GetComponent<CatalogPickup>();
            var toothPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/LooseTooth.prefab");
            if (toothPrefab != null)
                data.FindProperty("looseTooth").objectReferenceValue = toothPrefab.GetComponent<CatalogPickup>();
            var fuzzPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/Fuzz.prefab");
            if (fuzzPrefab != null)
                data.FindProperty("fuzz").objectReferenceValue = fuzzPrefab.GetComponent<CatalogPickup>();
            var mutePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/Mute.prefab");
            if (mutePrefab != null)
                data.FindProperty("mute").objectReferenceValue = mutePrefab.GetComponent<CatalogPickup>();
            var jawPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/BrokenJaw.prefab");
            if (jawPrefab != null)
                data.FindProperty("brokenJaw").objectReferenceValue = jawPrefab.GetComponent<CatalogPickup>();
            var unstablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/UnstableFrequency.prefab");
            if (unstablePrefab != null)
                data.FindProperty("unstableFrequency").objectReferenceValue = unstablePrefab.GetComponent<CatalogPickup>();
            var messagePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/UnsentMessage.prefab");
            if (messagePrefab != null)
                data.FindProperty("unsentMessage").objectReferenceValue = messagePrefab.GetComponent<CatalogPickup>();
            var enoughPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/NotGoodEnough.prefab");
            if (enoughPrefab != null)
                data.FindProperty("notGoodEnough").objectReferenceValue = enoughPrefab.GetComponent<CatalogPickup>();
            var noisePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/WhiteNoise.prefab");
            if (noisePrefab != null)
                data.FindProperty("whiteNoise").objectReferenceValue = noisePrefab.GetComponent<CatalogPickup>();
            var screamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/ScreamingInside.prefab");
            if (screamPrefab != null)
                data.FindProperty("screamingInside").objectReferenceValue = screamPrefab.GetComponent<CatalogPickup>();
            var tinnitusPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/Tinnitus.prefab");
            if (tinnitusPrefab != null)
                data.FindProperty("tinnitus").objectReferenceValue = tinnitusPrefab.GetComponent<CatalogPickup>();
            var familyPortraitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/FamilyPortrait.prefab");
            if (familyPortraitPrefab != null)
                data.FindProperty("familyPortrait").objectReferenceValue = familyPortraitPrefab.GetComponent<CatalogPickup>();
            var perfectChildPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/PerfectChild.prefab");
            if (perfectChildPrefab != null)
                data.FindProperty("perfectChild").objectReferenceValue = perfectChildPrefab.GetComponent<CatalogPickup>();
            var emptyChairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/EmptyChair.prefab");
            if (emptyChairPrefab != null)
                data.FindProperty("emptyChair").objectReferenceValue = emptyChairPrefab.GetComponent<CatalogPickup>();
            var brokenGlassesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/BrokenGlasses.prefab");
            if (brokenGlassesPrefab != null)
                data.FindProperty("brokenGlasses").objectReferenceValue = brokenGlassesPrefab.GetComponent<CatalogPickup>();
            var independencePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/Independence.prefab");
            if (independencePrefab != null)
                data.FindProperty("independence").objectReferenceValue = independencePrefab.GetComponent<CatalogPickup>();
            var happyBirthdayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/HappyBirthday.prefab");
            if (happyBirthdayPrefab != null)
                data.FindProperty("happyBirthday").objectReferenceValue = happyBirthdayPrefab.GetComponent<CatalogPickup>();
            var childhoodPhotographPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/ChildhoodPhotograph.prefab");
            if (childhoodPhotographPrefab != null)
                data.FindProperty("childhoodPhotograph").objectReferenceValue = childhoodPhotographPrefab.GetComponent<CatalogPickup>();
            var pool = data.FindProperty("mixedPool");
            // Do not reset hand-tuned rarity when rebuilding art.
            if (pool.arraySize == 0)
            {
                string[] keys = { "feedback", "delay", "chorus", "secondVoice", "distortion", "overdrive",
                    "sisterGift", "lastCookie", "octaver", "resonance", "brokenSpeaker", "mothersSweater", "oldBackpack", "looseTooth", "fuzz", "mute", "brokenJaw", "unstableFrequency", "unsentMessage", "notGoodEnough", "whiteNoise", "screamingInside", "tinnitus", "familyPortrait", "perfectChild", "emptyChair", "brokenGlasses", "independence", "happyBirthday", "childhoodPhotograph" };
                int[] weights = { 12, 12, 10, 8, 12, 9, 6, 11, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 9, 11, 9, 10, 12, 10, 8, 7 };
                pool.arraySize = keys.Length;
                for (int i = 0; i < keys.Length; i++)
                {
                    var item = pool.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("pickup").objectReferenceValue = data.FindProperty(keys[i]).objectReferenceValue;
                    item.FindPropertyRelative("group").intValue = keys[i] switch { "octaver" or "brokenSpeaker" or "fuzz" or "brokenJaw" or "unsentMessage" or "whiteNoise" => 2, "resonance" or "mothersSweater" or "oldBackpack" or "notGoodEnough" or "screamingInside" or "familyPortrait" or "perfectChild" or "emptyChair" or "independence" => 3, "looseTooth" or "mute" or "unstableFrequency" or "tinnitus" => 1, "brokenGlasses" or "happyBirthday" or "childhoodPhotograph" => 0, _ => i / 2 };
                    item.FindPropertyRelative("weight").intValue = weights[i];
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static CatalogPickup BuildItem(bool feedback)
        {
            string key = feedback ? "Feedback" : "Delay";
            string path = Models + "/" + key + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path)?.GetComponent<CatalogPickup>();
            if (existing != null)
                return existing;

            Material[] palette = feedback
                ? Palette(key, new(73,98,93,255), new(114,132,120,255), new(37,39,35,255), new(152,140,111,255),
                    new(191,170,113,255), new(223,95,52,255))
                : Palette(key, new(103,62,47,255), new(151,101,63,255), new(48,38,34,255), new(121,113,90,255),
                    new(206,180,120,255), new(223,120,56,255));

            var pickup = new GameObject(key);
            var visual = new GameObject("Floating instrument");
            visual.transform.SetParent(pickup.transform, false);
            visual.transform.localPosition = new Vector3(0f, .51f, 0f);
            visual.transform.localRotation = Quaternion.Euler(12, 24, -9);
            Box(pickup.transform, palette, "Dark tin floor marker", new(0,.026f,0), new(.87f,.052f,.66f), Ink.Rubber);
            Box(pickup.transform, palette, "Faded paper on marker", new(0,.057f,0), new(.81f,.013f,.60f), Ink.Paper,
                Quaternion.Euler(0, -4, 0));

            if (feedback)
                Amp(visual.transform, palette);
            else
                Recorder(visual.transform, palette);

            var component = pickup.AddComponent<CatalogPickup>();
            var props = new SerializedObject(component);
            props.FindProperty("visual").objectReferenceValue = visual.transform;
            props.FindProperty("interactionRadius").floatValue = 1.35f;
            props.FindProperty("itemId").stringValue = feedback ? "feedback" : "delay";
            props.FindProperty("title").stringValue = feedback ? "Обратная связь" : "Эхо";
            props.FindProperty("description").stringValue = feedback
                ? "Крик отражается от стен до двух раз"
                : "Через миг крик повторяется с меньшим уроном";
            props.FindProperty("icon").objectReferenceValue = Icon(key, feedback);
            props.ApplyModifiedPropertiesWithoutUndo();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(pickup, path);
            Object.DestroyImmediate(pickup);
            return prefab.GetComponent<CatalogPickup>();
        }

        private static Material[] Palette(string key, params Color32[] colors)
        {
            var palette = new Material[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                string path = Models + "/" + key + "-" + ((Ink)i) + ".mat";
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    name = key + " " + (Ink)i,
                    color = colors[i]
                };
                material.SetFloat("_Smoothness", i == (int)Ink.Steel ? .36f : .16f);
                if (i == (int)Ink.Lamp)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", (Color)colors[i] * .36f);
                }
                AssetDatabase.CreateAsset(material, path);
                palette[i] = material;
            }
            return palette;
        }

        private static void Amp(Transform at, Material[] m)
        {
            Box(at,m,"Cabinet",new(0,0,0),new(.67f,.60f,.38f),Ink.Cabinet);
            Box(at,m,"Speaker baffle",new(0,-.045f,.198f),new(.60f,.43f,.04f),Ink.Rubber);
            Dial(at,m,"Tarnished speaker surround",new(-.064f,-.063f,.223f),.186f,.021f,Ink.Steel);
            Dial(at,m,"Black cone",new(-.064f,-.063f,.240f),.160f,.021f,Ink.Rubber);
            Dial(at,m,"Dull hub",new(-.064f,-.063f,.254f),.052f,.019f,Ink.Oxide);
            for (int i=0;i<5;i++)
                Box(at,m,"Scratched grill slat "+i,new(-.065f,-.185f+i*.061f,.270f),
                    new(i==0 || i==4 ? .224f : .300f,.013f,.012f), Ink.Oxide);
            Box(at,m,"Brushed control face",new(0,.222f,.207f),new(.586f,.102f,.035f),Ink.Steel);
            for (int i=0;i<3;i++)
                Dial(at,m,"Knob "+i,new(-.169f+i*.128f,.221f,.237f),.035f,.055f,Ink.Rubber);
            Dial(at,m,"Warm indicator",new(.231f,.218f,.231f),.018f,.024f,Ink.Lamp);
            Box(at,m,"Side label",new(.337f,-.016f,-.060f),new(.006f,.169f,.175f),Ink.Paper);
            for (int i=0;i<2;i++)
            {
                float x = i == 0 ? -.297f : .297f;
                Box(at,m,"Scuffed corner "+i,new(x,-.256f,.183f),new(.084f,.09f,.09f),Ink.Oxide);
                Box(at,m,"Handle post "+i,new(x*.55f,.342f,-.042f),new(.057f,.105f,.071f),Ink.Rubber);
            }
            Box(at,m,"Bent top handle",new(0,.397f,-.031f),new(.356f,.053f,.069f),Ink.Rubber,
                Quaternion.Euler(0,0,-4));
            Box(at,m,"Torn repair tape",new(.203f,-.114f,.226f),new(.122f,.137f,.012f),Ink.Paper,
                Quaternion.Euler(0,0,-13));
        }

        private static void Recorder(Transform at, Material[] m)
        {
            Box(at,m,"Bakelite recorder shell",new(0,0,0),new(.68f,.51f,.28f),Ink.Cabinet);
            Box(at,m,"Raised faceplate",new(0,.005f,.149f),new(.61f,.447f,.025f),Ink.Oxide);
            Box(at,m,"Reel window",new(0,.052f,.169f),new(.494f,.215f,.02f),Ink.Rubber);
            for(int i=0;i<2;i++)
            {
                var point = new Vector3(i==0 ? -.153f : .147f,.062f,.187f);
                Dial(at,m,"Reel "+i,point,.086f,.021f,Ink.Paper);
                Dial(at,m,"Reel centre "+i,point+Vector3.forward*.015f,.031f,.019f,Ink.Cabinet);
                for(int j=0;j<3;j++)
                {
                    float a = j*Mathf.PI*2/3f;
                    Dial(at,m,"Reel hole "+i+"-"+j,point+new Vector3(Mathf.Cos(a)*.049f,Mathf.Sin(a)*.049f,.018f),
                        .014f,.017f,Ink.Rubber);
                }
            }
            Box(at,m,"Tape bridge",new(0,-.010f,.189f),new(.256f,.018f,.012f),Ink.Steel);
            Box(at,m,"Creased masking strip",new(-.102f,.199f,.169f),new(.241f,.051f,.012f),Ink.Paper,
                Quaternion.Euler(0,0,-5));
            for(int i=0;i<3;i++)
                Box(at,m,"Transport key "+i,new(-.182f+i*.126f,-.159f,.174f),new(.093f,.063f,.04f),
                    i==2 ? Ink.Lamp : Ink.Rubber);
            for(int i=0;i<4;i++)
                Box(at,m,"Speaker vent "+i,new(.225f,-.117f-i*.020f,.165f),new(.065f,.009f,.018f),Ink.Rubber);
            Dial(at,m,"Jack ring",new(.268f,.205f,.171f),.019f,.024f,Ink.Steel);
            Box(at,m,"Bent belt clip",new(.097f,.007f,-.160f),new(.164f,.335f,.072f),Ink.Steel,
                Quaternion.Euler(0,0,8));
        }

        private static Sprite Icon(string key, bool feedback)
        {
            const int size = 96;
            var canvas = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = (x + .5f) / size, py = (y + .5f) / size;
                float jitter = ((x * 19 ^ y * 31) & 7) * .0012f;
                bool body = Box2(px,py,.18f,.18f,.82f,.79f);
                bool window = Box2(px,py,.23f,.42f,.77f,.66f);
                bool mark = feedback
                    ? Disk(px,py,.49f,.455f,.19f+jitter) || Box2(px,py,.29f,.79f,.71f,.89f) &&
                      !Box2(px,py,.35f,.80f,.65f,.84f)
                    : Disk(px,py,.35f,.54f,.092f+jitter) || Disk(px,py,.65f,.54f,.092f+jitter);
                bool cut = feedback ? Disk(px,py,.49f,.455f,.137f-jitter) :
                    Disk(px,py,.35f,.54f,.034f) || Disk(px,py,.65f,.54f,.034f);
                var ochre = new Color32(196,166,110,255);
                var bone = new Color32(234,216,169,255);
                var black = new Color32(41,36,32,255);
                var paint = feedback ? new Color32(106,139,123,255) : new Color32(151,83,59,255);
                Color32 pixel = body ? paint : new Color32(0,0,0,0);
                if (body && (px < .22f+jitter || px > .78f-jitter || py < .22f+jitter || py > .75f-jitter))
                    pixel = black;
                if (window && !feedback) pixel = black;
                if (mark && !cut) pixel = bone;
                if (feedback && Disk(px,py,.49f,.455f,.052f)) pixel = ochre;
                if (Disk(px,py,.72f,.716f,.027f)) pixel = new Color32(229,105,58,255);
                if (!feedback && Box2(px,py,.31f,.29f,.67f,.33f)) pixel = ochre;
                if (feedback && Box2(px,py,.27f,.685f,.58f,.722f)) pixel = ochre;
                canvas.SetPixel(x,y,pixel);
            }
            canvas.Apply();
            string path = Models + "/" + key + "-stamp.png";
            File.WriteAllBytes(path, canvas.EncodeToPNG());
            Object.DestroyImmediate(canvas);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static bool Box2(float x,float y,float x0,float y0,float x1,float y1) =>
            x >= x0 && x <= x1 && y >= y0 && y <= y1;
        private static bool Disk(float x,float y,float cx,float cy,float radius) =>
            (x-cx)*(x-cx)+(y-cy)*(y-cy) < radius*radius;

        private static void Dial(Transform root, Material[] m, string label, Vector3 at, float radius, float depth, Ink ink)
        {
            Part(root,m,label,PrimitiveType.Cylinder,at,new Vector3(radius*2,depth*.5f,radius*2),ink,
                Quaternion.Euler(90,0,0));
        }

        private static void Box(Transform root, Material[] m, string label, Vector3 at, Vector3 size, Ink ink,
            Quaternion? rotation = null)
        {
            Part(root,m,label,PrimitiveType.Cube,at,size,ink,rotation ?? Quaternion.identity);
        }

        private static void Part(Transform root, Material[] m, string label, PrimitiveType type,
            Vector3 at, Vector3 scale, Ink ink, Quaternion rotation)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = label;
            part.transform.SetParent(root, false);
            part.transform.SetLocalPositionAndRotation(at, rotation);
            part.transform.localScale = scale;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.GetComponent<MeshRenderer>().sharedMaterial = m[(int)ink];
        }
    }
}
