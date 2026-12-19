using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Enemies;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodIMinorActorsAuthor
    {
        private const string Root = "Assets/_Game/Floors/ChildhoodI/MinorEnemies/";
        private static readonly string[] Names = { "Mite", "Fly", "Dustling", "WindUp",
            "Tick", "Spitter", "Popper", "Splitter", "SplitterWhelp" };

        [MenuItem("Family Portrait/CHILDHOOD I/Bake second-wave minor enemies")]
        public static void BuildSecondWave()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var particle = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/Crumble flecks.mat");
            if (particle == null)
                throw new InvalidOperationException("Bake the first group before the second wave.");
            for (int i = 4; i < Names.Length; i++)
                Bake(i, particle);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("CHILDHOOD I baked second-wave models, materials, movement and Foley.");
        }

        [MenuItem("Family Portrait/CHILDHOOD I/Bake minor enemies")]
        public static void Build()
        {
            foreach (var directory in new[] { "Motion", "Materials", "Resources/ChildhoodIMinor/Actors" })
                Directory.CreateDirectory(Root + directory);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var particle = LoadMaterial(Root + "Materials/Crumble flecks.mat", shader);
            particle.SetFloat("_Surface", 1f);
            particle.SetFloat("_Blend", 0f);
            particle.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            particle.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            particle.SetInt("_ZWrite", 0);
            particle.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            particle.renderQueue = 3000;
            particle.SetTexture("_BaseMap", SoftFleck());
            EditorUtility.SetDirty(particle);

            for (int i = 0; i < Names.Length; i++)
                Bake(i, particle);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("CHILDHOOD I baked all four minor enemy prefabs with original FBX, surfaces, voices and nine clips each.");
        }

        private static Texture2D SoftFleck()
        {
            const string asset = Root + "Materials/Fiber fleck.png";
            var tex = new Texture2D(40,40,TextureFormat.RGBA32,false);
            var pixels = new Color[1600];
            for (int y=0;y<40;y++)
            for (int x=0;x<40;x++)
            {
                float u=(x-19.5f)/19.5f, v=(y-19.5f)/19.5f;
                float r=Mathf.Sqrt(u*u+v*v);
                float alpha=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((1f-r)/.55f));
                pixels[y*40+x]=new Color(1f,1f,1f,alpha*(.84f+.16f*Mathf.Cos(21f*u+17f*v)));
            }
            tex.SetPixels(pixels);
            File.WriteAllBytes(asset,tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(asset,ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
        }

        private static Material LoadMaterial(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            if (shader == null) throw new InvalidOperationException("URP shader missing: " + path);
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        private static void Bake(int index, Material particle)
        {
            string name=Names[index];
            bool whelp = name == "SplitterWhelp";
            string source = whelp ? "Splitter" : name;
            string art=Root+"Art/"+source+"/";
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(art+source+".fbx");
            if (model==null) throw new InvalidOperationException("Missing authored mesh "+name);
            var root=new GameObject(name);
            try
            {
                var chart=new GameObject("Visual").transform; chart.SetParent(root.transform,false);
                var pose=new GameObject("ActingRoot").transform; pose.SetParent(chart,false);
                var mounted=(GameObject)PrefabUtility.InstantiatePrefab(model,pose);
                mounted.name="Art";
                // The FBX root carries Blender's unit/basis conversion. Keep it
                // below the Unity-local acting root; clearing it shrinks and tips the art.
                mounted.transform.SetLocalPositionAndRotation(Vector3.zero,model.transform.localRotation);
                mounted.transform.localScale=model.transform.localScale * (whelp ? .84f : 1f);
                if (whelp)
                {
                    mounted.transform.localPosition = Vector3.right * .065f;
                    foreach (var joint in mounted.GetComponentsInChildren<Transform>(true))
                        if (joint.name is "BudR" or "LegR0" or "LegR1" ||
                            joint.name.StartsWith("Pulled split seam fiber", StringComparison.Ordinal))
                            joint.gameObject.SetActive(false);
                }
                Debug.Log($"{name} imported art basis {model.transform.localRotation.eulerAngles}; scale {model.transform.localScale}.");
                foreach (var renderer in mounted.GetComponentsInChildren<Renderer>(true))
                {
                    var mats=renderer.sharedMaterials;
                    for (int m=0;m<mats.Length;m++)
                    {
                        string surface=mats[m]?.name ?? throw new InvalidOperationException(name+" mesh has an empty material slot");
                        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(art+surface+".png");
                        if(texture==null) throw new InvalidOperationException(name+" has no mapped surface for "+surface);
                        var mat=LoadMaterial(Root+"Materials/"+source+"-"+surface+".mat",Shader.Find("Universal Render Pipeline/Lit"));
                        mat.SetTexture("_BaseMap",texture);
                        mat.SetColor("_BaseColor",Color.white);
                        mat.SetFloat("_Smoothness",surface is "Wing" or "Enamel" or "Chitin" or "Tin" ? .36f : .16f);
                        mat.SetFloat("_Metallic",surface is "Tin" or "Patina" ? .22f : .0f);
                        string surfacePath=art+surface+"-Surface.png";
                        if(AssetImporter.GetAtPath(surfacePath) is TextureImporter importer)
                        {
                            if(importer.sRGBTexture)
                            {
                                importer.sRGBTexture=false;
                                importer.alphaIsTransparency=false;
                                importer.SaveAndReimport();
                            }
                            mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(surfacePath));
                            mat.SetFloat("_Smoothness",1f);
                            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        }
                        if (surface=="Wing") mat.SetFloat("_Cull",0f);
                        if(surface is "Eye" or "Ivory")
                        {
                            mat.EnableKeyword("_EMISSION");
                            mat.SetColor("_EmissionColor",new Color(.17f,.12f,.06f));
                        }
                        EditorUtility.SetDirty(mat);
                        mats[m]=mat;
                    }
                    renderer.sharedMaterials=mats;
                }

                var anim=chart.gameObject.AddComponent<Animation>();
                anim.playAutomatically=false;
                var states=new[] { "Idle","Chase","Reposition","Spawn","Telegraph","Attack","Recovery","Hurt","Death" };
                for(int i=0;i<states.Length;i++)
                    BakeClip(name,index,states[i],chart,pose);
                AssetDatabase.SaveAssets();
                var animatorRecord=new SerializedObject(anim);
                var clips=animatorRecord.FindProperty("m_Animations");
                clips.arraySize=states.Length;
                for(int i=0;i<states.Length;i++)
                {
                    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Root+"Motion/"+name+"-"+states[i]+".anim");
                    if(clip==null||clip.name!=states[i])throw new InvalidOperationException("Bad serialized animation name "+states[i]);
                    clips.GetArrayElementAtIndex(i).objectReferenceValue=clip;
                    if(i==0)animatorRecord.FindProperty("m_Animation").objectReferenceValue=clip;
                }
                animatorRecord.ApplyModifiedPropertiesWithoutUndo();

                var controller=root.AddComponent<CharacterController>();
                // Adam's narrow point-blank sweep is centred at .63 m. Keep the small
                // whelp reachable at his feet while preserving its footprint.
                controller.height=new[] { .66f,.78f,.70f,.69f,.54f,.84f,.90f,.65f,.62f }[index];
                controller.radius=new[] { .23f,.23f,.27f,.26f,.29f,.30f,.32f,.28f,.17f }[index];
                controller.center=Vector3.up*(controller.height*.5f);
                controller.skinWidth=.025f;
                controller.stepOffset=.075f;
                controller.minMoveDistance=0f;
                var behavior=root.AddComponent<Stage02Enemy>();
                Transform mouth = null;
                if (name == "Spitter")
                {
                    mouth = new GameObject("Spit socket").transform;
                    mouth.SetParent(root.transform, false);
                    mouth.localPosition = new Vector3(0f, .43f, .39f);
                }
                behavior.Configure((Stage02Enemy.Archetype)((int)Stage02Enemy.Archetype.Mite+index),chart,null,null,mouth);
                var so=new SerializedObject(behavior);
                so.FindProperty("legacyAnimation").objectReferenceValue=anim;
                so.FindProperty("minorParticleMaterial").objectReferenceValue=particle;
                so.FindProperty("obstacleMask").intValue=3329;
                var sound=so.FindProperty("sound");
                foreach (var cue in new[] { ("spawn","Spawn"), ("movement","Move"), ("tell","Tell"), ("strike","Attack"), ("hurt","Hurt"),("death","Death") })
                {
                    var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Sound/"+source+"-"+cue.Item2+".wav");
                    if(clip==null) throw new InvalidOperationException("Missing Foley: "+name+" "+cue.Item2);
                    sound.FindPropertyRelative(cue.Item1).objectReferenceValue=clip;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root,Root+"Resources/ChildhoodIMinor/Actors/"+name+".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static AnimationClip BakeClip(string name, int kind, string state, Transform rig, Transform pose)
        {
            if (kind >= 4)
                return SaveClip(name, state, ChildhoodISecondWaveClips.Bake(name, state, rig, pose));
            bool gait=state is "Chase" or "Reposition";
            float time=state switch
            {
                "Idle"=>1.19f, "Chase" or "Reposition"=>kind==0?.42f:kind==1?.34f:kind==2?.90f:.67f,
                "Spawn"=>.45f,"Telegraph"=>kind==3?.43f:.31f,"Attack"=>kind==3?.54f:.28f,"Recovery"=>.48f,
                "Hurt"=>.21f,_=>.54f
            };
            bool loop=gait || state=="Idle";
            var clip=new AnimationClip { name=state, legacy=true, frameRate=48,
                wrapMode=loop?WrapMode.Loop:WrapMode.ClampForever };
            var bones=pose.GetComponentsInChildren<Transform>().Where(t=>t==pose ||
                t.name.StartsWith("Leg",StringComparison.Ordinal) || t.name.StartsWith("Wing",StringComparison.Ordinal) ||
                t.name.StartsWith("Wheel",StringComparison.Ordinal) || t.name.StartsWith("Jaw",StringComparison.Ordinal) ||
                t.name=="Key");
            foreach(var bone in bones)
            {
                string path=AnimationUtility.CalculateTransformPath(bone,rig);
                var q=new AnimationCurve[] {new(),new(),new(),new()};
                var y=new AnimationCurve();var z=new AnimationCurve();
                Quaternion previous=bone.localRotation;
                const int frames=36;
                for(int frame=0;frame<=frames;frame++)
                {
                    float t=frame/(float)frames, s=Mathf.Sin(t*Mathf.PI), release=Mathf.SmoothStep(0f,1f,t);
                    float wave=t*2f*Mathf.PI;
                    float shake=Mathf.Sin(wave*4f);
                    Vector3 axes=Vector3.zero;
                    float lift=0f,forward=0f;
                    if(bone==pose)
                    {
                        if (gait || state=="Idle")
                        {
                            lift=kind switch {0=>.031f*Mathf.Abs(Mathf.Sin(wave*2f)),1=>.08f+.066f*Mathf.Sin(wave),
                                2=>.064f*Mathf.Abs(Mathf.Sin(wave)),_=>.018f*Mathf.Sin(wave*2f)};
                            if(state=="Idle") lift*=.43f;
                            axes.z=(kind==2?7f:kind==1?11f:3f)*Mathf.Sin(wave);
                        }
                        else if(state=="Telegraph")
                        {
                            forward=-.082f*s;
                            lift=(kind==1?.11f:kind==2?-.048f:.023f)*s;
                            axes.x=(kind==3?-15f:kind==1?-22f:kind==2?7f:-11f)*s;
                            axes.z=kind==3?4.7f*shake*s:0f;
                        }
                        else if(state=="Attack")
                        {
                            lift=(kind==1?.16f:kind==0?.054f:0f)*s;
                            axes.x=(kind==1?34f:kind==3?14f:kind==0?24f:-12f)*s;
                            forward=.11f*s;
                        }
                        else if(state=="Hurt")
                        {
                            axes.z=22f*s;
                            axes.x=-13f*s;
                            lift=.047f*s;
                            forward=-.063f*s;
                        }
                        else if(state=="Death")
                        {
                            axes.z=(kind==3?94f:kind==1?-82f:kind==0?154f:19f)*release;
                            axes.x=(kind==2?64f:kind==0?18f:-32f)*release;
                            lift=kind==2?-.24f*release:kind==1?-.10f*release:.05f*s;
                            var squash=new AnimationCurve(new Keyframe(0,1f),new Keyframe(time*.48f,1.04f),
                                new Keyframe(time,kind==2?.09f:.74f));
                            clip.SetCurve(path,typeof(Transform),"localScale.y",squash);
                        }
                        else if(state=="Spawn") { lift=kind==1?.19f*s:.065f*s; axes.x=-16f*s; }
                        else if(state=="Recovery") { lift=.025f*s; axes.z=6f*s; }
                    }
                    else if(bone.name.StartsWith("Leg",StringComparison.Ordinal))
                    {
                        int n=bone.name[^1]-'0';
                        float phase=wave*(kind==0?3f:kind==2?1f:2f)+n*2.35f;
                        float swing=gait?Mathf.Sin(phase):state=="Death"?release*.85f:
                            state is "Attack" or "Hurt"?s*.68f:.08f*Mathf.Sin(phase);
                        axes.x=(kind==0?30f:kind==1?25f:19f)*swing;
                        axes.y=17f*swing*(n%2==0?1f:-1f);
                    }
                    else if(bone.name.StartsWith("Wing",StringComparison.Ordinal) && bone.name.Length==5)
                    {
                        float sign=bone.name.EndsWith("L",StringComparison.Ordinal)?-1f:1f;
                        float flutter=Mathf.Sin(wave*5f);
                        // The imported joint still uses its Blender-local axes below the basis root.
                        axes.y=sign*(state=="Death"?72f*release:state=="Telegraph"?-32f*s:43f*flutter);
                        axes.z=sign*9f*flutter;
                    }
                    else if (bone.name.StartsWith("Jaw",StringComparison.Ordinal))
                        axes.z=(bone.name.EndsWith("L",StringComparison.Ordinal)?1f:-1f)*(state=="Attack"?40f*s:11f*Mathf.Sin(wave));
                    else if (bone.name=="Key")
                        axes.z=state=="Telegraph"?720f*t:state=="Attack"?1080f*t:state=="Death"?310f*release:360f*t;
                    else if (bone.name.StartsWith("Wheel",StringComparison.Ordinal))
                        axes.x=state=="Attack"?720f*t:gait?360f*t:state=="Death"?108f*release:0f;

                    Quaternion rot=bone.localRotation*Quaternion.Euler(axes);
                    if(Quaternion.Dot(previous,rot)<0f) rot=new Quaternion(-rot.x,-rot.y,-rot.z,-rot.w);
                    previous=rot;
                    for(int i=0;i<4;i++) q[i].AddKey(t*time,rot[i]);
                    if(bone==pose)
                    {
                        y.AddKey(t*time,bone.localPosition.y+lift);
                        z.AddKey(t*time,bone.localPosition.z+forward);
                    }
                }
                for(int i=0;i<4;i++) clip.SetCurve(path,typeof(Transform),"localRotation."+"xyzw"[i],q[i]);
                if(bone==pose)
                {
                    clip.SetCurve(path,typeof(Transform),"localPosition.y",y);
                    clip.SetCurve(path,typeof(Transform),"localPosition.z",z);
                }
            }
            clip.EnsureQuaternionContinuity();
            return SaveClip(name, state, clip);
        }

        private static AnimationClip SaveClip(string name, string state, AnimationClip clip)
        {
            string asset=Root+"Motion/"+name+"-"+state+".anim";
            var previousClip=AssetDatabase.LoadAssetAtPath<AnimationClip>(asset);
            if(previousClip==null)
            {
                AssetDatabase.CreateAsset(clip,asset);
                clip.name=state;
                EditorUtility.SetDirty(clip);
                return clip;
            }
            EditorUtility.CopySerialized(clip,previousClip);
            previousClip.name=state;
            EditorUtility.SetDirty(previousClip);
            Object.DestroyImmediate(clip);
            return previousClip;
        }
    }
}
