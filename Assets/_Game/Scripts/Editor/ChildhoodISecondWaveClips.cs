using System;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodISecondWaveClips
    {
        internal static AnimationClip Bake(string name, string state, Transform rig, Transform pose)
        {
            bool tick = name == "Tick", spit = name == "Spitter", pop = name == "Popper";
            bool repeat = state is "Idle" or "Chase" or "Reposition";
            float time = state switch
            {
                "Idle" => 1.28f, "Chase" => tick ? .43f : spit ? .72f : pop ? .81f : .59f,
                "Reposition" => spit ? .66f : .75f, "Spawn" => .39f,
                "Telegraph" => tick ? .43f : spit ? .49f : pop ? .73f : .25f,
                "Attack" => tick ? .35f : spit ? .28f : pop ? .38f : .27f,
                "Recovery" => tick ? .63f : spit ? .59f : .68f,
                "Hurt" => .22f, _ => pop ? .50f : .56f
            };
            var clip = new AnimationClip { name=state, legacy=true, frameRate=48,
                wrapMode=repeat ? WrapMode.Loop : WrapMode.ClampForever };
            foreach (Transform target in pose.GetComponentsInChildren<Transform>(true))
            {
                bool whole = target == pose;
                string group = target.name;
                bool leg = group.StartsWith("Leg", StringComparison.Ordinal);
                bool jaw = group.StartsWith("Jaw", StringComparison.Ordinal) || group.StartsWith("Mandible", StringComparison.Ordinal);
                bool sack = group == "Sack" || group == "Gut";
                bool bud = group.StartsWith("Bud", StringComparison.Ordinal);
                bool valve = group.StartsWith("Valve", StringComparison.Ordinal);
                if (!whole && !leg && !jaw && !sack && !bud && !valve) continue;
                float side = group.Contains("R") || group == "JawUpper" ? 1f : -1f;
                int index = char.IsDigit(group[group.Length-1]) ? group[group.Length-1]-'0' : 0;
                var curves=new AnimationCurve[10];
                for(int c=0;c<curves.Length;c++) curves[c]=new AnimationCurve();
                Quaternion prev=target.localRotation;
                for(int step=0;step<=32;step++)
                {
                    float t=step/32f, a=t*Mathf.PI*2f;
                    float beat=Mathf.Sin(a+index*2.39f+(side>0?Mathf.PI:0));
                    float rise=Mathf.Sin(Mathf.PI*t);
                    float pulse=Mathf.Sin(a*(1f+3f*t))*(.25f+.75f*t);
                    Vector3 size=Vector3.one, offset=Vector3.zero, rot=Vector3.zero;
                    switch (state)
                    {
                        case "Idle":
                            if (sack || bud) size += Vector3.one*(.04f*Mathf.Sin(a+side));
                            if (jaw) rot.x=side*4f*Mathf.Sin(a+.35f);
                            if (whole) offset.y=.012f*(1-Mathf.Cos(a));
                            break;
                        case "Chase": case "Reposition":
                            if (leg) rot=new Vector3(beat*(tick?25f:17f),side*beat*(tick?17f:9f),0);
                            if (whole) { offset.y=(tick?.029f:spit?.021f:pop?.027f:.022f)*Mathf.Abs(Mathf.Sin(a)); rot.z=(spit?5.4f:3f)*Mathf.Sin(a); }
                            if (sack || bud) size+=new Vector3(.045f*beat,-.053f*beat,.06f*beat);
                            break;
                        case "Spawn":
                            if(whole) { size*=Mathf.Lerp(.70f,1f,Mathf.SmoothStep(0f,1f,t)); offset.y=-.065f*(1-t); }
                            if(leg) rot.z=side*14f*(1-t);
                            break;
                        case "Telegraph":
                            if (whole && tick) { size=new Vector3(1+.15f*t,1-.28f*t,1+.07f*t); offset.y=-.059f*t; }
                            if (leg && tick) rot.x=-27f*t;
                            if (jaw) rot.x=side*(spit?33f:20f)*Mathf.SmoothStep(0f,1f,t);
                            if (sack && spit) size += Vector3.one*(.26f*t-.07f*rise);
                            if (sack && pop) size += Vector3.one*(.13f*t+.14f*pulse);
                            if (valve && pop) size += Vector3.one*(.20f*t+.22f*pulse);
                            if (bud) { size+=Vector3.one*.20f*rise; rot.y=side*18f*t; }
                            break;
                        case "Attack":
                            if (whole && tick) { size=new Vector3(1-.12f*rise,1+.14f*rise,1+.14f*rise); rot.x=9f*rise; }
                            if (leg && tick) rot.z=side*23f*rise;
                            if (jaw && spit) rot.x=side*42f*(1-Mathf.SmoothStep(0f,1f,t));
                            if (sack && spit) size -= Vector3.one*.22f*rise;
                            if (sack && pop) size *= 1+.17f*rise;
                            if (bud) rot.y=side*24f*rise;
                            break;
                        case "Recovery":
                            if (whole) { rot.x=-8f*(1-t); offset.y=-.023f*(1-t); }
                            if (leg) rot.x=9f*(1-t);
                            break;
                        case "Hurt":
                            if (whole) { size+=new Vector3(.12f,-.21f,.04f)*rise; rot.x=-14f*rise; rot.z=13f*rise; }
                            if (sack || bud) rot.z=12f*rise;
                            break;
                        case "Death":
                            if (whole) { size=pop?Vector3.one*(1-.82f*t):new Vector3(1+.10f*t,1-.77f*t,1+.18f*t);
                                rot.z=(tick?21f:spit?31f:9f)*t; offset.y=-.055f*t; }
                            if (leg) rot.z=side*49f*t;
                            if (jaw) rot.x=side*19f*t;
                            if (bud) rot.z=side*37f*t;
                            break;
                    }
                    // Pose is Unity's upright local space. The imported mesh sockets
                    // retain Blender axes (X lateral, Y length, Z up).
                    Quaternion q=target.localRotation*Quaternion.Euler(rot);
                    if (Quaternion.Dot(prev,q)<0f) q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                    prev=q;
                    Vector3 position=target.localPosition+offset;
                    Vector3 scale=Vector3.Scale(target.localScale,size);
                    float[] values={q.x,q.y,q.z,q.w,position.x,position.y,position.z,scale.x,scale.y,scale.z};
                    for(int i=0;i<values.Length;i++) curves[i].AddKey(t*time,values[i]);
                }
                string path=AnimationUtility.CalculateTransformPath(target,rig);
                string[] binding={"localRotation.x","localRotation.y","localRotation.z","localRotation.w",
                    "localPosition.x","localPosition.y","localPosition.z","localScale.x","localScale.y","localScale.z"};
                for(int c=0;c<binding.Length;c++) clip.SetCurve(path,typeof(Transform),binding[c],curves[c]);
            }
            clip.EnsureQuaternionContinuity();
            return clip;
        }
    }
}
