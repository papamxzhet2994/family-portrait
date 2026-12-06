using System.IO;
using FamilyPortrait.Childhood;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodItemArt
    {
        private static CatalogPickup BuildAlternate(bool chorus)
        {
            string key = chorus ? "Chorus" : "SecondVoice";
            string path = Models + "/" + key + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                return prefab.GetComponent<CatalogPickup>();

            var m = chorus
                ? Palette(key,new(123,66,47,255),new(163,110,70,255),new(49,38,33,255),
                    new(143,123,86,255),new(220,192,132,255),new(195,114,80,255))
                : Palette(key,new(54,77,76,255),new(95,105,95,255),new(41,43,41,255),
                    new(127,133,117,255),new(201,184,129,255),new(204,93,50,255));
            var root = new GameObject(key);
            var hero = new GameObject("Floating instrument").transform;
            hero.SetParent(root.transform, false);
            hero.localPosition = new Vector3(0,.52f,0);
            hero.localRotation = Quaternion.Euler(12,21,-8);
            Box(root.transform,m,"Tape-marked pedestal",new(0,.027f,0),new(.87f,.054f,.66f),Ink.Rubber);
            Box(root.transform,m,"Worn wrapping",new(0,.057f,0),new(.79f,.012f,.59f),Ink.Paper);
            if (chorus) MusicBox(hero,m);
            else Intercom(hero,m);

            var pickup = root.AddComponent<CatalogPickup>();
            var props = new SerializedObject(pickup);
            props.FindProperty("visual").objectReferenceValue = hero;
            props.FindProperty("interactionRadius").floatValue = 1.35f;
            props.FindProperty("itemId").stringValue = chorus ? "chorus" : "second_voice";
            props.FindProperty("title").stringValue = chorus ? "Хор" : "Второй голос";
            props.FindProperty("description").stringValue = chorus
                ? "Три более слабые волны вместо одной"
                : "Ослабленная волна уходит назад";
            props.FindProperty("icon").objectReferenceValue = AlternateStamp(key,chorus);
            props.ApplyModifiedPropertiesWithoutUndo();
            prefab = PrefabUtility.SaveAsPrefabAsset(root,path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CatalogPickup>();
        }

        private static void MusicBox(Transform at, Material[] m)
        {
            Box(at,m,"Plywood case",new(0,-.076f,0),new(.66f,.30f,.44f),Ink.Cabinet);
            Box(at,m,"Worn velvet well",new(0,.086f,0),new(.59f,.034f,.365f),Ink.Rubber);
            Box(at,m,"Grain on front",new(0,-.068f,.226f),new(.584f,.201f,.012f),Ink.Oxide);
            var lid = new GameObject("Opened lid").transform;
            lid.SetParent(at,false);
            lid.SetLocalPositionAndRotation(new Vector3(0,.118f,-.21f),Quaternion.Euler(-60,0,0));
            Box(lid,m,"Lid",new(0,0,.209f),new(.655f,.067f,.426f),Ink.Cabinet);
            Box(lid,m,"Inside label",new(0,.038f,.201f),new(.444f,.02f,.248f),Ink.Paper);
            for (int i=0;i<3;i++)
            {
                float x=(i-1)*.177f;
                Box(at,m,"Choir figure base "+i,new(x,.124f,.02f),new(.106f,.03f,.114f),Ink.Steel);
                Box(at,m,"Painted chorus robe "+i,new(x,.188f,.02f),new(.081f,.12f,.079f),
                    i==1 ? Ink.Lamp : Ink.Oxide,Quaternion.Euler(0,0,(i-1)*8));
                Dial(at,m,"Wooden face "+i,new(x,.275f,.044f),.043f,.062f,Ink.Paper);
            }
            Box(at,m,"Latch",new(0,-.025f,.24f),new(.132f,.092f,.034f),Ink.Steel);
            Box(at,m,"Turn key",new(.361f,-.091f,0),new(.083f,.028f,.144f),Ink.Steel);
        }

        private static void Intercom(Transform at, Material[] m)
        {
            Box(at,m,"Intercom enclosure",new(0,0,0),new(.59f,.59f,.30f),Ink.Cabinet);
            Box(at,m,"Perforated front plate",new(0,0,.158f),new(.524f,.515f,.023f),Ink.Steel);
            Box(at,m,"Inset grill",new(-.078f,.09f,.176f),new(.303f,.243f,.016f),Ink.Rubber);
            for(int i=0;i<6;i++)
                Box(at,m,"Grill slit "+i,new(-.078f,.011f+i*.031f,.189f),new(.266f,.010f,.006f),Ink.Oxide);
            Box(at,m,"Push to talk",new(-.073f,-.129f,.179f),new(.217f,.10f,.028f),Ink.Rubber);
            Dial(at,m,"Call light",new(.142f,-.157f,.182f),.028f,.026f,Ink.Lamp);
            Box(at,m,"Handset",new(.214f,.105f,.191f),new(.085f,.34f,.074f),Ink.Rubber,
                Quaternion.Euler(0,0,-12));
            Box(at,m,"Speaker cap",new(.243f,.246f,.207f),new(.124f,.091f,.091f),Ink.Oxide);
            Box(at,m,"Mouthpiece",new(.183f,-.026f,.202f),new(.122f,.085f,.092f),Ink.Oxide);
            Box(at,m,"Address sticker",new(-.098f,-.236f,.177f),new(.230f,.039f,.012f),Ink.Paper);
            for(int i=0;i<5;i++)
                Dial(at,m,"Coiled lead "+i,new(.230f-.033f*i,-.063f-.035f*i,.201f),.029f,.019f,Ink.Rubber);
        }

        private static Sprite AlternateStamp(string key,bool chorus)
        {
            const int size=96;
            var canvas=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var dark=new Color32(42,34,32,255);
            var cream=new Color32(225,201,146,255);
            var baseColor=chorus ? new Color32(143,88,52,255) : new Color32(87,112,106,255);
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float px=(x+.5f)/size, py=(y+.5f)/size;
                Color32 color=new(0,0,0,0);
                if (chorus)
                {
                    if(Box2(px,py,.17f,.20f,.83f,.49f)) color=dark;
                    if(Box2(px,py,.21f,.24f,.79f,.45f)) color=baseColor;
                    if(Box2(px,py,.20f,.68f,.78f,.75f)) color=baseColor;
                    for(int i=0;i<3;i++)
                    {
                        float cx=.31f+.19f*i;
                        if(Disk(px,py,cx,.59f,.054f) || Box2(px,py,cx-.035f,.43f,cx+.035f,.56f)) color=cream;
                    }
                    if(Box2(px,py,.46f,.28f,.54f,.34f)) color=cream;
                }
                else
                {
                    if(Box2(px,py,.20f,.18f,.80f,.82f)) color=dark;
                    if(Box2(px,py,.24f,.22f,.76f,.78f)) color=baseColor;
                    if(Box2(px,py,.32f,.48f,.55f,.68f)) color=dark;
                    if(px>.33f && px<.54f && py>.48f && py<.67f && (y%6)<2) color=cream;
                    if(Box2(px,py,.61f,.38f,.71f,.71f)) color=cream;
                    if(Disk(px,py,.41f,.33f,.033f)) color=new Color32(222,92,51,255);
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