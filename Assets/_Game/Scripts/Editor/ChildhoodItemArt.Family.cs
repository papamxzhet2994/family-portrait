using System.IO;
using FamilyPortrait.Childhood;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodItemArt
    {
        private static CatalogPickup BuildFamilyItem(bool gift)
        {
            string key = gift ? "SisterGift" : "LastCookie";
            string path = Models + "/" + key + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                return prefab.GetComponent<CatalogPickup>();

            var m = gift
                ? Palette(key,new(113,64,73,255),new(164,104,121,255),new(55,40,44,255),
                    new(109,139,125,255),new(213,190,154,255),new(206,123,98,255))
                : Palette(key,new(111,62,38,255),new(178,113,64,255),new(65,40,32,255),
                    new(139,91,68,255),new(216,189,145,255),new(208,149,83,255));

            var root = new GameObject(key);
            var visual = new GameObject("Floating keepsake").transform;
            visual.SetParent(root.transform, false);
            visual.localPosition = new Vector3(0,.52f,0);
            visual.localRotation = Quaternion.Euler(12,21,-8);
            Box(root.transform,m,"Worn display mat",new(0,.025f,0),new(.84f,.05f,.64f),Ink.Rubber);
            Box(root.transform,m,"Scrap of pale paper",new(0,.053f,0),new(.74f,.010f,.54f),Ink.Paper);
            if(gift) Bracelet(visual,m);
            else Cookie(visual,m);

            var pickup = root.AddComponent<CatalogPickup>();
            var props = new SerializedObject(pickup);
            props.FindProperty("visual").objectReferenceValue = visual;
            props.FindProperty("interactionRadius").floatValue = 1.35f;
            props.FindProperty("itemId").stringValue = gift ? "sister_gift" : "last_cookie";
            props.FindProperty("title").stringValue = gift ? "Подарок Сони" : "Последнее печенье";
            props.FindProperty("description").stringValue = gift
                ? "Один раз спасает от смерти и оставляет 2 здоровья"
                : "+1 к максимуму здоровья и мгновенное лечение на 2";
            props.FindProperty("icon").objectReferenceValue = FamilyStamp(key,gift);
            props.ApplyModifiedPropertiesWithoutUndo();
            prefab = PrefabUtility.SaveAsPrefabAsset(root,path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CatalogPickup>();
        }

        private static void Bracelet(Transform at, Material[] m)
        {
            Box(at,m,"Folded lilac envelope",new(0,-.044f,0),new(.62f,.063f,.47f),Ink.Cabinet);
            Box(at,m,"Creased flap",new(0,-.004f,-.044f),new(.56f,.025f,.30f),Ink.Oxide,Quaternion.Euler(0,6,0));
            Box(at,m,"Paper message",new(-.032f,.018f,-.035f),new(.45f,.019f,.312f),Ink.Paper,Quaternion.Euler(0,-11,0));
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8f;
                Vector3 pos=new(Mathf.Cos(a)*.189f,.048f,Mathf.Sin(a)*.146f);
                Ink color=i%4==0 ? Ink.Steel : i%2==0 ? Ink.Paper : Ink.Cabinet;
                Part(at,m,"Bead "+i,PrimitiveType.Sphere,pos,new(.074f,.067f,.070f),color,Quaternion.identity);
            }
            Box(at,m,"Hand-painted love charm left",new(-.037f,.052f,.166f),new(.083f,.028f,.073f),Ink.Lamp,Quaternion.Euler(0,35,0));
            Box(at,m,"Hand-painted love charm right",new(.031f,.052f,.167f),new(.083f,.028f,.073f),Ink.Lamp,Quaternion.Euler(0,-35,0));
        }

        private static void Cookie(Transform at, Material[] m)
        {
            Box(at,m,"Crinkled wax wrapper",new(0,-.031f,0),new(.65f,.044f,.47f),Ink.Paper,Quaternion.Euler(0,14,0));
            Box(at,m,"Crumpled wrapper fold left",new(-.236f,-.010f,.09f),new(.14f,.041f,.344f),Ink.Steel,Quaternion.Euler(0,31,9));
            Box(at,m,"Crumpled wrapper fold right",new(.253f,-.008f,-.073f),new(.151f,.041f,.303f),Ink.Steel,Quaternion.Euler(7,-31,0));
            string meshPath=Models+"/LastCookie-Bite.asset";
            Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(mesh==null)
            {
                mesh = BiteMesh();
                AssetDatabase.CreateAsset(mesh,meshPath);
            }
            var piece=new GameObject("Bitten biscuit",typeof(MeshFilter),typeof(MeshRenderer));
            piece.transform.SetParent(at,false);
            piece.GetComponent<MeshFilter>().sharedMesh=mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterials=new[]{m[(int)Ink.Lamp],m[(int)Ink.Oxide]};
            var chipPositions=new[]{new Vector2(-.105f,.071f),new Vector2(.025f,.095f),new Vector2(-.022f,-.066f),
                new Vector2(-.147f,-.058f),new Vector2(.106f,-.074f),new Vector2(.126f,.021f),new Vector2(-.031f,.143f)};
            int i=0;
            foreach(Vector2 position in chipPositions)
            {
                float size=.028f+.014f*(i%3);
                Box(at,m,"Chocolate chip "+i,new(position.x,.076f,position.y),new(size,.022f,size*.78f),
                    Ink.Rubber,Quaternion.Euler(0,19f*i,0));
                i++;
            }
            for(i=0;i<5;i++)
                Box(at,m,"Biscuit crumb "+i,new(.219f-.017f*i,-.003f,.14f+.024f*(i%3)),
                    new(.026f-i*.002f,.025f,.023f),Ink.Oxide,Quaternion.Euler(9*i,29*i,0));
        }

        private static Mesh BiteMesh()
        {
            const int count=32;
            var vertices=new Vector3[2+count*2];
            vertices[0]=new Vector3(0,.071f,0);
            vertices[1]=new Vector3(0,.004f,0);
            var caps=new int[count*6];
            var rim=new int[count*6];
            for(int i=0;i<count;i++)
            {
                float angle=i*2f*Mathf.PI/count;
                float r=.213f+Mathf.Sin(i*2.7f)*.006f;
                if(i>=2 && i<=7)
                    r*=.58f+.033f*Mathf.Abs(i-4f);
                vertices[2+i]=new Vector3(Mathf.Cos(angle)*r,.071f,Mathf.Sin(angle)*r*.89f);
                vertices[2+i+count]=new Vector3(vertices[2+i].x*.97f,.004f,vertices[2+i].z*.97f);
                int a=2+i, b=2+(i+1)%count, c=a+count, d=b+count, j=i*6;
                caps[j]=0; caps[j+1]=b; caps[j+2]=a;
                caps[j+3]=1; caps[j+4]=c; caps[j+5]=d;
                rim[j]=a; rim[j+1]=b; rim[j+2]=c;
                rim[j+3]=b; rim[j+4]=d; rim[j+5]=c;
            }
            var mesh=new Mesh{name="Bitten biscuit",vertices=vertices,subMeshCount=2};
            mesh.SetTriangles(caps,0);
            mesh.SetTriangles(rim,1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Sprite FamilyStamp(string key,bool gift)
        {
            const int size=96;
            var canvas=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var dark=new Color32(57,38,35,255);
            var salmon=new Color32(185,112,113,255);
            var cream=new Color32(224,195,149,255);
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float px=(x+.5f)/size, py=(y+.5f)/size;
                Color32 color=new(0,0,0,0);
                if (gift)
                {
                    if(Box2(px,py,.19f,.22f,.81f,.72f)) color=dark;
                    if(Box2(px,py,.22f,.25f,.78f,.69f)) color=salmon;
                    for(int i=0;i<12;i++)
                    {
                        float a=i*Mathf.PI/6f;
                        if(Disk(px,py,.5f+Mathf.Cos(a)*.22f,.49f+Mathf.Sin(a)*.16f,.039f))
                            color=i%3==0 ? new Color32(93,143,128,255) : cream;
                    }
                    if(Disk(px,py,.50f,.33f,.048f)) color=new Color32(218,113,70,255);
                }
                else
                {
                    if(Disk(px,py,.49f,.50f,.33f) && !Disk(px,py,.74f,.72f,.13f)) color=dark;
                    if(Disk(px,py,.49f,.52f,.30f) && !Disk(px,py,.74f,.72f,.15f)) color=new Color32(196,133,77,255);
                    if(Disk(px,py,.33f,.46f,.040f)||Disk(px,py,.45f,.64f,.032f)||
                        Disk(px,py,.53f,.36f,.044f)||Disk(px,py,.64f,.51f,.048f)) color=dark;
                    if(Disk(px,py,.78f,.70f,.026f)||Disk(px,py,.80f,.76f,.018f)) color=cream;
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