#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace FamilyPortrait.Editor
{
    internal static class SonyaHallwayClipBake
    {
        public static void BakeRequested()
        {
            var args=System.Environment.GetCommandLineArgs();string V(string key)=>args[Array.IndexOf(args,key)+1];
            string sourcePath=V("-fpHallSource"),targetPath=V("-fpHallTarget"),dest=V("-fpHallDest");
            var sourceAsset=AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);var targetAsset=AssetDatabase.LoadAssetAtPath<GameObject>(targetPath);
            var sourceClip=AssetDatabase.LoadAllAssetsAtPath(sourcePath).OfType<AnimationClip>().Single(x=>!x.name.StartsWith("__preview__"));
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var src=Object.Instantiate(sourceAsset);SceneManager.MoveGameObjectToScene(src,scene);
                var motion=new GameObject("Motion").transform;SceneManager.MoveGameObjectToScene(motion.gameObject,scene);
                var dst=Object.Instantiate(targetAsset,motion,false);
                var sb=src.GetComponentsInChildren<Transform>(true).ToDictionary(x=>x.name);
                var db=dst.GetComponentsInChildren<Transform>(true).ToDictionary(x=>x.name);
                var root=db["Root"];
                string[] names=db.Keys.Where(n=>n=="Root"||db[n].IsChildOf(root)).Where(sb.ContainsKey).OrderBy(n=>AnimationUtility.CalculateTransformPath(db[n],dst.transform).Count(c=>c=='/')).ToArray();
                if(names.Length!=64)throw new Exception("Expected all 64 MPFB bones, got "+names.Length+" src="+string.Join(",",sb.Keys));
                Vector3 toe=db["LeftToeBase"].position-db["LeftFoot"].position+db["RightToeBase"].position-db["RightFoot"].position;toe.y=0;
                dst.transform.localRotation=Quaternion.AngleAxis(Vector3.SignedAngle(toe,Vector3.forward,Vector3.up),Vector3.up)*dst.transform.localRotation;
                motion.rotation=Quaternion.Euler(0,100f,0);
                sourceClip.SampleAnimation(src,0);var first=sb["Hips"].position;
                sourceClip.SampleAnimation(src,sourceClip.length);var last=sb["Hips"].position;
                Vector3 travel=last-first;travel.y=0;
                if(Mathf.Abs(travel.magnitude-1.93f)>.012f)throw new Exception("Imported full FBX has no intended travel: "+travel);
                Quaternion map=Quaternion.AngleAxis(Vector3.SignedAngle(travel,Vector3.right,Vector3.up),Vector3.up);
                Vector3 offset=new Vector3(0,.8732538f,0)-map*first;
                const int frames=104;const float length=3.43f;
                var targets=new Quaternion[frames,names.Length];var positions=new Vector3[frames,names.Length];var rootLocal=new Vector3[frames];var rotations=new Quaternion[frames,names.Length];
                float maxError=0,maxAngle=0;
                for(int frame=0;frame<frames;frame++)
                {
                    float t=sourceClip.length*frame/(frames-1f);sourceClip.SampleAnimation(src,t);
                    // Same exact MPFB bone axes/export units. Map the authored whole-body
                    // world pose, preserve the target mesh, bind and real joint lengths.
                    root.position=map*sb["Root"].position+offset;
                    foreach(string n in names)db[n].rotation=map*sb[n].rotation;
                    root.position+=map*sb["Hips"].position+offset-db["Hips"].position;
                    rootLocal[frame]=root.localPosition;
                    for(int i=0;i<names.Length;i++)
                    {
                        string n=names[i];targets[frame,i]=map*sb[n].rotation;positions[frame,i]=map*sb[n].position+offset;
                        maxError=Mathf.Max(maxError,Vector3.Distance(db[n].position,positions[frame,i]));
                        var q=db[n].localRotation;if(frame>0&&Quaternion.Dot(q,rotations[frame-1,i])<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                        rotations[frame,i]=q;
                    }
                }
                if(maxError>.004f)throw new Exception("Motion FBX target joints do not align: "+maxError+" first="+first+" last="+last);
                var clip=new AnimationClip{name="Sonya Hallway Full Body",frameRate=30};var bindings=new List<EditorCurveBinding>();var curves=new List<AnimationCurve>();string[] axis={"x","y","z","w"};
                void Add(string path,string prop,Func<int,float> value)
                {
                    var keys=new Keyframe[frames];for(int i=0;i<frames;i++)keys[i]=new Keyframe(length*i/(frames-1f),value(i));
                    for(int i=0;i<frames;i++){var k=keys[i];float Slope(int a,int b)=>a==b?0f:(keys[b].value-keys[a].value)/(keys[b].time-keys[a].time);k.inTangent=Slope(Mathf.Max(0,i-1),i);k.outTangent=Slope(i,Mathf.Min(frames-1,i+1));keys[i]=k;}
                    bindings.Add(EditorCurveBinding.FloatCurve(path,typeof(Transform),prop));curves.Add(new AnimationCurve(keys));
                }
                for(int i=0;i<names.Length;i++){int j=i;string path=AnimationUtility.CalculateTransformPath(db[names[i]],dst.transform);for(int k=0;k<4;k++){int c=k;Add(path,"m_LocalRotation."+axis[k],f=>rotations[f,j][c]);}}
                string rp=AnimationUtility.CalculateTransformPath(root,dst.transform);for(int k=0;k<3;k++){int c=k;Add(rp,"m_LocalPosition."+axis[k],f=>rootLocal[f][c]);}
                AnimationUtility.SetEditorCurves(clip,bindings.ToArray(),curves.ToArray());
                for(int f=0;f<frames;f++){clip.SampleAnimation(dst,length*f/(frames-1f));for(int i=0;i<names.Length;i++){var b=db[names[i]];maxError=Mathf.Max(maxError,Vector3.Distance(b.position,positions[f,i]));maxAngle=Mathf.Max(maxAngle,Quaternion.Angle(b.rotation,targets[f,i]));}}
                if(maxAngle>.20f||maxError>.004f)throw new Exception($"Baked runtime clip fails actual readback position={maxError:F6} angle={maxAngle:F3}");
                AssetDatabase.CreateAsset(clip,dest);AssetDatabase.SaveAssets();
                Debug.Log($"FP_SONYA_FULL_MOTION_NATIVE frames={frames} bones={names.Length} sourceDuration={sourceClip.length:F5} runtimeDuration={clip.length:F5} travel={travel.magnitude:F5} maxJoint={maxError:F6} maxAngle={maxAngle:F3} first={first} end={last}");
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
#endif