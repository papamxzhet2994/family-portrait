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
        private static readonly string[] Parts = { "Torso", "Head", "ArmL", "ArmR", "LegL", "LegR" };
        private static readonly string[] States =
            { "Idle", "Chase", "Reposition", "Spawn", "Telegraph", "Attack", "Recovery", "Hurt", "Death" };

        private readonly struct Acting
        {
            public readonly string Name, Art;
            public readonly float Height, Radius, Gait, LeftAttack, RightAttack, Head;
            public readonly bool Staccato;
            public Acting(string name, string art, float height, float radius, float gait, float left, float right, float head, bool staccato = false)
            { Name=name;Art=art;Height=height;Radius=radius;Gait=gait;LeftAttack=left;RightAttack=right;Head=head;Staccato=staccato; }
        }

        private static readonly Acting[] Roster =
        {
            new("Puppet", First+"Puppet.prefab", 1.53f, .29f, 27, -98, -56, 23, true),
            new("Hollow", First+"Hollow.prefab", 1.49f, .32f, 12, -32, -40, -26),
            new("Twins", First+"TwinLeft.prefab", 1.40f, .28f, 23, -83, -38, 17, true),
            new("Grudge", Second+"Grudge.prefab", 1.66f, .46f, 12, -75, -74, -12),
            new("Reflection", Second+"Reflection.prefab", 1.55f, .31f, 22, -18, -47, -38),
            new("BrokenDoll", Second+"BrokenDoll.prefab", 1.34f, .30f, 38, -88, -24, 21, true)
        };

        [MenuItem("Family Portrait/CHILDHOOD II/Bake enemy actors and animation")]
        public static void Build()
        {
            Directory.CreateDirectory(Moves);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var characters = new List<Stage02Enemy>();
            for (int i = 0; i < Roster.Length; i++)
                characters.Add(BakeEnemy(Roster[i], (Stage02Enemy.Archetype)((int)Stage02Enemy.Archetype.Puppet + i)));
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
            Debug.Log("CHILDHOOD II: six serialized actors, nine editable clips each, eighteen original sounds.");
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
            float[] positions={0f,.26f,.50f,.73f,1f};
            Vector3[] baseTravel=new Vector3[5];
            Vector3[] baseTurn=new Vector3[5];
            float tilt=type == Stage02Enemy.Archetype.Grudge ? 40f : type == Stage02Enemy.Archetype.BrokenDoll ? 29f : 20f;
            if(state=="Idle")
                for(int k=0;k<positions.Length;k++) baseTravel[k]=Vector3.up*(Mathf.Sin(positions[k]*2f*Mathf.PI)*.024f);
            else if(state=="Spawn")
            {
                baseTravel[0]=Vector3.down*.14f;baseTurn[0]=new Vector3(29f,0f,0);
                baseTurn[2]=new Vector3(-11f,0f,4f);
            }
            else if(state=="Telegraph")
            {
                baseTurn[1]=new Vector3(-tilt*.23f,0f,-9f);baseTurn[4]=new Vector3(-tilt*.61f,0f,7f);
            }
            else if(state=="Attack")
            {
                baseTurn[0]=new Vector3(-tilt*.56f,0f,7f);
                baseTurn[1]=new Vector3(type==Stage02Enemy.Archetype.Hollow?-17f:tilt,0f,-6f);
                baseTurn[2]=baseTurn[1]*.65f;
            }
            else if(state=="Recovery")
            {
                baseTurn[0]=new Vector3(tilt*.56f,0f,-6f);
                baseTurn[2]=new Vector3(tilt*.24f,0f,2f);
            }
            else if(state=="Hurt")
            {
                baseTurn[1]=new Vector3(-22f,8f,19f);baseTurn[2]=new Vector3(-9f,0f,-9f);
            }
            else if(state=="Death")
            {
                float side=type is Stage02Enemy.Archetype.Hollow or Stage02Enemy.Archetype.Twins?-1f:1f;
                for(int k=1;k<positions.Length;k++)
                {
                    float t=positions[k];
                    baseTurn[k]=new Vector3(t*63f, t*13f*side,t*41f*side);
                    baseTravel[k]=-Vector3.up*(.44f*t)+Vector3.back*(.09f*t);
                }
            }
            // Character poses are presentation only: original states and clip durations stay intact.
            for(int k=0;k<positions.Length;k++)
                AddCharacterPose(type,state,positions[k],ref baseTurn[k],ref baseTravel[k]);
            WriteTransform(clip, visual, pose, length, positions, baseTurn, baseTravel, false);
            foreach(var part in visual.GetComponentsInChildren<Transform>(true))
            {
                int i=Array.IndexOf(Parts,part.name);
                if(i<0)continue;
                var bends=new Vector3[5];
                for(int k=0;k<bends.Length;k++)
                {
                    float t=positions[k], wave=Mathf.Sin(t*Mathf.PI*2f);
                    float handed=(i==2||i==5)?-1f:1f;
                    if(state is "Chase" or "Reposition")
                    {
                        if(i>=2)bends[k].x=wave*actor.Gait*handed*(i>=4?1f:.6f);
                        if(i<2)bends[k].z=wave*(i==1?actor.Head*.21f:3f);
                    }
                    else if(state is "Attack" or "Telegraph")
                    {
                        float a=state=="Attack" ? Mathf.Sin(Mathf.PI*Mathf.Pow(t,.64f)) : -t*.39f;
                        if(i==2)bends[k].x=a*actor.LeftAttack;
                        if(i==3)bends[k].x=a*actor.RightAttack;
                        if(i==1)bends[k].x=a*actor.Head;
                        if(i>=4)bends[k].x=type==Stage02Enemy.Archetype.BrokenDoll?a*handed*42f:a*handed*11f;
                        bends[k].z=i is 2 or 3 ? handed*a*19f : 0f;
                    }
                    else if(state=="Death")
                    {
                        bends[k].x=t*(i>=4?handed*26f:i==1?-actor.Head:17f);
                        bends[k].z=t*(i==1?-22f:i==2?-38f:i==3?35f:0f);
                    }
                    else if(state=="Hurt" && i<4)
                    {
                        bends[k].z=Mathf.Sin(t*Mathf.PI)*handed*(i==1?18f:11f);
                        bends[k].x=-Mathf.Sin(t*Mathf.PI)*13f;
                    }
                    else if(state=="Idle" && i<=1) bends[k].z=wave*(i==1?actor.Head*.12f:1.75f);
                }
                bool rightTwin = type==Stage02Enemy.Archetype.Twins &&
                    AnimationUtility.CalculateTransformPath(part,visual).Contains("TwinRight",StringComparison.Ordinal);
                if (rightTwin && (state is "Telegraph" or "Attack"))
                    for(int k=0;k<bends.Length;k++)
                    {
                        bends[k].x *= i is 2 or 3 ? -.47f : 1f;
                        if(i==1)bends[k].z=positions[k]*-21f;
                    }
                WriteTransform(clip,visual,part,length,positions,bends,null,actor.Staccato && state is "Chase" or "Reposition");
                if(type==Stage02Enemy.Archetype.Puppet && (i is 2 or 3))
                {
                    string pathToArm=AnimationUtility.CalculateTransformPath(part,visual);
                    float restSize=part.localScale.y;
                    var stretch=new AnimationCurve(positions.Select((t,k)=>new Keyframe(t*length,
                        restSize*(state=="Attack" ? 1f + 1.18f*Mathf.Sin(t*Mathf.PI) : 1f))).ToArray());
                    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(pathToArm,typeof(Transform),"m_LocalScale.y"),stretch);
                }
            }
            BakeSecondaryMotion(clip,visual,state,length);
            string path=Moves+actor.Name+" "+state+".anim";
            var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(existing==null){AssetDatabase.CreateAsset(clip,path);return clip;}
            EditorUtility.CopySerialized(clip,existing);Object.DestroyImmediate(clip);
            return existing;
        }

        private static void AddCharacterPose(Stage02Enemy.Archetype kind,string state,float t,
            ref Vector3 turn,ref Vector3 slide)
        {
            float step=Mathf.Sin(t*2f*Mathf.PI);
            float action=Mathf.Sin(t*Mathf.PI);
            if(state is "Chase" or "Reposition")
            {
                if(kind==Stage02Enemy.Archetype.Puppet)
                {
                    turn+=new Vector3(3f+step*4f,step*7f,step*10f);
                    slide+=new Vector3(step*.045f,Mathf.Abs(step)*.033f,0f);
                }
                else if(kind==Stage02Enemy.Archetype.Hollow)
                {
                    turn+=new Vector3(-3f,step*4f,step*1.6f);
                    slide+=new Vector3(step*.025f,Mathf.Abs(step)*.015f,0f);
                }
                else if(kind==Stage02Enemy.Archetype.Grudge)
                {
                    turn+=new Vector3(8f+Mathf.Abs(step)*9f,step*2.7f,step*4f);
                    slide+=new Vector3(step*.054f,-Mathf.Abs(step)*.047f,0f);
                }
                else if(kind==Stage02Enemy.Archetype.BrokenDoll)
                {
                    turn+=new Vector3(-5f+6f*step,step*3.5f,-step*8f);
                    slide+=new Vector3(step*.03f,0f,0f); // Existing runtime hop supplies elevation.
                }
            }
            if(state=="Telegraph")
            {
                if(kind==Stage02Enemy.Archetype.Grudge)
                    slide+=new Vector3(0f,-t*.10f,-t*.065f);
                else if(kind==Stage02Enemy.Archetype.BrokenDoll)
                    slide+=new Vector3(0f,-t*t*.105f,0f);
                else if(kind==Stage02Enemy.Archetype.Hollow)
                    turn+=new Vector3(-t*9f,0f,-t*4f);
            }
            else if(state=="Attack" && kind==Stage02Enemy.Archetype.Reflection)
                turn+=new Vector3(0f,action*7f,-action*5f);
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