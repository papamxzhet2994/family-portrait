using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Authoring-only: output remains ordinary meshes, materials and editable room prefabs.
    internal static class ChildhoodIISetDressingAuthor
    {
        private const string Root = "Assets/_Game/Floors/ChildhoodII/";
        private const string Folder = Root + "SetDressing/";
        private static Material Wood => AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Swollen mahogany.mat");
        private static Material Iron => AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Cold cast iron.mat");
        private static Material Silver => AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Window silver.mat");
        private static Material Paper;
        private static Material Frame;
        private static Material Shift;

        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
                AssetDatabase.CreateFolder(Root.TrimEnd('/'), "SetDressing");
            Paper = Artwork("Silver nitrate contact sheet", 101);
            Frame = Artwork("Clouded CRT test bars", 202);
            Shift = Artwork("Measured floor arc", 303);

            BuildDarkroom();
            Edit("ch2-supply-counter", "Stall with weighted drawers", group =>
            {
                MoveLegacyFixtures(group, "Damaged counter", "Loose counter top");
                InstallExchangeCounterArt(group.parent.Find("Authored set"));
                group.localRotation = Quaternion.Euler(0, 180f, 0);
                for (int i=0;i<4;i++)
                {
                    float x=2.75f+i*1.04f;
                    BakedExchangePart(group, "Sliding drawer "+i, new(x,.59f,-4.25f), "ExchangeRoutedDrawer_"+"DCBA"[i], "ExchangeWalnut");
                    BakedExchangePart(group, "Oval pull", new(x,.62f,-4.1f), "ExchangeStampedBrassBail", "ExchangeWalnut");
                    if (i%2==0)
                        Sheet(group,"Stamped stock card",Paper,new(x,.98374f,-4.56f),new(.44f,.67f),-13+i*29,true);
                }
                BakedCounterAccessory(group, "Iron counter scale", new(4.66f,1.04f,-4.7f), "CounterScaleBody",
                    BargainArt + "FP_BargainDesk_CastIron.mat", BargainArt + "FP_BargainDesk_TarnishedBrass.mat",
                    BargainArt + "FP_BargainDesk_FadedPaper.mat", BargainArt + "FP_BargainDesk_FadedInk.mat");
                BakedCounterAccessory(group, "Dent in scale pan", new(4.66f,1.24f,-4.69f), "CounterScalePan",
                    BargainArt + "FP_BargainDesk_TarnishedBrass.mat");
                BakedCounterAccessory(group, "Thread spool", new(2.94f,1.04f,-4.62f), "CounterThreadSpool",
                    "Assets/_Game/Resources/ChildhoodIFurniture/TallWardrobe/FPR_TallWardrobe.mat",
                    Root + "RoomSurfaces/Threadbare green fabric.mat");
                Hanger(group, "Claims without owners", new(-5.3f,.62f,-5.56f),4, .44f);
                Sheet(group,"Hatched inventory area",Shift,new(3.55f,.015f,-3.3f),new(3.6f,1.0f),6,true);
            });
            Edit("ch2-static-archive", "Cold wall of CRT ghosts", group =>
            {
                MoveLegacyFixtures(group, "Monitor casing", "Clouded CRT glass", "Dead scan line", "Bent TV trolley");
                group.localRotation = Quaternion.Euler(0, 180f, 0);
                for (int i=0;i<4;i++)
                {
                    float x=(i<2?-1f:1f)*(3.48f+i%2*1.48f);
                    Sheet(group,"Calibrated phosphor "+(i+1),Frame,new(x,1.22f,-4.32f),new(.83f,.72f),i*4-7);
                    Profile(group,"Worn aerial socket",Iron,new(x+.18f,1.86f,-5.02f),
                        new(.16f,.13f),new(.10f,.072f),.12f,8);
                    Hanger(group, "Hanging repair ticket",new(x-.27f,1.01f,-4.22f),1,.25f);
                }
                for(int i=0;i<2;i++)
                    Sheet(group,"Wide service paint",Shift,new(i==0?-4.49f:4.49f,.011f,-3.21f),
                        new(2.97f,1.15f),i==0?-11:13,true);
                ChildhoodIIStaticArchiveArt.Apply(group.parent);
            });
            Edit("ch2-nursery-stage", "Ripped hanging stage flats", group =>
            {
                MoveLegacyFixtures(group, "Buckled puppet-stage slat", "Tumbled toy block");
                InstallLegacyNurseryStageArt(group.parent.Find("Authored set"));
                group.localRotation = Quaternion.Euler(0, 180f, 0);
                for(int i=0;i<6;i++)
                {
                    float x=(i<3?-1f:1f)*(2.65f+i%3*1.29f);
                    Profile(group,"Dented puppet mask stand",Wood,new(x,.06f,-4.82f),
                        new(.18f,.15f),new(.32f,.11f),.89f+i%3*.16f,6);
                    Sheet(group,"Puppet's blank face",Paper,new(x,.68f+i%3*.17f,-4.70f),new(.46f,.58f),i%2==0?13:-13);
                }
                Sheet(group,"Missing stage circle",Shift,new(4.65f,.012f,2.1f),new(2.86f,2.45f),68,true);
                Sheet(group,"Missing stage circle",Shift,new(-4.65f,.012f,2.1f),new(2.86f,2.45f),144,true);
            });
            Edit("ch2-mirror-seam","Loose silvering on the wall",group =>
                Hanger(group,"Photographs reflected backwards", new(4.48f,1.19f,-5.60f),5,.45f));

            AssetDatabase.SaveAssets();
        }

        // Legacy save-only nursery-stage art. Keep authored TRS and the independent hanging face prints intact.
        private const string LegacyNurseryStageArt = Root + "RoomSurfaces/LegacyNurseryStageArt/";

        private static void InstallLegacyNurseryStageArt(Transform set)
        {
            if (set == null) throw new System.InvalidOperationException("Missing legacy nursery stage set.");
            var slats = set.Cast<Transform>().Where(t => t.name == "Buckled puppet-stage slat").OrderBy(t => t.localPosition.x).ToArray();
            var blocks = set.Cast<Transform>().Where(t => t.name == "Tumbled toy block").OrderBy(t => t.localPosition.x).ToArray();
            if (slats.Length != 6 || blocks.Length != 6)
                throw new System.InvalidOperationException("Expected six legacy stage slats and six toy blocks.");
            var wood = AssetDatabase.LoadAssetAtPath<Material>(Root + "RoomSurfaces/WardrobeFragments/FPR_CH2_DetachedOakLeaf.mat");
            var toy = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Resources/ChildhoodIFurniture/WoodBuildingBlocks/FPR_WoodBuildingBlocks.mat");
            string[] slatVariants = { "3", "1", "2", "1", "3", "2" };
            string[] toyVariants = { "Ochre", "Green", "Red", "Blue", "Ochre", "Red" };
            for (int i = 0; i < 6; i++)
            {
                ConfigureLegacyNurseryPart(slats[i], "LegacyStageSlat_" + slatVariants[i], wood);
                ConfigureLegacyNurseryPart(blocks[i], "LegacyStageToyBlock_" + toyVariants[i], toy);
            }
        }

        private static void ConfigureLegacyNurseryPart(Transform part, string meshName, Material material)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(LegacyNurseryStageArt + meshName + ".asset");
            if (!mesh || !material || mesh.subMeshCount != 1)
                throw new System.InvalidOperationException("Missing approved legacy nursery model: " + meshName);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = new[] { material };
        }

        private static void BuildDarkroom()
        {
            const string id="ch2-negative-darkroom";
            GameObject baseRoom=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Rooms/ch2-folded-luggage.prefab");
            var room=new GameObject(id);
            try
            {
                var shell=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Rooms/Cold apartment shell.prefab");
                PrefabUtility.InstantiatePrefab(shell,room.transform);
                var group=Group(room.transform,"Silver nitrate darkroom");
                group.localRotation=Quaternion.Euler(0,180f,0);
                var oldCase=baseRoom.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="HardshellSuitcase");
                var caseCopy=Object.Instantiate(oldCase.gameObject, group, false);
                caseCopy.name=oldCase.name;
                caseCopy.transform.localPosition=new Vector3(3.4f,0f,-2.62f);
                caseCopy.transform.localRotation=Quaternion.Euler(-90f, -22f, 0);
                for(int i=0;i<3;i++)
                {
                    float x=-4.6f+i*.77f;
                    Profile(group,"Bent rack support",Wood,new(x,0f,-4.77f),new(.12f,.13f),new(.10f,.10f),1.43f+i%2*.18f,7);
                    Profile(group,"Stained developing dish",Iron,new(x,1.18f,-4.54f),new(.26f,.20f),new(.35f,.29f),.14f,8);
                    Sheet(group,"Unfinished print in bath",Paper,new(x+.04f,1.332f,-4.54f),new(.45f,.34f),13-i*11,true);
                }
                Hanger(group,"Wet contact sheets (west)",new(-4.24f,1.12f,-5.44f),7,.43f);
                Hanger(group,"Unlabelled contact sheets (east)",new(4.68f,1.14f,-5.48f),5,.47f);
                Hanger(group,"Lower print wire",new(4.68f,.47f,-5.36f),6,.32f);
                Sheet(group,"Large ruined negative",Paper,new(-6.34f,1.30f,-3.65f),new(1.0f,1.32f),-16f);
                Sheet(group,"Wall-sized proof",Paper,new(3.21f,1.48f,-5.18f),new(1.04f,1.37f),14f);
                for (int i=0;i<5;i++)
                    Profile(group,"Developing shelf brace",Wood,new(3.32f+i*.41f,0.28f,-4.41f),
                        new(.23f,.22f),new(.25f,.19f),.88f,7);
                for(int i=0;i<6;i++)
                    Sheet(group,"Dropped silver nitrate print",Paper,new(-2.2f+i*.78f,.011f,2.21f+i%3*.36f),
                        new(.39f-i*.01f,.56f),18+i*19,true);
                ChildhoodIIPrintWorkshopAuthor.Apply(group);
                var lamp=new GameObject("Cold safelight").AddComponent<Light>();
                lamp.transform.SetParent(group,false);
                lamp.transform.localPosition=new Vector3(-3.64f,1.71f,-3.99f);
                lamp.type=LightType.Point;lamp.color=new Color(.40f,.69f,.92f);lamp.range=4.4f;lamp.intensity=2.4f;
                lamp.shadows=LightShadows.None;
                var prefab=PrefabUtility.SaveAsPrefabAsset(room,Root+"Rooms/"+id+".prefab");
                var path=Root+"Layout/"+id+".asset";
                var data=AssetDatabase.LoadAssetAtPath<RoomTemplate>(path);
                if(data==null){data=ScriptableObject.CreateInstance<RoomTemplate>();AssetDatabase.CreateAsset(data,path);}
                var old=AssetDatabase.LoadAssetAtPath<RoomTemplate>(Root+"Layout/ch2-folded-luggage.asset");
                EditorUtility.CopySerialized(old,data);
                data.name=id;
                var so=new SerializedObject(data);
                so.FindProperty("identifier").stringValue=id;
                so.FindProperty("title").stringValue="Комната проявки";
                so.FindProperty("roomKinds").intValue=(int)RoomKind.Secret;
                so.FindProperty("weight").intValue=18;
                so.FindProperty("environment").objectReferenceValue=prefab;
                so.FindProperty("fillColor").colorValue=new Color(.58f,.78f,.89f,1f);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            finally{Object.DestroyImmediate(room);}
        }

        private static Transform Group(Transform parent,string title)
        {
            var g=new GameObject(title);g.transform.SetParent(parent,false);return g.transform;
        }
        private const string ExchangeArt = Root + "RoomSurfaces/ExchangeCounterArt/";

        private static void ConfigureExchangePart(Transform part, string meshName, params string[] materials)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ExchangeArt + meshName + ".asset");
            var slots = materials.Select(m => AssetDatabase.LoadAssetAtPath<Material>(ExchangeArt + m + ".mat")).ToArray();
            if (!mesh || slots.Any(m => !m) || mesh.subMeshCount != slots.Length)
                throw new System.InvalidOperationException("Missing approved exchange counter art: " + meshName);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = slots;
        }

        private static void InstallExchangeCounterArt(Transform set)
        {
            if (set == null) throw new System.InvalidOperationException("Missing authored counter set.");
            var bodies = set.Cast<Transform>().Where(t => t.name == "Damaged counter").OrderBy(t => t.localPosition.x).ToArray();
            var tops = set.Cast<Transform>().Where(t => t.name == "Loose counter top").OrderBy(t => t.localPosition.x).ToArray();
            if (bodies.Length != 4 || tops.Length != 4)
                throw new System.InvalidOperationException("Expected four authored exchange counter sections.");
            for (int i=0; i<4; i++)
            {
                ConfigureExchangePart(bodies[i], "ExchangeOpenCounter_"+"ABCD"[i], "ExchangePaint", "ExchangeWalnut");
                ConfigureExchangePart(tops[i], "ExchangeSlimWorktop", "ExchangeTop");
            }
        }

        private static Transform BakedExchangePart(Transform p,string title,Vector3 pos,string meshName,params string[] materials)
        {
            var t=Group(p,title);t.localPosition=pos;
            t.gameObject.AddComponent<MeshFilter>();
            t.gameObject.AddComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            ConfigureExchangePart(t,meshName,materials);
            return t;
        }

        private const string CounterAccessoryArt = Root + "RoomSurfaces/CounterAccessoryArt/";
        private const string BargainArt = "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIISpecialArt/BargainDeskPaymentTray/";

        private static Transform BakedCounterAccessory(Transform p, string title, Vector3 pos, string meshName, params string[] materialPaths)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(CounterAccessoryArt + meshName + ".asset");
            var materials = materialPaths.Select(m => AssetDatabase.LoadAssetAtPath<Material>(m)).ToArray();
            if (!mesh || materials.Any(m => !m) || mesh.subMeshCount != materials.Length)
                throw new System.InvalidOperationException("Missing approved counter accessory art: " + meshName);
            var t = Group(p, title);
            t.localPosition = pos;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        private static void MoveLegacyFixtures(Transform updated, params string[] prefixes)
        {
            var set = updated.parent.Find("Authored set");
            if (set == null) return;
            foreach (Transform item in set)
            {
                if (!prefixes.Any(prefix => item.name.StartsWith(prefix, StringComparison.Ordinal)) ||
                    item.localPosition.z > 0) continue;
                var position = item.localPosition;
                item.localPosition = new Vector3(-position.x, position.y, -position.z);
                item.localRotation = Quaternion.Euler(0,180f,0) * item.localRotation;
            }
        }

        private static void Edit(string id,string groupName,Action<Transform> edit)
        {
            var path=Root+"Rooms/"+id+".prefab";
            var prefab=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var old=prefab.transform.Find(groupName);
                if(old!=null)Object.DestroyImmediate(old.gameObject);
                var group = Group(prefab.transform,groupName);
                edit(group);
                ChildhoodIIPrintWorkshopAuthor.Apply(group);
                if(id=="ch2-supply-counter")ChildhoodIIStaticFootprintAuthor.Configure(prefab,id,true);
                PrefabUtility.SaveAsPrefabAsset(prefab,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }
        private static void Hanger(Transform group,string name,Vector3 centre,int count,float spacing)
        {
            var rack=Group(group,name);
            rack.localPosition=centre;
            var rail=Profile(rack,"Iron wire",Iron,Vector3.up*.62f,new(.015f,.014f),new(.015f,.014f),spacing*(count+.35f),6);
            rail.localRotation=Quaternion.Euler(0,0,-90);
            rail.localPosition-=Vector3.right*(spacing*(count+.35f)*.5f);
            for (int i=0;i<count;i++)
            {
                float x=(i-(count-1)*.5f)*spacing;
                float y=.29f+(i%3)*.10f;
                Sheet(rack,"Torn print "+(i+1),Paper,new(x,y,.023f+i%2*.03f),new(spacing*.86f,.45f+i%3*.08f),13-i*5);
                Profile(rack,"Twist of wire",Iron,new(x-.03f,.54f,.005f),new(.023f,.019f),new(.026f,.016f),.15f,6);
            }
        }

        private static Transform Profile(Transform p,string title,Material mat,Vector3 pos,
                Vector2 radius0,Vector2 radius1,float height,int sides)
        {
            string key=FormattableString.Invariant($"profile-{radius0.x}-{radius0.y}-{radius1.x}-{radius1.y}-{height}-{sides}").Replace(".","p");
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+key+".asset");
            if(mesh==null)
            {
                var vertices=new Vector3[sides*2+2];var uv=new Vector2[vertices.Length];var faces=new int[12*sides];
                for(int i=0;i<sides;i++)
                {
                    float t=(i+.5f)*Mathf.PI*2/sides, x=Mathf.Cos(t), z=Mathf.Sin(t);
                    float warp=1+.09f*Mathf.Sin(3*t);
                    vertices[i]=new Vector3(x*radius0.x*warp,0,z*radius0.y*warp);
                    vertices[i+sides]=new Vector3(x*radius1.x*warp + height*.045f,height,z*radius1.y*warp);
                    uv[i]=new((float)i/sides,0);uv[i+sides]=new((float)i/sides,1);
                    int n=(i+1)%sides, a=12*i;
                    (faces[a],faces[a+1],faces[a+2])=(i,i+sides,n);
                    (faces[a+3],faces[a+4],faces[a+5])=(n,i+sides,n+sides);
                    (faces[a+6],faces[a+7],faces[a+8])=(sides*2,i,n);
                    (faces[a+9],faces[a+10],faces[a+11])=(sides*2+1,n+sides,i+sides);
                }
                vertices[^1]=Vector3.up*height;
                mesh=SaveMesh(key,vertices,uv,faces);
            }
            return Surface(p,title,mat,pos,mesh);
        }
        private static void Sheet(Transform p,string title,Material mat,Vector3 pos,Vector2 size,float yaw,bool flat=false)
        {
            string key=mat==Shift?"Chipped edge paint mesh":"Curled print mesh";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+key+".asset");
            if(mesh==null)
            {
                var verts=new Vector3[]{ new(-.46f,-.5f,.021f),new(.38f,-.49f,0f),new(.5f,-.44f,.014f),
                    new(.47f,.49f,.018f),new(-.34f,.5f,-.013f),new(-.5f,.34f,.012f),new(.03f,0f,-.022f)};
                var uv=verts.Select(v=>new Vector2(v.x+.5f,v.y+.5f)).ToArray();
                var tris=new int[36];
                for(int i=0;i<6;i++){int j=(i+1)%6;int k=i*6;tris[k]=6;tris[k+1]=i;tris[k+2]=j;tris[k+3]=6;tris[k+4]=j;tris[k+5]=i;}
                mesh=SaveMesh(key,verts,uv,tris);
            }
            var t=Surface(p,title,mat,pos,mesh);
            t.localScale=new(size.x,size.y,flat?.14f:1);
            t.localRotation=flat ? Quaternion.Euler(90, yaw, 0) : Quaternion.Euler(0,yaw,0);
        }
        private static Mesh SaveMesh(string key,Vector3[] verts,Vector2[] uv,int[] tris)
        {
            var mesh=new Mesh{name=key,vertices=verts,uv=uv,triangles=tris};
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,Folder+key+".asset");
            return mesh;
        }
        private static Transform Surface(Transform p,string title,Material mat,Vector3 pos,Mesh mesh)
        {
            var t=Group(p,title);t.localPosition=pos;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return t;
        }
        private static Material Artwork(string title,int pattern)
        {
            string imagePath=Folder+title+".png";
            if(!File.Exists(imagePath))
            {
                const int size=96;
                var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
                var rng=new System.Random(pattern);
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {
                    float grit=((float)rng.NextDouble()-.5f)*.21f;
                    Color c;
                    if(pattern==101)
                    {
                        bool outer=x<7||x>88||y<7||y>88;
                        int box=(x-7)/27+(y>49?3:0);
                        float px=((x-7)%27-13)*.11f, py=(y%41-21)*.087f;
                        float vignette=Mathf.Exp(-(px*px+py*py*1.8f)*1.5f);
                        bool perforated=outer && y%9>3 && y%9<7 && (x<4||x>91);
                        float v=outer ? (perforated?.16f:.57f) : .15f + vignette*(.15f+(box%4)*.1f);
                        c=new Color(v*.91f,v*.98f,v*1.09f,1);
                    }
                    else if(pattern==202)
                    {
                        float scan=y%3!=0?.72f:.35f;
                        float vignette=Mathf.Clamp01(1-.94f*Vector2.Distance(new(x,y),new(48,48))/62f);
                        float v=(.30f+Mathf.Abs(Mathf.Sin(x*.044f+(y/9)*.43f))*.34f)*scan*vignette;
                        c=new Color(v*.63f,v*1.13f,v*1.30f,1);
                    }
                    else
                    {
                        float u=(x-48)/48f,v=(y-48)/48f;
                        float r=Mathf.Sqrt(u*u+v*v);
                        bool line=Mathf.Abs(r-.66f)<.024f || Mathf.Abs(u+.6f*v)<.028f&&r<.83f;
                        c=new Color(.56f,.62f,.6f,line&&rng.NextDouble()>.21?.62f:0f);
                    }
                    c.r=Mathf.Clamp01(c.r+grit); c.g=Mathf.Clamp01(c.g+grit); c.b=Mathf.Clamp01(c.b+grit);
                    tex.SetPixel(x,y,c);
                }
                tex.Apply();
                File.WriteAllBytes(imagePath,tex.EncodeToPNG());Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(imagePath,ImportAssetOptions.ForceSynchronousImport);
                if(AssetImporter.GetAtPath(imagePath) is TextureImporter importer)
                {
                    importer.filterMode=FilterMode.Bilinear;
                    importer.wrapMode=TextureWrapMode.Clamp;
                    importer.textureCompression=TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
            }
            string assetPath=Folder+title+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if(material==null)
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name=title};
                material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(imagePath));
                material.SetColor("_BaseColor",Color.white);
                material.SetFloat("_Cull",0);
                if(pattern==303)
                {
                    material.SetFloat("_AlphaClip",1);
                    material.SetFloat("_Cutoff",.42f);
                    material.EnableKeyword("_ALPHATEST_ON");
                    material.renderQueue=(int)RenderQueue.AlphaTest;
                }
                AssetDatabase.CreateAsset(material,assetPath);
            }
            return material;
        }
    }
}
