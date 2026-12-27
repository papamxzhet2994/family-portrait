using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FamilyPortrait.Enemies;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodIIEnemyActorsAuthor
    {
        private const string Root = "Assets/_Game/Floors/ChildhoodII/";
        private const string Actors = Root + "EnemyActors/";
        private const string Moves = Actors + "Motion/";
        private const string First = Root + "EnemyArt/PuppetHollowTwins/";
        private const string Second = Root + "EnemyArt/GrudgeReflectionDoll/";
        private const string Audio = Root + "EnemySound/";
        private static readonly string[] States =
            { "Idle", "Chase", "Reposition", "Spawn", "Telegraph", "Attack", "Recovery", "Hurt", "Death" };

        private readonly struct Acting
        {
            public readonly string Name, Art;
            public readonly float Height, Radius;
            public Acting(string name, string art, float height, float radius)
            { Name=name;Art=art;Height=height;Radius=radius; }
        }

        private static readonly Acting[] Roster =
        {
            new("Puppet", First+"Puppet.prefab", 1.53f, .29f),
            new("Hollow", First+"Hollow.prefab", 1.49f, .32f),
            new("Twins", First+"TwinLeft.prefab", 1.40f, .28f),
            new("Grudge", Second+"Grudge.prefab", 1.66f, .46f),
            new("Reflection", Second+"Reflection.prefab", 1.55f, .31f),
            new("BrokenDoll", Second+"BrokenDoll.prefab", 1.34f, .30f)
        };

        [MenuItem("Family Portrait/CHILDHOOD II/Bake enemy actors and animation")]
        public static void Build()
        {
            Directory.CreateDirectory(Moves);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var characters = new List<Stage02Enemy>();
            for (int i = 0; i < Roster.Length; i++)
                characters.Add(BakeEnemy(Roster[i], (Stage02Enemy.Archetype)((int)Stage02Enemy.Archetype.Puppet + i)));
            // The original controls remain the source of the editable base takes.
            FamilyFoeBuilder.BindActors();
            const string assetPath = Root+"Resources/ChildhoodII/ChildhoodIIEnemies.asset";
            var asset=AssetDatabase.LoadAssetAtPath<ChildhoodIIEnemyRoster>(assetPath);
            if (asset == null)
            {
                asset=ScriptableObject.CreateInstance<ChildhoodIIEnemyRoster>();
                AssetDatabase.CreateAsset(asset,assetPath);
            }
            var roster = new SerializedObject(asset);
            var prefabs=roster.FindProperty("prefabs");
            prefabs.arraySize=characters.Count;
            for(int i=0;i<characters.Count;i++)prefabs.GetArrayElementAtIndex(i).objectReferenceValue=characters[i];
            roster.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("CHILDHOOD II: six serialized actors, nine base clips and one additive body accent each, eighteen original sounds.");
        }

        private static Stage02Enemy BakeEnemy(Acting actor, Stage02Enemy.Archetype type)
        {
            var root=new GameObject(actor.Name);
            try
            {
                var skeleton=new GameObject("Visual").transform;
                skeleton.SetParent(root.transform,false);
                var pose=new GameObject("Acting root").transform;
                pose.SetParent(skeleton,false);
                var primary = ImportArt(actor.Art, pose);
                GameObject secondary = null;
                if (type==Stage02Enemy.Archetype.Twins)
                {
                    secondary = ImportArt(First+"TwinRight.prefab", pose);
                    secondary.SetActive(false);
                }
                var rig=skeleton.gameObject.AddComponent<Animation>();
                rig.playAutomatically=false;
                foreach(string state in States)
                {
                    var clip=BakeClip(actor, type, state, skeleton, pose);
                    rig.AddClip(clip,state);
                    if (state=="Idle") rig.clip=clip;
                }
                // Additive joint performance lives in editable clips independently of the base take.
                var accent=AssetDatabase.LoadAssetAtPath<AnimationClip>(Moves+actor.Name+" Body accent.anim");
                if(accent==null)throw new InvalidOperationException("Missing body accent for "+actor.Name);
                rig.AddClip(accent,"Body accent");
                var mouth=new GameObject("Attack origin").transform;mouth.SetParent(root.transform,false);
                mouth.localPosition=new Vector3(0f,actor.Height*.68f,.24f);
                var controller=root.AddComponent<CharacterController>();controller.height=actor.Height;
                controller.radius=actor.Radius;controller.center=new Vector3(0f,actor.Height*.50f,0f);
                controller.skinWidth=.035f;controller.minMoveDistance=.001f;controller.stepOffset=.20f;
                var behavior=root.AddComponent<Stage02Enemy>();
                behavior.Configure(type,skeleton,null,null,mouth);
                var record=new SerializedObject(behavior);
                record.FindProperty("legacyAnimation").objectReferenceValue=rig;
                if (secondary!=null)
                {
                    record.FindProperty("twinLeftArt").objectReferenceValue=primary;
                    record.FindProperty("twinRightArt").objectReferenceValue=secondary;
                    var cord=new GameObject("Joined silk cord").AddComponent<LineRenderer>();
                    cord.transform.SetParent(root.transform,false);
                    cord.sharedMaterial=TwinMaterial();
                    cord.positionCount=4;cord.useWorldSpace=true;cord.widthMultiplier=.039f;
                    cord.numCapVertices=1;cord.enabled=false;
                    cord.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    record.FindProperty("twinCord").objectReferenceValue=cord;
                }
                var sound = record.FindProperty("sound");
                SetCue("tell","Warn");
                SetCue("strike","Attack");
                SetCue("death","Death");
                record.ApplyModifiedPropertiesWithoutUndo();
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,Actors+actor.Name+".prefab");
                if(prefab==null)throw new InvalidOperationException("Failed to save actor "+actor.Name);
                return prefab.GetComponent<Stage02Enemy>();

                void SetCue(string field,string suffix)
                {
                    var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Audio+actor.Name+"-"+suffix+".wav");
                    if(clip==null)throw new InvalidOperationException("Missing cue "+actor.Name+"-"+suffix);
                    sound.FindPropertyRelative(field).objectReferenceValue=clip;
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Material TwinMaterial()
        {
            const string path=Actors+"Thread of the Twins.mat";
            var asset=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (asset != null) return asset;
            asset=new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name="Thread of the Twins" };
            asset.SetColor("_BaseColor",new Color(.44f,.14f,.20f,1f));
            AssetDatabase.CreateAsset(asset,path);
            return asset;
        }

        private static GameObject ImportArt(string path, Transform parent)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(prefab==null)throw new InvalidOperationException("Missing original authored visual: "+path);
            if(prefab.GetComponentInChildren<MeshRenderer>(true)==null && prefab.GetComponentInChildren<SkinnedMeshRenderer>(true)==null)
                throw new InvalidOperationException("Visual contains no renderer: "+path);
            var spawned=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
            spawned.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            spawned.transform.localScale=Vector3.one;
            return spawned;
        }

        private static AnimationClip BakeClip(Acting actor, Stage02Enemy.Archetype type,string state,Transform visual,Transform pose)
        {
            bool loop=state is "Idle" or "Chase" or "Reposition";
            float length=state switch
            {
                "Idle"=>1.45f,"Chase" or "Reposition"=>.82f,"Spawn"=>.54f,"Telegraph"=>1.16f,
                "Attack"=>.63f,"Recovery"=>.91f,"Hurt"=>.24f,_=>.59f
            };
            var clip=new AnimationClip { name=state, legacy=true, frameRate=24, wrapMode=loop?WrapMode.Loop:WrapMode.ClampForever };
            ChildhoodIIBodyActing.Write(clip,visual,pose,type,state,length);
            if(type==Stage02Enemy.Archetype.Puppet)
            {
                foreach(string arm in new[] {"ArmL","ArmR"})
                {
                    Transform joint=pose.GetChild(0).Find(arm);
                    string pathToArm=AnimationUtility.CalculateTransformPath(joint,visual);
                    float restSize=joint.localScale.y;
                    var curve=state=="Attack" ? new AnimationCurve(
                        new Keyframe(0,restSize),new Keyframe(length*.21f,restSize*1.29f),
                        new Keyframe(length*.58f,restSize*1.11f),new Keyframe(length,restSize)) :
                        AnimationCurve.Constant(0,length,restSize);
                    AnimationUtility.SetEditorCurve(clip,
                        EditorCurveBinding.FloatCurve(pathToArm,typeof(Transform),"m_LocalScale.y"),curve);
                }
            }
            BakeSecondaryMotion(clip,visual,state,length);
            string path=Moves+actor.Name+" "+state+".anim";
            var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(existing==null){AssetDatabase.CreateAsset(clip,path);return clip;}
            EditorUtility.CopySerialized(clip,existing);Object.DestroyImmediate(clip);
            return existing;
        }

        private static readonly string[] DetailJoints =
        {
            "Control bar","Hinged jaw","Inner glaze","Striker knuckles","Receiver bell",
            "Coat fold","Lagging shard 1","Lagging shard 2","Lagging shard 3","Lagging shard 4","Wind-up key",
        };

        private static void BakeSecondaryMotion(AnimationClip clip,Transform visual,string state,float length)
        {
            float[] times={0f,.12f,.25f,.40f,.55f,.70f,.84f,1f};
            foreach(var part in visual.GetComponentsInChildren<Transform>(true))
            {
                int channel=Array.IndexOf(DetailJoints,part.name);
                if(channel<0)continue;
                var euler=new Vector3[times.Length];
                var offsets=new Vector3[times.Length];
                for(int k=0;k<times.Length;k++)
                    (euler[k],offsets[k])=DetailPose(channel,state,times[k]);
                WriteTransform(clip,visual,part,length,times,euler,offsets,false);
            }
        }

        private static (Vector3 Turn,Vector3 Slide) DetailPose(int part,string state,float t)
        {
            float wave=Mathf.Sin(Mathf.PI*2f*t);
            float wind=t*t;
            float kick=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.76f));
            float ring=Mathf.Sin(t*Mathf.PI*4f)*(1f-t);
            bool travel=state is "Chase" or "Reposition";
            bool warn=state=="Telegraph";
            bool attack=state=="Attack";
            bool rest=state=="Recovery";
            bool fall=state=="Death";
            float flutter=state=="Idle"?wave*.16f:travel?wave*.52f:0f;
            float windup=warn?wind:attack?1f-t:0f;
            float hit=state=="Hurt"?Mathf.Sin(Mathf.PI*t):0f;

            switch(part)
            {
                case 0: // Crossbar shifts over the anchored hands; strings switch from sag to taut in world space.
                    return (new Vector3(-windup*11f,flutter*12f+kick*(attack?9f:0f),
                        flutter*24f-windup*16f+(attack?ring*22f:0f)+hit*17f),
                        new Vector3(flutter*.12f,windup*.16f-(fall?t*.17f:0f),-windup*.045f));
                case 1:
                    return (new Vector3(windup*9f+(attack?kick*31f:0f)+(rest?ring*17f:0f)+hit*13f,0f,
                        flutter*7f+(fall?t*16f:0f)),Vector3.zero);
                case 2: // Keep the cue inside the ceramic rim. Only the glaze pumps forward.
                    return (new Vector3(flutter*5f,windup*6f,0f),
                        new Vector3(0f,windup*.018f,windup*.088f-(attack?kick*.074f:0f)+(rest?ring*.029f:0f)));
                case 3:
                    return (new Vector3(-windup*24f+(attack?kick*39f:0f)+hit*12f,flutter*8f,windup*12f),
                        Vector3.forward*(attack?kick*.04f:0f));
                case 4:
                    return (new Vector3(windup*11f-(attack?kick*18f:0f)+(rest?ring*20f:0f),windup*12f,flutter*10f),
                        Vector3.back*(attack?kick*.066f:0f));
                case 5:
                    return (new Vector3(flutter*9f-windup*10f+(attack?kick*23f:0f)+(rest?ring*14f:0f),
                        0f,flutter*10f+hit*21f),Vector3.down*(fall?t*.11f:0f));
                case 10:
                    float keyTurn=warn?95f*wind:attack?95f+265f*(1f-Mathf.Pow(1f-t,3f)):
                        rest?ring*23f:fall?-t*58f:flutter*42f;
                    return (new Vector3(0f,0f,keyTurn),
                        Vector3.back*(windup*.051f+(attack?kick*.022f:0f)));
                default: // The mirror pieces fan out one after another, then follow with a damped return.
                    float i=part-6;
                    float staggered=Mathf.Clamp01((t-i*.075f)/(1f-i*.075f));
                    float fan=(warn?staggered*staggered:attack?(1f-staggered)+
                        Mathf.Sin(staggered*Mathf.PI*2f)*.38f:rest?ring*.40f:fall?t*.83f:0f)+hit*.32f;
                    float phase=travel?wave*Mathf.Cos(i*.81f)*.19f:flutter;
                    float sign=i==2?-1f:1f;
                    return (new Vector3((fan+phase)*(12f+i*2f),sign*fan*23f,sign*(fan*16f+phase*12f)),
                        new Vector3(sign*fan*(.037f+i*.009f),fan*.028f,-fan*.062f));
            }
        }

        private static void WriteTransform(AnimationClip clip,Transform visual,Transform target,float length,float[] times,
            Vector3[] euler,Vector3[] offset,bool stepped)
        {
            string path=AnimationUtility.CalculateTransformPath(target,visual);
            var baseline=target.localEulerAngles;
            var localPosition=target.localPosition;
            for(int axis=0;axis<3;axis++)
            {
                int index=axis;
                string letter=axis==0?"x":axis==1?"y":"z";
                float baselineDegrees=Mathf.DeltaAngle(0f,baseline[axis]);
                var keys=times.Select((fraction,frame)=>new Keyframe(fraction*length,baselineDegrees+euler[frame][index])).ToArray();
                var curve=new AnimationCurve(keys);
                if(stepped)
                    for (int k=0;k<keys.Length-1;k++)
                        AnimationUtility.SetKeyRightTangentMode(curve,k,AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),"localEulerAnglesRaw."+letter),curve);
                if(offset!=null)
                    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalPosition."+letter),
                        new AnimationCurve(times.Select((fraction,frame)=>new Keyframe(fraction*length,localPosition[index]+offset[frame][index])).ToArray()));
            }
        }
    }
}
