using System.IO;
using FamilyPortrait.Childhood;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodItemArt
    {
        private static CatalogPickup BuildChargeItem(bool overdrive)
        {
            string key = overdrive ? "Overdrive" : "Distortion";
            string path = Models + "/" + key + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                return prefab.GetComponent<CatalogPickup>();

            var m = overdrive
                ? Palette(key,new(116,67,44,255),new(165,107,59,255),new(55,43,33,255),
                    new(130,113,80,255),new(228,190,115,255),new(230,125,48,255))
                : Palette(key,new(69,72,82,255),new(111,107,123,255),new(31,32,39,255),
                    new(145,140,130,255),new(217,196,143,255),new(196,74,63,255));
            var root = new GameObject(key);
            var visual = new GameObject("Floating instrument").transform;
            visual.SetParent(root.transform, false);
            visual.localPosition = new Vector3(0,.52f,0);
            visual.localRotation = Quaternion.Euler(12,21,-8);
            Box(root.transform,m,"Plywood pickup marker",new(0,.025f,0),new(.85f,.05f,.64f),Ink.Rubber);
            Box(root.transform,m,"Faded paper mat",new(0,.053f,0),new(.76f,.012f,.56f),Ink.Paper);
            if (overdrive) ValveBox(visual,m);
            else FloorPedal(visual,m);

            var pickup = root.AddComponent<CatalogPickup>();
            var props = new SerializedObject(pickup);
            props.FindProperty("visual").objectReferenceValue = visual;
            props.FindProperty("interactionRadius").floatValue = 1.35f;
            props.FindProperty("itemId").stringValue = overdrive ? "overdrive" : "distortion";
            props.FindProperty("title").stringValue = overdrive ? "Перегруз" : "Искажение";
            props.FindProperty("description").stringValue = overdrive
                ? "Удерживай атаку: заряженный крик усилит следующую волну"
                : "+12% к урону, +24% к радиусу; фронт волны искажается";
            props.FindProperty("icon").objectReferenceValue = ChargeStamp(key,overdrive);
            props.ApplyModifiedPropertiesWithoutUndo();
            prefab = PrefabUtility.SaveAsPrefabAsset(root,path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CatalogPickup>();
        }

        private static void FloorPedal(Transform at, Material[] m)
        {
            Box(at,m,"Bent steel pedal body",new(0,0,0),new(.56f,.59f,.24f),Ink.Cabinet);
            Box(at,m,"Recessed face",new(0,.028f,.128f),new(.497f,.51f,.027f),Ink.Oxide);
            Box(at,m,"Black grip",new(0,-.132f,.156f),new(.426f,.197f,.045f),Ink.Rubber);
            for (int i=0;i<6;i++)
                Box(at,m,"Grip rib "+i,new(-.163f+i*.065f,-.132f,.185f),new(.017f,.16f,.019f),Ink.Cabinet);
            for (int i=0;i<3;i++)
            {
                float x=(i-1)*.142f;
                Dial(at,m,"Control bezel "+i,new(x,.153f,.159f),.048f,.027f,Ink.Steel);
                Dial(at,m,"Control knob "+i,new(x,.153f,.181f),.037f,.043f,Ink.Rubber);
            }
            Box(at,m,"Torn chevron left",new(-.104f,.021f,.152f),new(.205f,.025f,.012f),Ink.Paper,Quaternion.Euler(0,0,-13));
            Box(at,m,"Torn chevron right",new(.095f,.023f,.152f),new(.185f,.025f,.012f),Ink.Paper,Quaternion.Euler(0,0,16));
            Dial(at,m,"Clip indicator",new(0,.239f,.162f),.021f,.024f,Ink.Lamp);
        }

        private static void ValveBox(Transform at, Material[] m)
        {
            Box(at,m,"Bakelite base",new(0,-.169f,0),new(.60f,.235f,.35f),Ink.Cabinet);
            Box(at,m,"Brass valve deck",new(0,-.035f,0),new(.548f,.067f,.31f),Ink.Steel);
            for (int i=0;i<2;i++)
            {
                float x=i==0 ? -.14f : .141f;
                Box(at,m,"Ceramic seat "+i,new(x,.018f,.015f),new(.177f,.047f,.174f),Ink.Paper);
                Box(at,m,"Valve bulb "+i,new(x,.158f,.012f),new(.142f,.243f,.134f),Ink.Oxide,Quaternion.Euler(0,0,i==0? -7:5));
                Box(at,m,"Warm filament "+i,new(x,.157f,.083f),new(.037f,.128f,.017f),Ink.Lamp);
                Box(at,m,"Metal cap "+i,new(x,.282f,.012f),new(.151f,.049f,.141f),Ink.Rubber);
            }
            Box(at,m,"Bent carry guard",new(0,.347f,-.047f),new(.46f,.036f,.056f),Ink.Rubber);
            for(int i=0;i<2;i++)
                Box(at,m,"Guard support "+i,new(i==0?-.218f:.218f,.166f,-.061f),new(.043f,.35f,.047f),Ink.Rubber);
            Dial(at,m,"Front fuse terminal",new(.191f,-.166f,.181f),.044f,.030f,Ink.Lamp);
            Box(at,m,"Old volts label",new(-.082f,-.176f,.182f),new(.250f,.071f,.015f),Ink.Paper);
        }

        private static Sprite ChargeStamp(string key,bool valves)
        {
            const int size=96;
            var canvas=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var dark=new Color32(42,34,32,255);
            var cream=new Color32(225,201,146,255);
            var lamp=new Color32(222,112,54,255);
            var paint=valves ? new Color32(151,93,53,255) : new Color32(95,94,123,255);
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float px=(x+.5f)/size, py=(y+.5f)/size;
                Color32 color=new(0,0,0,0);
                if (valves)
                {
                    if(Box2(px,py,.17f,.18f,.83f,.46f)) color=dark;
                    if(Box2(px,py,.22f,.22f,.78f,.42f)) color=paint;
                    for(int i=0;i<2;i++)
                    {
                        float cx=.35f+.29f*i;
                        if(Box2(px,py,cx-.092f,.43f,cx+.092f,.78f)) color=dark;
                        if(Box2(px,py,cx-.060f,.46f,cx+.060f,.74f)) color=cream;
                        if(Box2(px,py,cx-.02f,.49f,cx+.02f,.70f)) color=lamp;
                    }
                    if(Box2(px,py,.36f,.29f,.635f,.33f)) color=cream;
                }
                else
                {
                    if(Box2(px,py,.18f,.17f,.82f,.83f)) color=dark;
                    if(Box2(px,py,.22f,.21f,.78f,.79f)) color=paint;
                    if(Box2(px,py,.27f,.26f,.73f,.45f)) color=dark;
                    for(int i=0;i<3;i++)
                        if(Disk(px,py,.33f+i*.17f,.66f,.043f)) color=cream;
                    if(px>.29f && px<.71f && Mathf.Abs(py-(.525f+Mathf.Abs(px-.5f)*.23f))<.021f) color=cream;
                    if(Disk(px,py,.50f,.745f,.027f)) color=lamp;
                }
                canvas.SetPixel(x,y,color);
            }
            canvas.Apply();
            string path=Models+"/"+key+"-stamp.png";
            File.WriteAllBytes(path,canvas.EncodeToPNG());
            Object.DestroyImmediate(canvas);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.mipmapEnabled=false;
            importer.alphaIsTransparency=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}