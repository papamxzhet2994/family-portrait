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
            Debug.Log("CHILDHOOD I baked nine skinned actors with nine clips each.");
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
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(art+name+".fbx");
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
                mounted.transform.localScale=model.transform.localScale;
                var skin=mounted.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
                var mat=LoadMaterial(Root+"Materials/"+source+"-Skin.mat",Shader.Find("Universal Render Pipeline/Lit"));
                string normalPath=art+"SkinNormal.png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(normalPath);
                if (importer.textureType!=TextureImporterType.NormalMap)
                {
                    importer.textureType=TextureImporterType.NormalMap;
                    importer.sRGBTexture=false;
                    importer.SaveAndReimport();
                }
                var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(art+"Skin.png");
                var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                if (!albedo || !normal) throw new InvalidOperationException("Missing skin maps for "+source);
                mat.SetTexture("_MetallicGlossMap",null);
                mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetTexture("_BaseMap",albedo);
                mat.SetTexture("_BumpMap",normal);
                mat.SetFloat("_BumpScale",.71f);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_Smoothness",source is "Tick" or "Mite" or "WindUp" ? .33f : .19f);
                mat.SetFloat("_Metallic",source=="WindUp" ? .16f : 0f);
                mat.SetColor("_BaseColor",Color.white);
                EditorUtility.SetDirty(mat);
                skin.sharedMaterial=mat;
                var bounds=skin.localBounds;
                bounds.Expand(bounds.size*.54f);
                skin.localBounds=bounds;

                var anim=chart.gameObject.AddComponent<Animation>();
                anim.playAutomatically=false;
                var states=new[] { "Idle","Chase","Reposition","Spawn","Telegraph","Attack","Recovery","Hurt","Death" };
                for(int i=0;i<states.Length;i++)
                    SaveClip(name,states[i],ChildhoodISecondWaveClips.Bake(name,states[i],chart,pose));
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
                    mouth.SetParent(skin.bones.Single(b=>b.name=="JawUpper"),false);
                    mouth.position = pose.TransformPoint(new Vector3(0f, .345f, .52f));
                }
                behavior.Configure((Stage02Enemy.Archetype)((int)Stage02Enemy.Archetype.Mite+index),chart,null,null,mouth);
                var so=new SerializedObject(behavior);
                so.FindProperty("legacyAnimation").objectReferenceValue=anim;
                so.FindProperty("minorParticleMaterial").objectReferenceValue=particle;
                so.FindProperty("obstacleMask").intValue=3329;
                const string strikes="Assets/_Game/Floors/ChildhoodI/Resources/ChildhoodStrikes/";
                var surface=AssetDatabase.LoadAssetAtPath<Material>(strikes+"Surface.mat");
                var contact=AssetDatabase.LoadAssetAtPath<Mesh>(strikes+name+".asset");
                if (!surface || !contact) throw new InvalidOperationException("Missing solid strike for "+name);
                so.FindProperty("strikeMesh").objectReferenceValue=contact;
                so.FindProperty("strikeMaterial").objectReferenceValue=surface;
                if (name=="Spitter")
                {
                    var spit=AssetDatabase.LoadAssetAtPath<Mesh>(strikes+"Spittle.asset");
                    if (!spit) throw new InvalidOperationException("Missing Spitter projectile");
                    so.FindProperty("shotMesh").objectReferenceValue=spit;
                    so.FindProperty("shotMaterial").objectReferenceValue=surface;
                }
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
