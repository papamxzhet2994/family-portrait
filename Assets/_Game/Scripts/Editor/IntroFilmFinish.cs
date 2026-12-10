using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    /// <summary>Set finish, practical lighting, and the opening camera's private renderer.</summary>
    public static class IntroFilmFinish
    {
        private const string ScenePath = "Assets/_Game/Scenes/Intro.unity";
        private const string MeshPath = "Assets/_Game/Art/Models/IntroModernSet/Film Finish Geometry.asset";
        private const string MaterialPath = "Assets/_Game/Art/Materials/Intro/ModernSet/Film Finish Walnut.mat";
        private const string RendererPath = "Assets/Settings/Intro_Film_Renderer.asset";
        private const string SourceArt = "Assets/_Game/Art/Materials/Intro/ModernSet/";
        private const string LightingMark = "Film finish | sideboard practical";

        [MenuItem("Family Portrait/Cinematics/Finish film lighting and set")]
        public static void Apply()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var roots=scene.GetRootGameObjects();
            var director=roots.Select(r=>r.GetComponent<PlayableDirector>()).Single(d=>d!=null);
            var timeline=(TimelineAsset)director.playableAsset;
            var picture=(IntroPicture)director.GetGenericBinding(timeline.GetOutputTracks().OfType<IntroShotTrack>().Single());
            var serial=new SerializedObject(picture);
            var profile=((Volume)serial.FindProperty("apartmentLook").objectReferenceValue).sharedProfile;
            var rig=((GameObject)serial.FindProperty("modernLightRig").objectReferenceValue).transform;
            var apartment=roots.Single(r=>r.name=="Apartment · connected sets").transform;
            var dining=apartment.Cast<Transform>().Single(r=>r.Find("Birthday table")!=null);
            if(rig.Find(LightingMark)!=null || AssetDatabase.LoadMainAssetAtPath(MeshPath)!=null)
                throw new InvalidOperationException("Film finish already authored. Restore the source scene before rebaking.");

            var renderer=PrivateRenderer();
            Register(renderer,"Assets/Settings/PC_RPAsset.asset");
            Register(renderer,"Assets/Settings/Mobile_RPAsset.asset");
            var camera=picture.GetComponent<Camera>().GetUniversalAdditionalCameraData();
            camera.SetRenderer(1);
            EditorUtility.SetDirty(camera);

            Transform Find(string name)=>apartment.GetComponentsInChildren<Transform>(true).Single(r=>r.name==name);
            Light LightNamed(string name)=>Find(name).GetComponent<Light>();
            var key=LightNamed("Faces · warm bounce");
            PointAt(key,new(-.95f,2.38f,.46f),new(.58f,1.10f,1.58f));
            key.color=Hex("#FFD5A7");
            key.spotAngle=92f; key.innerSpotAngle=49f;
            key.shadowStrength=.89f; key.shadowBias=.011f; key.shadowNormalBias=.061f;
            key.shadowNearPlane=.085f;
            var dusk=LightNamed("Dining window | sky softbox");
            PointAt(dusk,new(-2.87f,2.16f,2.84f),new(-.26f,1.19f,1.13f));
            dusk.color=Hex("#9EC6ED"); dusk.intensity=2.95f; dusk.innerSpotAngle=51f;
            var rim=LightNamed("Dining window | far rim");
            PointAt(rim,new(.57f,2.22f,2.99f),new(.30f,1.00f,1.48f));
            rim.color=Hex("#B2C7F3"); rim.intensity=1.16f;
            var softFill=LightNamed("Table lamp | soft face bounce");
            softFill.intensity=.63f; softFill.color=Hex("#FFE0BB");
            LightNamed("Soft bounce above the table").intensity=.23f;
            LightNamed("Photo wall bounce").intensity=.09f;
            var tv=LightNamed("Television spill");
            tv.color=Hex("#A2C7D4"); tv.intensity=.35f;
            var kicker=new GameObject(LightingMark).AddComponent<Light>();
            kicker.transform.SetParent(rig,false);
            PointAt(kicker,new(3.21f,1.98f,1.31f),new(2.36f,1.17f,1.48f));
            kicker.type=LightType.Spot; kicker.color=Hex("#F7BE91");
            kicker.range=2.99f; kicker.spotAngle=72f; kicker.innerSpotAngle=36f; kicker.intensity=1.64f;
            kicker.lightmapBakeType=LightmapBakeType.Realtime;
            var hall=LightNamed("Hall | amber pool");
            hall.shadowStrength=.82f; hall.shadowBias=.013f; hall.shadowNormalBias=.07f;
            var bedroom=LightNamed("Bedroom | blue hour");
            bedroom.shadowStrength=.74f; bedroom.shadowBias=.013f; bedroom.shadowNormalBias=.07f;
            RenderSettings.ambientSkyColor=Hex("#5D687A");
            RenderSettings.ambientEquatorColor=Hex("#354051");
            RenderSettings.ambientGroundColor=Hex("#3B302A");

            if(profile.TryGet(out Tonemapping tone)){tone.mode.Override(TonemappingMode.ACES);EditorUtility.SetDirty(tone);}
            if(profile.TryGet(out ColorAdjustments grade))
            {
                grade.contrast.Override(5.5f); grade.saturation.Override(5f);
                grade.colorFilter.Override(Hex("#FFF9F3")); EditorUtility.SetDirty(grade);
            }
            if(profile.TryGet(out Bloom bloom))
            {
                bloom.threshold.Override(1.05f); bloom.intensity.Override(.23f); bloom.scatter.Override(.52f);
                EditorUtility.SetDirty(bloom);
            }
            if(profile.TryGet(out DepthOfField blur))
            {
                blur.gaussianMaxRadius.Override(1.26f); blur.highQualitySampling.Override(true); EditorUtility.SetDirty(blur);
            }
            if(profile.TryGet(out SplitToning split))
            {
                split.shadows.Override(Hex("#8295AC")); split.highlights.Override(Hex("#AD957A"));
                split.balance.Override(4f); EditorUtility.SetDirty(split);
            }
            EditorUtility.SetDirty(profile);
            Dress(dining);

            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save the finished film scene.");
            AssetDatabase.SaveAssets();
            Debug.Log("FP_FILM_FINISH wrote private renderer, shaped practical lighting, and rounded furniture.");
        }

        // Set after the material pass: shape the midtones without flattening the practical pools.
        [MenuItem("Family Portrait/Cinematics/Refine readable faces and corridor trim")]
        public static void Refine()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Node(string name)=>all.Single(t=>t.name==name);
            var camera=Node("Opening camera").GetComponent<IntroPicture>();
            var profile=((Volume)new SerializedObject(camera).FindProperty("apartmentLook").objectReferenceValue).sharedProfile;
            var kicker=Node(LightingMark).GetComponent<Light>();
            PointAt(kicker,new(.95f,1.94f,-.37f),new(2.40f,1.25f,1.10f));
            kicker.color=Hex("#E8D3C4"); kicker.range=3.96f; kicker.spotAngle=84f;
            kicker.innerSpotAngle=49f; kicker.intensity=2.54f;
            EditorUtility.SetDirty(kicker);
            var roomFill=Node("Bedroom | bedside shade spill").GetComponent<Light>();
            PointAt(roomFill,new(9.90f,1.99f,.71f),new(11.02f,1.36f,-.45f));
            roomFill.color=Hex("#EAD2B4");roomFill.intensity=1.38f;
            EditorUtility.SetDirty(roomFill);
            RenderSettings.ambientSkyColor=Hex("#667689");
            RenderSettings.ambientEquatorColor=Hex("#454F5D");
            RenderSettings.ambientGroundColor=Hex("#483B33");
            if(!profile.TryGet(out LiftGammaGain lift))
            {
                lift=profile.Add<LiftGammaGain>();
                lift.name=nameof(LiftGammaGain);
                lift.hideFlags=HideFlags.HideInHierarchy|HideFlags.HideInInspector;
                AssetDatabase.AddObjectToAsset(lift,profile);
            }
            lift.gamma.Override(new Vector4(1f,1f,1f,.057f));
            EditorUtility.SetDirty(lift); EditorUtility.SetDirty(profile);
            var renderer=AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
            var feature=(ScriptableRendererFeature)new SerializedObject(renderer).FindProperty("m_RendererFeatures")
                .GetArrayElementAtIndex(0).objectReferenceValue;
            var data=new SerializedObject(feature);
            var settings=data.FindProperty("m_Settings");
            settings.FindPropertyRelative("Intensity").floatValue=.83f;
            settings.FindPropertyRelative("DirectLightingStrength").floatValue=.40f;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(feature);

            // Door contact, mirror, bed and wardrobe remain exactly where the actors expect them.
            // Replace visual meshes and finishes only; do not touch any colliders or animated anchors.
            var wood=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var cloth=AssetDatabase.LoadAllAssetsAtPath(MaterialPath).OfType<Material>()
                .Single(m=>m.name=="Film tea-stained cotton");
            var meshes=new Dictionary<(Vector3,float),Mesh>();
            foreach(var node in all)
            {
                if(!node.gameObject.activeInHierarchy || !node.TryGetComponent(out MeshFilter mesh) ||
                    !node.TryGetComponent(out MeshRenderer view) || node.localScale.x<=0 ||
                    node.localScale.y<=0 || node.localScale.z<=0) continue;
                float r;
                Material mat=wood;
                switch(node.name)
                {
                    case "Door frame near jamb": case "Door frame far jamb": case "Door frame lintel":
                    case "Mirror frame side": case "Mirror frame cap": r=.012f;break;
                    case "Wooden door": case "Bed frame": r=.013f;break;
                    case "Door handle": case "Latch rosette": r=.008f;mat=null;break;
                    case "Sagging mattress": case "Pillow": r=.035f;mat=cloth;break;
                    default:continue;
                }
                if(mesh.sharedMesh!=null && mesh.sharedMesh.name.StartsWith("Rounded film trim",StringComparison.Ordinal)) continue;
                var key=(node.localScale,r);
                if(!meshes.TryGetValue(key,out var bevel))
                {
                    bevel=RoundBox(node.localScale,r,"film trim "+node.name);
                    AssetDatabase.AddObjectToAsset(bevel,MeshPath);
                    meshes.Add(key,bevel);
                }
                mesh.sharedMesh=bevel;
                PrefabUtility.RecordPrefabInstancePropertyModifications(mesh);
                EditorUtility.SetDirty(mesh);
                if(mat!=null){view.sharedMaterial=mat;PrefabUtility.RecordPrefabInstancePropertyModifications(view);EditorUtility.SetDirty(view);}
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save the final lit film set.");
            AssetDatabase.SaveAssets();
            Debug.Log("FP_FILM_FACE_READABILITY adjusted facial fill and added rounded hall and bedroom trim.");
        }


        private static ScriptableRendererData PrivateRenderer()
        {
            var original=AssetDatabase.LoadAssetAtPath<ScriptableRendererData>("Assets/Settings/PC_Renderer.asset");
            var copy=UnityEngine.Object.Instantiate(original);
            copy.name="Intro Film Renderer";
            AssetDatabase.CreateAsset(copy,RendererPath);
            var data=new SerializedObject(copy);
            var features=data.FindProperty("m_RendererFeatures");
            if(features.arraySize!=1) throw new InvalidOperationException("Expected one base renderer feature.");
            var feature=(ScriptableRendererFeature)features.GetArrayElementAtIndex(0).objectReferenceValue;
            var ao=UnityEngine.Object.Instantiate(feature);
            ao.name="Contact shadows - opening only";
            AssetDatabase.AddObjectToAsset(ao,copy);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ao,out string _,out long id);
            features.GetArrayElementAtIndex(0).objectReferenceValue=ao;
            data.FindProperty("m_RendererFeatureMap").GetArrayElementAtIndex(0).longValue=id;
            data.ApplyModifiedPropertiesWithoutUndo();
            var settings=new SerializedObject(ao);
            var item=settings.FindProperty("m_Settings");
            item.FindPropertyRelative("Intensity").floatValue=1.04f;
            item.FindPropertyRelative("DirectLightingStrength").floatValue=.54f;
            item.FindPropertyRelative("Radius").floatValue=.22f;
            item.FindPropertyRelative("Falloff").floatValue=20f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ao);
            EditorUtility.SetDirty(copy);
            return copy;
        }

        private static void Register(ScriptableRendererData renderer,string path)
        {
            var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            var data=new SerializedObject(asset);
            var renderers=data.FindProperty("m_RendererDataList");
            if(renderers.arraySize!=1 || data.FindProperty("m_DefaultRendererIndex").intValue!=0)
                throw new InvalidOperationException("The private film renderer must be appended without changing existing cameras.");
            renderers.arraySize=2;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue=renderer;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void Dress(Transform dining)
        {
            Material Clone(string source,string name,Color tint,float roughness)
            {
                var old=AssetDatabase.LoadAssetAtPath<Material>(SourceArt+source+".mat");
                var m=new Material(old){name=name};
                m.SetColor("_BaseColor",tint); m.SetFloat("_Smoothness",1f-roughness);
                return m;
            }
            var wood=Clone("Hand-oiled walnut","Film satin walnut",Hex("#CCB294"),.57f);
            AssetDatabase.CreateAsset(wood,MaterialPath);
            var cotton=Clone("Woven table linen","Film tea-stained cotton",Hex("#C3BAA7"),.81f);
            var upholstery=Clone("Burgundy wool","Film faded check upholstery",Hex("#9D726B"),.89f);
            var oldPrint=Clone("Warm uncoated stock","Film aged paper",Hex("#DAC4A8"),.72f);
            foreach(var m in new[]{cotton,upholstery,oldPrint}) AssetDatabase.AddObjectToAsset(m,wood);
            wood.SetFloat("_BumpScale",.28f);
            cotton.SetFloat("_BumpScale",.34f);
            bool created=false;
            var meshes=new Dictionary<(Vector3,float),Mesh>();
            Mesh Store(Mesh mesh)
            {
                if(!created){AssetDatabase.CreateAsset(mesh,MeshPath); created=true;}
                else AssetDatabase.AddObjectToAsset(mesh,MeshPath);
                return mesh;
            }

            var nodes=dining.GetComponentsInChildren<Transform>(true);
            foreach(var node in nodes)
            {
                var filter=node.GetComponent<MeshFilter>();
                var view=node.GetComponent<MeshRenderer>();
                if(filter==null || view==null) continue;
                float r=0f;
                Material mat=null;
                switch(node.name)
                {
                    case "Solid walnut tabletop": r=.019f;mat=wood;break;
                    case "Square tapered leg": r=.009f;mat=wood;break;
                    case "Back top rail": r=.014f;mat=wood;break;
                    case "Back upright": case "Front leg": r=.008f;mat=wood;break;
                    case "Back slat": case "Seat rail": r=.006f;mat=wood;break;
                    case "Padded seat": r=.024f;mat=upholstery;break;
                    case "Overhanging top": r=.016f;mat=wood;break;
                    case "Sideboard carcass": r=.011f;mat=wood;break;
                    case "Walnut frame": r=.006f;mat=wood;break;
                    case "Paper mat": r=.002f;mat=oldPrint;break;
                    case "Table cloth": r=.008f;mat=cotton;break;
                    case "CRT case": r=.028f;break;
                    case "Front bezel": case "Rounded screen surround": r=.013f;break;
                    case "Folded paper napkin": r=.003f;break;
                }
                if(node.name.StartsWith("Drawer ",StringComparison.Ordinal) && !node.name.StartsWith("Drawer pull",StringComparison.Ordinal)){r=.007f;mat=wood;}
                if(r>0f)
                {
                    Vector3 size=node.localScale;
                    var signature=(size,r);
                    if(!meshes.TryGetValue(signature,out var mesh))
                        meshes[signature]=mesh=Store(RoundBox(size,r,node.name));
                    filter.sharedMesh=mesh;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                }
                if(node.name=="Loose folds over the front edge")
                {
                    filter.sharedMesh=Store(Cloth());
                    mat=cotton;
                }
                if(mat!=null)
                {
                    view.sharedMaterial=mat;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(view);
                }
                if(r>0f || mat!=null){EditorUtility.SetDirty(filter);EditorUtility.SetDirty(view);}
            }
        }

        private static Mesh RoundBox(Vector3 dims,float radius,string title)
        {
            if(dims.x<=0 || dims.y<=0 || dims.z<=0) throw new InvalidOperationException(title+" has invalid scale.");
            radius=Mathf.Min(radius,Mathf.Min(dims.x,dims.y,dims.z)*.46f);
            var half=dims*.5f;
            var inner=half-Vector3.one*radius;
            var verts=new List<Vector3>(); var norms=new List<Vector3>(); var uv=new List<Vector2>(); var tris=new List<int>();
            var faces=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            foreach(var n in faces)
            {
                var v=Mathf.Abs(n.y)>.9f ? Vector3.forward : Vector3.up;
                var u=Vector3.Cross(v,n);
                float wa=Mathf.Abs(Vector3.Dot(u,dims))*.5f, wb=Mathf.Abs(Vector3.Dot(v,dims))*.5f;
                float depth=Mathf.Abs(Vector3.Dot(n,half));
                float[] Axis(float w)=>new[]{-w,-w+radius*.38f,-w+radius,w-radius,w-radius*.38f,w};
                var xs=Axis(wa); var ys=Axis(wb);
                int start=verts.Count;
                for(int y=0;y<6;y++) for(int x=0;x<6;x++)
                {
                    var p=u*xs[x]+v*ys[y]+n*depth;
                    var q=new Vector3(Mathf.Clamp(p.x,-inner.x,inner.x),Mathf.Clamp(p.y,-inner.y,inner.y),Mathf.Clamp(p.z,-inner.z,inner.z));
                    var dir=(p-q).normalized;
                    var world=q+dir*radius;
                    verts.Add(new(world.x/dims.x,world.y/dims.y,world.z/dims.z));
                    norms.Add(Vector3.Scale(dir,dims).normalized);
                    uv.Add(new(xs[x]/(2f*wa)+.5f,ys[y]/(2f*wb)+.5f));
                    if(x<5 && y<5)
                    {
                        int a=start+x+y*6;
                        tris.AddRange(new[]{a,a+1,a+6,a+1,a+7,a+6});
                    }
                }
            }
            return Make("Rounded "+title,verts,uv,tris,norms);
        }

        private static Mesh Cloth()
        {
            var verts=new List<Vector3>(); var uv=new List<Vector2>();var tris=new List<int>();
            const int w=80,h=12;
            for(int y=0;y<=h;y++) for(int x=0;x<=w;x++)
            {
                float u=x/(float)w,v=y/(float)h;
                float folds=.52f*Mathf.Sin(61f*u+.28f)+.28f*Mathf.Sin(101f*u-.8f)+.20f*Mathf.Sin(29f*u);
                float hem=.017f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.88f,1f,v));
                verts.Add(new((u-.5f)*2.49f,-v*(.105f+.019f*folds)-hem,-.020f-v*(.012f+.022f*folds)));
                uv.Add(new(u*2.7f,1-v*.30f));
                if(x<w&&y<h){int a=y*(w+1)+x, b=a+w+1;tris.AddRange(new[]{a,a+1,b,a+1,b+1,b});}
            }
            return Make("Continuous stitched table hem",verts,uv,tris);
        }

        private static Mesh Make(string name,List<Vector3> v,List<Vector2> uv,List<int> t,List<Vector3> n=null)
        {
            var mesh=new Mesh{name=name};
            mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);
            if(n!=null) mesh.SetNormals(n);else mesh.RecalculateNormals();
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }

        private static void PointAt(Light source,Vector3 at,Vector3 aim)
        {
            source.transform.SetPositionAndRotation(at,Quaternion.LookRotation(aim-at));
            EditorUtility.SetDirty(source);
        }
        private static Color Hex(string hex)=>ColorUtility.TryParseHtmlString(hex,out var color)?color:Color.white;
    }
}
