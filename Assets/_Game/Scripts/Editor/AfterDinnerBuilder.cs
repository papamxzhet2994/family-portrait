using System.Collections.Generic;
using System.IO;

using FamilyPortrait.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class AfterDinnerBuilder
    {
        private const string Root = "Assets/_Game/Art/Environment/AfterDinner/";
        private const string RigPath = Root + "AfterDinner.prefab";

        [MenuItem("Family Portrait/CHILDHOOD I/Собрать свет в гостиной")]
        public static void Build()
        {
            var root = new GameObject("AfterDinner");
            try
            {
                ParquetFinish.Build();
                ParquetFinish.Weave(root.transform);
                var window = Spot(root,"Moon through transom", new(-8.1f,6.6f,3.4f), new(.72f,.2f,-1.23f),
                    new(.53f,.82f,1f), 340, 20, 72, .86f);
                window.cookie = Window();
                Spot(root,"Tungsten from hallway", new(4.6f,4.7f,-5.7f), new(.2f,.94f,-.8f),
                    new(1f,.62f,.35f), 88, 15, 79, .73f);
                Spot(root,"Cold rim", new(1.7f,4.2f,4.8f), new(.65f,1.4f,-1.2f),
                    new(.50f,.69f,1f), 72, 14, 95, 0);
                Spot(root,"Landing spill",new(-1.3f,3.75f,-3.15f),new(-.45f,.68f,5.8f),
                    new(1f,.77f,.54f), 55,13,78,0);
                Spot(root,"Floor bounce",new(-.64f,4.2f,1.67f),new(.6f,0,-5.7f),
                    new(.72f,.67f,.54f), 32,15,113,0);
                Spot(root,"Light under nursery door",new(-4.3f,1.9f,-6.8f),new(-4.5f,.2f,-4.9f),
                    new(.41f,.64f,.85f), 12,5,80,0);
                Spot(root,"Light across chairs",new(7f,2.1f,-4.5f),new(5.4f,.55f,-4.8f),
                    new(1f,.57f,.32f), 9,5,83,0);
                var air = Surface(root,"Window air",Resources.GetBuiltinResource<Mesh>("Cube.fbx"),"WindowAir");
                air.transform.localPosition = Vector3.up*2.35f;
                air.transform.localScale = new Vector3(16.4f,5.1f,12.4f);
                var motes = Surface(root,"Suspended dust",Dust(),"DustInLight");
                var rig = root.AddComponent<RoomLightRig>();
                InitialPrototypeBuilder.Configure(rig,("window",window),("air",air),("motes",motes),
                    ("notebook",AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Environment/Finishes/Notebook.mat")));
                var volume = root.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 6;
                volume.sharedProfile = Look();
                PrefabUtility.SaveAsPrefabAsset(root,RigPath);
            }
            finally { Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
        }

        internal static void Install(Transform shell)
        {
            if (!shell.Find("AfterDinner"))
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RigPath),shell);
            var boards = AssetDatabase.LoadAssetAtPath<Material>(Root+"Old Oak.mat");
            foreach (var surface in shell.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots = surface.sharedMaterials;
                bool changed = false;
                for(int i=0;i<slots.Length;i++)
                {
                    if(!slots[i] || slots[i].name!="Stage04 Floor BedroomParquet") continue;
                    slots[i]=boards;
                    changed=true;
                }
                if (!changed) continue;
                surface.sharedMaterials=slots;
                PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
            }
            foreach (var light in shell.Find("Stage 04 Interior").GetComponentsInChildren<Light>(true))
            {
                if (light.name == "Тёплый свет над ковром") light.enabled = false;
                else if (light.name == "Бледный свет экранов")
                {
                    light.color = new Color(.32f,.92f,1f);
                    light.intensity = 5.3f;
                }
                else if (light.name.Contains("BentSconce"))
                {
                    light.color = new Color(1f,.51f,.20f);
                    light.intensity = 7f;
                }
            }
        }

        private static Light Spot(GameObject root,string label,Vector3 position,Vector3 target,
            Color hue,float power,float reach,float cone,float shadow)
        {
            var light = new GameObject(label).AddComponent<Light>();
            light.transform.SetParent(root.transform,false);
            light.transform.localPosition = position;
            light.transform.localRotation = Quaternion.LookRotation(target-position);
            light.type = LightType.Spot;
            light.spotAngle = cone;
            light.innerSpotAngle = cone*.47f;
            light.range = reach;
            light.color = hue;
            light.intensity = power;
            light.shadows = shadow>0 ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = shadow;
            light.shadowBias = .045f;
            light.shadowNormalBias = .29f;
            light.shadowNearPlane = .3f;
            return light;
        }

        private static MeshRenderer Surface(GameObject root,string label,Mesh mesh,string shader)
        {
            var node = new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            node.transform.SetParent(root.transform,false);
            node.GetComponent<MeshFilter>().sharedMesh = mesh;
            var surface = node.GetComponent<MeshRenderer>();
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            string path=Root+shader+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat)
            {
                mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Root+shader+".shader"));
                AssetDatabase.CreateAsset(mat,path);
            }
            surface.sharedMaterial=mat;
            return surface;
        }

        private static VolumeProfile Look()
        {
            string path=Root+"Blue Hour.asset";
            var look=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(look) return look;
            look=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(look,path);
            var tone=look.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.Neutral);
            var grade=look.Add<ColorAdjustments>();
            grade.postExposure.Override(.06f);
            grade.contrast.Override(12);
            grade.saturation.Override(-16);
            var split=look.Add<SplitToning>();
            split.shadows.Override(new Color(.37f,.48f,.56f));
            split.highlights.Override(new Color(.59f,.51f,.41f));
            split.balance.Override(-18);
            var glow=look.Add<Bloom>();
            glow.intensity.Override(.27f);
            glow.threshold.Override(.89f);
            glow.scatter.Override(.62f);
            var vignette=look.Add<Vignette>();
            vignette.intensity.Override(.29f);
            vignette.smoothness.Override(.58f);
            foreach(var part in look.components)
            {
                part.name=part.GetType().Name;
                part.hideFlags=HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(part,look);
            }
            EditorUtility.SetDirty(look);
            return look;
        }

        private static Texture2D Window()
        {
            const int size=512;
            string path=Root+"Transom.png";
            var image=new Texture2D(size,size,TextureFormat.RGB24,false,true);
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=(x+.5f)/size-.5f,v=(y+.5f)/size-.5f;
                float a=u*.963f+v*.27f,b=v*.963f-u*.27f;
                float edge=Min(.332f-Abs(a),.258f-Abs(b));
                float frame=Min(Abs(Abs(a)-.11f)-.012f,Abs(b-.08f)-.014f);
                float blinds=Abs(Repeat(b+.31f,.077f)-.0385f)-.005f;
                frame=Min(frame,blinds+.001f*Sin(a*36));
                float pane=SmoothStep(0,1,(Min(edge,frame)+.009f)/.021f);
                float streak=PerlinNoise(a*165+4,b*9+5)*.11f;
                float dirt=PerlinNoise(a*18+1,b*17+2)*.18f;
                float curtain=SmoothStep(.14f,1f,(.32f-Abs(a))/.095f);
                pixels[y*size+x]=Color.white*(pane*curtain*(.97f-dirt-streak));
            }
            image.SetPixels32(pixels);
            File.WriteAllBytes(path,image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.sRGBTexture=false;
            importer.mipmapEnabled=true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Mesh Dust()
        {
            var random=new System.Random(1406);
            float Sample() => (float)random.NextDouble();
            var vertices=new List<Vector3>();
            var uv=new List<Vector4>();
            var indices=new List<int>();
            for(int i=0;i<630;i++)
            {
                int start=vertices.Count;
                Vector3 p=new(Sample()*14-7,.40f+Sample()*3.25f,Sample()*10-5);
                float phase=Sample()*61f, radius=Sample();
                for(int j=0;j<4;j++)
                {
                    vertices.Add(p);
                    uv.Add(new Vector4(j%2*2-1,j/2*2-1,phase,radius));
                }
                indices.AddRange(new[]{start,start+1,start+2,start+2,start+1,start+3});
            }
            string path=Root+"Lint.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create=!mesh;
            if(create) mesh=new Mesh();
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            mesh.bounds=new Bounds(Vector3.up*2,new Vector3(16,5,12));
            if(create) AssetDatabase.CreateAsset(mesh,path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
