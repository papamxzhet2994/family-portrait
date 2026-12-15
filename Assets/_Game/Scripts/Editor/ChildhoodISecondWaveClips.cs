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
            bool whelp = name == "SplitterWhelp", split = name == "Splitter" || whelp;
            bool repeat = state is "Idle" or "Chase" or "Reposition";
            float time = state switch
            {
                "Idle" => 1.28f, "Chase" => tick ? .43f : spit ? .72f : pop ? .81f : .59f,
                "Reposition" => spit ? .66f : .75f, "Spawn" => .39f,
                "Telegraph" => tick ? .43f : spit ? .49f : pop ? .73f : .25f,
                "Attack" => tick ? .38f : spit ? .26f : pop ? .38f : .27f,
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
                // FBX handedness can swap the apparent left/right socket
                // names. Read the actual mounted position for lateral poses.
                float lateral = pose.InverseTransformPoint(target.position).x;
                float side = group == "JawUpper" ? 1f : group == "JawLower" ? -1f :
                    lateral > 0f ? 1f : -1f;
                // Express the choreography in the creature's upright axes, not
                // the FBX socket basis. Offset values are metres, even under the
                // FBX root's unit-conversion scale.
                Vector3 right = target.InverseTransformDirection(pose.right);
                Vector3 up = target.InverseTransformDirection(pose.up);
                Vector3 forward = target.InverseTransformDirection(pose.forward);
                int index = char.IsDigit(group[group.Length-1]) ? group[group.Length-1]-'0' : 0;
                var curves=new AnimationCurve[10];
                for(int c=0;c<curves.Length;c++) curves[c]=new AnimationCurve();
                Quaternion prev=target.localRotation;
                for(int step=0;step<=32;step++)
                {
                    float t=step/32f, a=t*Mathf.PI*2f;
                    float cycle = a + index * (tick ? Mathf.PI : 1.65f) + (side > 0 ? Mathf.PI : 0f);
                    float beat = Mathf.Sin(cycle);
                    float swing = Mathf.Max(0f, Mathf.Cos(cycle));
                    float rise = Mathf.Sin(Mathf.PI * t);
                    float settle = 1f - Ease(0f, .73f, t);
                    float load = Ease(.10f, .78f, t);
                    // Broad and increasingly quick pressure beats, not a strobe.
                    float pulse = (.5f - .5f * Mathf.Cos(a * (1.25f + 2.75f * t))) * load;
                    Vector3 size = Vector3.one, offset = Vector3.zero, rot = Vector3.zero;
                    switch (state)
                    {
                        case "Idle":
                            if (sack || bud) size += Vector3.one * (.045f * Mathf.Sin(a + side));
                            if (jaw) rot = tick ? new Vector3(0f, side * 5f * Mathf.Sin(a), 0f) :
                                new Vector3(-side * 5f * Mathf.Sin(a + .35f), 0f, 0f);
                            if (whole) offset.y = .008f * (1f - Mathf.Cos(a));
                            break;
                        case "Chase": case "Reposition":
                            if (leg)
                            {
                                rot.y = side * beat * (tick ? 21f : 8f);
                                rot.z = side * swing * (tick ? 13f : 6f);
                                offset.y = swing * (tick ? .028f : .016f);
                            }
                            if (whole)
                            {
                                offset.y = tick ? .010f * Mathf.Abs(Mathf.Sin(a)) :
                                    (spit ? .014f : .010f) * (1f - Mathf.Cos(a));
                                rot.z = (tick ? 2f : spit ? 7f : pop ? 9f : 7f) * Mathf.Sin(a);
                            }
                            if (sack || bud)
                            {
                                float sway = Mathf.Sin(a + (bud ? side * 1.2f : -.62f));
                                size += new Vector3(.055f, -.092f, .062f) * sway;
                                offset.x = (pop ? .040f : .025f) * sway;
                                rot.z = (pop ? 12f : 8f) * sway;
                            }
                            if (jaw && spit) rot.x = -side * (2f + 6f * swing);
                            break;
                        case "Spawn":
                            if (whole)
                            {
                                size *= Mathf.Lerp(.70f, 1f, Ease(0f, 1f, t));
                                offset.y = -.065f * (1f - t);
                            }
                            if (leg) rot.z = side * 14f * (1f - t);
                            break;
                        case "Telegraph":
                            if (tick)
                            {
                                if (whole) { size.y = 1f - .23f * load; offset.y = -.056f * load; rot.x = -10f * load; }
                                if (leg) { rot.y = -side * (index < 2 ? 17f : -22f) * load; rot.z = -side * 18f * load; }
                                if (jaw) rot.y = -side * 24f * load;
                            }
                            if (spit)
                            {
                                float open = Ease(.29f, .98f, t);
                                if (whole) { rot.x = -14f * load; offset.z = -.036f * load; }
                                if (jaw) rot.x = -side * (side > 0f ? 31f : 49f) * open;
                                if (sack) { size += new Vector3(.29f,.22f,.19f) * load; offset.y = -.019f * load; }
                                if (leg) rot.y = side * 13f * load;
                            }
                            if (pop)
                            {
                                if (whole) { rot.x = -5f * load; rot.z = 5f * Mathf.Sin(a * 2f) * load; }
                                if (sack) { size += new Vector3(.22f,.30f,.24f) * (load * .50f + pulse * .74f); offset.y = .045f * load; }
                                if (valve) size += Vector3.one * (.16f * load + .25f * pulse);
                                if (leg) rot.y = side * 13f * load;
                            }
                            if (split)
                            {
                                if (whole) { size.y = 1f - .15f * load; rot.x = -8f * load; }
                                if (bud) { size.y = 1f + .18f * load; rot.z = side * 19f * load; }
                            }
                            break;
                        case "Attack":
                            if (tick)
                            {
                                float coil = 1f - Ease(0f, .23f, t);
                                float tuck = Ease(.10f, .37f, t) * (1f - Ease(.52f, .83f, t));
                                float reach = Ease(.42f, .79f, t);
                                if (whole)
                                {
                                    rot.x = -18f * coil + 27f * reach;
                                    size.y = 1f - .20f * coil + .09f * tuck;
                                }
                                if (leg) { rot.y = side * (17f * tuck - 14f * reach); rot.z = side * (31f * tuck - 9f * reach); }
                                if (jaw) rot.y = -side * (24f * coil + 30f * reach);
                            }
                            if (spit)
                            {
                                float snap = Ease(0f,.20f,t);
                                float close = Ease(.17f,.84f,t);
                                if (whole) { rot.x = Mathf.Lerp(-14f, 20f, snap) * (1f - close); offset.z = .058f * snap * (1f - close); }
                                if (jaw) rot.x = -side * (side > 0 ? 34f : 53f) * (1f-close);
                                if (sack) size += new Vector3(.22f,.20f,.17f) * (1f-snap) - new Vector3(.11f,.17f,.09f) * rise;
                            }
                            if (pop && sack) size += Vector3.one * .25f * rise;
                            if (split)
                            {
                                if (whole) { size = new Vector3(1f-.08f*rise, 1f+.15f*rise, 1f+.17f*rise); rot.x = 18f * rise; }
                                if (bud) { rot.x = 28f * rise; rot.z = side * 13f * rise; offset.z = .050f * rise; }
                            }
                            break;
                        case "Recovery":
                            if (whole)
                            {
                                rot.x = (tick ? 18f : spit ? 8f : 5f) * settle;
                                offset.y = (tick ? -.042f : -.018f) * settle;
                                size.y = 1f - (tick ? .18f : .09f) * settle;
                            }
                            if (leg && tick) rot.z = -side * 14f * settle;
                            if (sack || bud) size += new Vector3(.06f,-.11f,.07f) * settle;
                            break;
                        case "Hurt":
                            float recoil = Ease(0f,.22f,t) * (1f-Ease(.24f,1f,t));
                            if (whole) { size += new Vector3(.12f,-.21f,.04f)*recoil; rot.x = -14f*recoil; rot.z = 13f*recoil; }
                            if (sack || bud) rot.z = (bud ? side : 1f) * 16f * recoil;
                            break;
                        case "Death":
                            float fall = Ease(.10f,.92f,t);
                            if (whole)
                            {
                                size = pop ? Vector3.one * (1f - .85f * Ease(.03f,.42f,t)) :
                                    new Vector3(1f+.10f*fall,1f-.73f*fall,1f+.18f*fall);
                                rot.z = (tick ? -32f : spit ? 24f : 9f) * fall;
                                offset.y = -.065f * fall;
                            }
                            if (leg) rot.z = side * (tick ? 52f : 27f) * fall;
                            if (jaw) rot.x = -side * (spit ? 31f : 14f) * fall;
                            if (sack && spit) size -= new Vector3(.16f,.34f,.18f) * fall;
                            if (sack && pop) size += Vector3.one * (.25f * (1f - Ease(0f,.28f,t)));
                            if (bud)
                            {
                                rot.z = -side * 39f * fall;
                                // Parent seams open; a whelp crumples in place.
                                offset.x = whelp ? 0f : side * .105f * fall;
                            }
                            break;
                    }
                    Quaternion q = target.localRotation *
                        (Quaternion.AngleAxis(rot.y, up) * Quaternion.AngleAxis(rot.x, right) *
                         Quaternion.AngleAxis(rot.z, forward));
                    if (Quaternion.Dot(prev,q)<0f) q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                    prev=q;
                    Vector3 position=target.localPosition + target.parent.InverseTransformVector(pose.TransformVector(offset));
                    Vector3 scale=Vector3.Scale(target.localScale, whole ? size : LocalScaleAxes(size, right, up, forward));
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

        private static float Ease(float from, float to, float t)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        private static Vector3 LocalScaleAxes(Vector3 size, Vector3 right, Vector3 up, Vector3 forward)
            => new Vector3(
                right.x*right.x*size.x + up.x*up.x*size.y + forward.x*forward.x*size.z,
                right.y*right.y*size.x + up.y*up.y*size.y + forward.y*forward.y*size.z,
                right.z*right.z*size.x + up.z*up.z*size.y + forward.z*forward.z*size.z);
    }
}
