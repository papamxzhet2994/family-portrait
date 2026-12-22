using System;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodISecondWaveClips
    {
        internal static AnimationClip Bake(string name, string state, Transform rig, Transform pose)
        {
            bool first = name is "Mite" or "Fly" or "WindUp" or "Dustling";
            bool tick = name == "Tick", spit = name == "Spitter", pop = name == "Popper";
            bool whelp = name == "SplitterWhelp", split = name == "Splitter" || whelp;
            bool repeat = state is "Idle" or "Chase" or "Reposition";
            float time = first ? state switch
            {
                "Idle"=>1.19f, "Chase" or "Reposition"=>name switch
                {
                    "Mite"=>.42f, "Fly"=>.34f, "Dustling"=>.69f, _=>.57f
                },
                "Spawn"=>.45f, "Telegraph"=>name=="WindUp"?.43f:.31f,
                "Attack"=>name=="WindUp"?.54f:.28f, "Recovery"=>.48f, "Hurt"=>.21f, _=>.54f
            } : state switch
            {
                "Idle" => 1.28f, "Chase" => tick ? .43f : spit ? .72f : pop ? .81f : .59f,
                "Reposition" => spit ? .66f : .75f, "Spawn" => .39f,
                "Telegraph" => tick ? .43f : spit ? .49f : pop ? .73f : .25f,
                "Attack" => tick ? .38f : spit ? .26f : pop ? .38f : .27f,
                "Recovery" => tick ? .63f : spit ? .59f : .68f,
                "Hurt" => .22f, _ => pop ? .50f : .56f
            };
            var clip = new AnimationClip { name=state, legacy=true, frameRate=name=="Fly" ? 96 : 60,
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
                bool appendage = group is "Head" or "Tail" or "Key" or "ArmL" or "ArmR" or "WingL" or "WingR";
                if (!whole && !leg && !jaw && !sack && !bud && !valve && !appendage) continue;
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
                var accents=first ? FirstWavePoseAccents.For(name,state,whole ? "ActingRoot" : group) : null;
                var curves=new AnimationCurve[10];
                for(int c=0;c<curves.Length;c++) curves[c]=new AnimationCurve();
                Quaternion prev=target.localRotation;
                int frames = Mathf.Max(20, Mathf.CeilToInt(time * clip.frameRate));
                for(int step=0;step<=frames;step++)
                {
                    float t=step/(float)frames, a=t*Mathf.PI*2f;
                    float cycle = a + index * (tick ? 2.86f : 2.61f) + (side > 0 ? Mathf.PI : 0f);
                    float beat = Mathf.Sin(cycle);
                    float swing = Mathf.Max(0f, Mathf.Cos(cycle));
                    swing *= swing;
                    float load = Ease(.10f, .78f, t);
                    // Broad and increasingly quick pressure beats, not a strobe.
                    float pulse = (.5f - .5f * Mathf.Cos(a * (1.25f + 2.75f * t))) * load;
                    Vector3 size = Vector3.one, offset = Vector3.zero, rot = Vector3.zero;
                    if (state=="Attack")
                        Attack(name,group,whole,side,index,t,ref rot,ref offset,ref size);
                    else if (state=="Recovery")
                        Recover(name,group,whole,side,t,ref rot,ref offset,ref size);
                    else if (first)
                        FirstGroup(name,state,group,whole,side,index,t,ref rot,ref offset,ref size);
                    else switch (state)
                    {
                        case "Idle":
                            if (sack || bud) size += Vector3.one * (.045f * Mathf.Sin(a + side));
                            if (jaw) rot = tick ? new Vector3(0f, side * 5f * Mathf.Sin(a), 0f) :
                                new Vector3(-side * 5f * Mathf.Sin(a + .35f), 0f, 0f);
                            if (whole)
                            {
                                size.y += .027f*Mathf.Sin(a);
                                rot.z = 2.1f*Mathf.Sin(a-.43f);
                            }
                            if (bud) rot.y = 7f*Mathf.Sin(a+side);
                            if (leg && index==0) rot.z = 5f*side*Mathf.Sin(2f*a+side);
                            break;
                        case "Chase": case "Reposition":
                            if (leg)
                            {
                                if (tick) rot.y = -side * beat * 24f;
                                else rot.x = -beat * (whelp ? 24f : 17f);
                                offset.z = beat * (tick ? .021f : whelp ? .018f : .039f);
                                rot.z = side * swing * (tick ? 13f : 6f);
                                offset.y = swing * (tick ? .041f : .036f);
                            }
                            if (whole)
                            {
                                rot.y = (tick ? 2f : 5f)*Mathf.Sin(a-.46f);
                                rot.x = (pop ? 5f : 2.4f)*Mathf.Sin(2f*a-.30f);
                                size.y += (tick ? .016f : .032f)*Mathf.Sin(2f*a);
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
                        case "Hurt":
                            float recoil = Ease(0f,.22f,t) * (1f-Ease(.24f,1f,t));
                            if (whole) { size += new Vector3(.12f,-.21f,.04f)*recoil; rot.x = -14f*recoil; rot.z = 13f*recoil; }
                            if (sack || bud) rot.z = (bud ? side : 1f) * (16f*recoil - 8f*Pulse(t,.34f,.65f,1f));
                            if (leg) rot.z = side*16f*Pulse(t,.07f,.36f,.91f);
                            if (jaw && spit) rot.x = -side*15f*recoil;
                            if (jaw && tick) rot.y = side*17f*recoil;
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
                    if (group is "WingL" or "WingR")
                    {
                        float fold = state=="Death" ? Ease(.06f,.91f,t) : 0f;
                        float flap = a * (state=="Idle" ? 11 : repeat ? 4 : Mathf.Max(2,Mathf.RoundToInt(time*10f)));
                        rot.z = side*(31f*Mathf.Sin(flap)*(1f-fold) - 48f*fold);
                        rot.y = side*13f*Mathf.Cos(flap-.33f)*(1f-fold);
                    }
                    Quaternion q = target.localRotation *
                        (Quaternion.AngleAxis(rot.y, up) * Quaternion.AngleAxis(rot.x, right) *
                         Quaternion.AngleAxis(rot.z, forward));
                    if (accents != null)
                        FirstWavePoseAccents.Apply(accents,t,ref q,ref offset);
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
                for(int c=0;c<binding.Length;c++)
                {
                    var keys = curves[c].keys;
                    if (Array.TrueForAll(keys,k=>Mathf.Abs(k.value-keys[0].value)<.000001f))
                        curves[c]=AnimationCurve.Constant(0f,time,keys[0].value);
                    clip.SetCurve(path,typeof(Transform),binding[c],curves[c]);
                }
            }
            clip.EnsureQuaternionContinuity();
            PlantFeet(clip,rig,name,state);
            return clip;
        }

        // Sample the deformed mesh only during authoring. A skin's culling
        // bounds are much larger than its feet, especially on the winged actor.
        private static void PlantFeet(AnimationClip clip, Transform rig, string name, string state)
        {
            if (name == "Fly" && state != "Death") return;
            var copy = UnityEngine.Object.Instantiate(rig.gameObject);
            var mesh = new Mesh();
            try
            {
                var skin = copy.GetComponentInChildren<SkinnedMeshRenderer>();
                var pose = copy.transform.Find("ActingRoot");
                var body = skin.rootBone;
                if (body == null || body.name != "Body")
                    body = Array.Find(skin.bones, b => b.name == "Body");
                var path = AnimationUtility.CalculateTransformPath(body,copy.transform);
                var vertices = new System.Collections.Generic.List<Vector3>(skin.sharedMesh.vertexCount);
                var position = new AnimationCurve[] { new(), new(), new() };
                int steps = Mathf.Max(24, Mathf.CeilToInt(clip.length * 120f));
                for (int i=0; i<=steps; ++i)
                {
                    float t = i/(float)steps;
                    float at = t*clip.length;
                    clip.SampleAnimation(copy,at);
                    // Separate acting scale from bone deformation. BakeMesh applies
                    // inherited scale differently when the actor tips onto its side.
                    var stretch = pose.localScale;
                    pose.localScale = Vector3.one;
                    skin.BakeMesh(mesh);
                    pose.localScale = stretch;
                    mesh.GetVertices(vertices);
                    Matrix4x4 toActor = copy.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                    float low = float.MaxValue;
                    foreach (var v in vertices)
                        low = Mathf.Min(low,toActor.MultiplyPoint3x4(v).y);
                    float clearance = name=="Fly" ? Mathf.Lerp(.233f,.009f,Ease(.06f,.78f,t)) : .009f;
                    if (state=="Spawn" || state=="Hurt") clearance += .027f * Mathf.Sin(Mathf.PI*t);
                    var shift = body.parent.InverseTransformVector(copy.transform.up * (clearance-low));
                    var p = body.localPosition + shift;
                    for (int axis=0;axis<3;++axis) position[axis].AddKey(at,p[axis]);
                }
                for (int axis=0;axis<3;++axis)
                    clip.SetCurve(path,typeof(Transform),"localPosition."+"xyz"[axis],position[axis]);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        // All rotations are in the upright actor basis, independently of the
        // FBX bone roll. The wing and tail beats stay periodic at clip seams.
        private static void FirstGroup(string name, string state, string joint, bool whole, float side,
            int index, float t, ref Vector3 rot, ref Vector3 offset, ref Vector3 size)
        {
            bool fly = name == "Fly", beetle = name == "Mite", toy = name == "WindUp";
            bool moving = state is "Chase" or "Reposition";
            float a = t * 2f * Mathf.PI;
            float walk = moving ? 1f : state == "Idle" ? .06f : 0f;
            float rise = Mathf.Sin(t * Mathf.PI);
            float tuck = state == "Telegraph" ? Ease(.06f,.94f,t) : 0f;
            float hurt = state == "Hurt" ? Ease(0f,.19f,t) * (1f-Ease(.23f,1f,t)) : 0f;
            float fall = state == "Death" ? Ease(.06f,.91f,t) : 0f;
            float breath = state == "Idle" ? Mathf.Sin(a) : 0f;
            float step = a + index * Mathf.PI + (side < 0f ? Mathf.PI : 0f);
            float stride = Mathf.Sin(step) * walk;
            float lift = Mathf.Max(0f, Mathf.Cos(step));
            lift *= lift * walk;
            if (whole)
            {
                if (fly) offset.y = .042f * Mathf.Sin(a) * (moving ? 1f : .62f) + .09f*tuck;
                offset.z = -.04f * tuck - .047f * hurt;
                rot.x = (toy ? 2f : 3.5f)*Mathf.Sin(2f*a-.28f)*walk - 10f*tuck - 13f*hurt;
                rot.y = (beetle ? 3f : 6f)*Mathf.Sin(a-.34f)*walk;
                rot.z = (fly ? 9f : toy ? 4f : 5f)*Mathf.Sin(a)*walk + 14f*hurt;
                if (state=="Spawn") { offset.y += .079f*rise; rot.x -= 13f*rise; }
                size.y += .021f * breath - .085f * tuck;
                if (state=="Death")
                {
                    rot.z = (fly ? -79f : toy ? 85f : beetle ? 153f : 29f) * fall;
                    rot.x = (fly ? 23f : -13f) * fall;
                    if (!toy && !fly) size.y -= .35f*fall;
                }
            }
            else if (joint.StartsWith("Leg",StringComparison.Ordinal))
            {
                if (beetle) rot.y = -side * 26f*stride;
                else rot.x = -(toy ? 31f : 24f)*stride;
                offset.z = (beetle ? .034f : .022f)*stride;
                offset.y = lift * (toy ? .052f : .031f);
                rot.z = side * (10f*lift + 12f*hurt - 13f*tuck + 24f*fall);
            }
            else if (joint=="Tail") rot.x = 11f*Mathf.Sin(a-.47f) + 17f*hurt;
            else if (joint=="Head")
            {
                rot.x = 6f*breath - 4f*Mathf.Sin(2f*a-.67f)*walk - 11f*hurt + 21f*fall;
                rot.y = 7f*walk*Mathf.Sin(a-.58f) + 9f*breath;
            }
            else if (joint.StartsWith("Arm",StringComparison.Ordinal))
                rot.x = (toy ? 29f : 18f)*stride - 23f*hurt - 18f*tuck + side*32f*fall;
            else if (joint.StartsWith("Jaw",StringComparison.Ordinal))
                rot.y = side * (6f*breath + 21f*tuck + 12f*hurt + 6f*walk*Mathf.Sin(2f*a+.42f));
            else if (joint=="Key")
                rot.x = moving ? 34f*Mathf.Sin(a-.7f) : 14f*breath - 43f*tuck;
        }

        // The live floor enters Attack directly. Each impulse includes its own
        // small compression, contact and release inside the existing hit window.
        private static float Pulse(float t, float start, float peak, float end)
            => Ease(start, peak, t) * (1f - Ease(peak, end, t));

        private static void Attack(string name, string joint, bool whole, float side, int index, float t,
            ref Vector3 rot, ref Vector3 offset, ref Vector3 size)
        {
            bool leg = joint.StartsWith("Leg", StringComparison.Ordinal);
            float coil = Pulse(t, 0f, .14f, .36f);
            float hit = Pulse(t, .11f, .46f, .94f);
            float drag = Pulse(t, .29f, .61f, 1f);
            float kick = Pulse(t, .55f, .82f, 1f);
            switch (name)
            {
                case "Mite":
                    if (whole)
                    {
                        rot.x = -9f*coil + 14f*hit - 5f*kick;
                        offset.z = -.028f*coil + .064f*hit;
                        size.y -= .09f*coil + .055f*drag;
                    }
                    if (leg)
                    {
                        float drive = Pulse(t, .04f*index, .33f+.08f*index, .89f);
                        rot.y = side * (index == 0 ? -27f : 20f) * drive;
                        rot.z = side * (11f*coil - 14f*drag);
                    }
                    if (joint.StartsWith("Jaw", StringComparison.Ordinal))
                        rot.y = side * (26f*Pulse(t,0f,.19f,.43f) - 19f*hit + 7f*kick);
                    break;
                case "Fly":
                    if (whole)
                    {
                        offset.y = .036f*coil - .119f*hit + .025f*kick;
                        offset.z = .071f*hit;
                        rot = new Vector3(24f*hit - 11f*kick, 0f, -15f*coil + 12f*drag);
                    }
                    if (joint=="Head") rot.x = -16f*hit + 6f*kick;
                    if (joint=="Tail") rot = new Vector3(-25f*coil + 42f*drag, 0f, -14f*drag);
                    break;
                case "Dustling":
                    float rake = Pulse(t, side > 0f ? .13f : 0f, side > 0f ? .54f : .31f, .95f);
                    if (whole)
                    {
                        rot = new Vector3(13f*hit - 6f*kick, 17f*(hit-kick), 9f*(coil-drag));
                        size.y -= .12f*drag;
                        offset.z = .054f*hit;
                    }
                    if (joint=="Head") rot = new Vector3(17f*drag, -10f*hit, 6f*kick);
                    if (joint.StartsWith("Arm", StringComparison.Ordinal))
                    {
                        rot.x = -49f*rake + 12f*kick;
                        rot.z = side * 19f*rake;
                        rot.y = side * (22f*coil - 24f*drag);
                    }
                    if (leg) rot.z = side * 12f*hit;
                    break;
                case "WindUp":
                    // Two increasingly short running strides while the ratchet unwinds.
                    float turn = Mathf.PI*2f*Ease(-.13f,1.13f,t);
                    float driveBeat = Mathf.Sin(2f*turn)*side;
                    float high = Mathf.Max(0f, side*Mathf.Cos(2f*turn));
                    float rush = Ease(0f,.21f,t) * (1f-Ease(.76f,1f,t));
                    if (whole)
                    {
                        rot = new Vector3(19f*rush - 8f*kick, 7f*driveBeat*rush, 4f*Mathf.Cos(2f*turn)*rush);
                        offset.z = -.049f*rush;
                    }
                    if (joint=="Key") rot.x = 360f*Ease(0f,1f,t);
                    if (joint=="Head") rot.x = -15f*rush + 11f*kick;
                    if (leg)
                    {
                        rot.x = (-34f*driveBeat - 9f)*rush;
                        offset.y = .084f*high*high*rush;
                    }
                    if (joint.StartsWith("Arm",StringComparison.Ordinal))
                        rot.x = (32f*driveBeat - 38f)*rush - 24f*kick;
                    break;
                case "Tick":
                    float launch = 1f-Ease(0f,.26f,t);
                    float tuck = Pulse(t,.06f,.39f,.79f);
                    float reach = Ease(.41f,.78f,t);
                    if (whole)
                    {
                        rot.x = -17f*launch - 6f*tuck + 28f*reach;
                        size.y += -.21f*launch + .085f*tuck - .085f*Ease(.88f,1f,t);
                    }
                    if (leg)
                    {
                        float extend = Ease(.42f+index*.047f,.76f+index*.047f,t);
                        rot.y = side * (19f*tuck + (index < 2 ? -26f : 17f)*extend);
                        rot.z = side * (34f*tuck - 13f*extend);
                    }
                    if (joint.StartsWith("Mandible",StringComparison.Ordinal))
                        rot.y = side * (24f*Pulse(t,.34f,.63f,.85f) - 15f*reach);
                    break;
                case "Spitter":
                    // The shot is emitted at entry. Keep the throat open through the crossfade.
                    float spit = Pulse(t,0f,.22f,.65f);
                    float close = Ease(.22f,.70f,t);
                    if (whole)
                    {
                        rot.x = -9f*(1f-close) + 24f*spit - 7f*kick;
                        offset.z = .067f*spit - .042f*drag;
                    }
                    if (joint.StartsWith("Jaw",StringComparison.Ordinal))
                        rot.x = -side * (side>0f ? 31f : 48f) * (1f-close);
                    if (joint=="Gut")
                    {
                        size += new Vector3(.20f,.17f,.12f)*(1f-Ease(.03f,.32f,t))
                            - new Vector3(.14f,.22f,.11f)*hit + Vector3.one*.047f*kick;
                        offset.z = .039f*spit;
                    }
                    if (leg) rot.z = side * 14f*drag;
                    break;
                case "Popper":
                    float surge = Ease(.22f,.98f,t);
                    if (whole)
                    {
                        rot.x = 13f*hit - 8f*surge;
                        rot.z = -7f*coil + 6f*hit - 4f*kick;
                        size.y -= .13f*coil + .11f*surge;
                    }
                    if (joint=="Sack")
                    {
                        size += new Vector3(.20f,.33f,.21f)*surge + Vector3.one*.11f*hit;
                        offset.z = -.044f*hit + .037f*kick;
                        rot.z = -12f*drag;
                    }
                    if (leg) rot.z = side * (12f*hit - 18f*surge);
                    break;
                default: // The small head follows the large head by part of a stride.
                    bool single = name=="SplitterWhelp";
                    float jab = single ? hit : joint=="BudL" ? Pulse(t,.05f,.37f,.80f) : Pulse(t,.22f,.57f,1f);
                    if (whole)
                    {
                        size += new Vector3(-.06f,.08f,.13f)*hit;
                        rot = new Vector3(14f*hit-7f*kick, 0f, single ? 7f*drag : 9f*(hit-kick));
                        offset.z = -.031f*coil;
                    }
                    if (joint.StartsWith("Bud",StringComparison.Ordinal))
                    {
                        rot.x = 23f*jab - 9f*kick;
                        rot.z = side * (14f*coil - 8f*jab);
                        offset.z = (single ? .048f : .082f)*jab;
                    }
                    if (leg) rot.x = (index==0 ? -25f : 21f)*drag;
                    break;
            }
        }

        private static void Recover(string name, string joint, bool whole, float side, float t,
            ref Vector3 rot, ref Vector3 offset, ref Vector3 size)
        {
            // A braced landing, then a smaller counter-motion trailing through the extremities.
            bool landing = name=="Tick";
            float impact = landing ? 1f-Ease(.08f,.46f,t) : Pulse(t,0f,.15f,.46f);
            float rebound = Pulse(t,.19f,.44f,.83f);
            float trail = Pulse(t,.28f,.55f,.96f);
            if (whole)
            {
                rot.x = (landing ? 23f : name=="WindUp" ? -12f : 6f)*impact - 5f*rebound;
                rot.z = (name=="Fly" ? -18f : 4f)*rebound;
                if (name=="Fly") offset.y = .081f*rebound;
                else size.y += (landing ? -.21f : -.068f)*impact + .031f*rebound;
                offset.z = -.033f*impact + .012f*rebound;
            }
            if (joint.StartsWith("Leg",StringComparison.Ordinal)) rot.z = side * ((landing ? -19f : -7f)*impact + 6f*rebound);
            if (joint.StartsWith("Arm",StringComparison.Ordinal)) rot.x = -18f*impact + 13f*trail;
            if (joint.StartsWith("Jaw",StringComparison.Ordinal) || joint.StartsWith("Mandible",StringComparison.Ordinal))
            {
                if (name=="Spitter") rot.x = -side*8f*trail;
                else rot.y = side*(11f*rebound-4f*trail);
            }
            if (joint is "BudL" or "BudR" or "Gut" or "Sack")
            {
                rot.z = side*(9f*rebound-6f*trail);
                size += new Vector3(.055f,-.089f,.045f)*(impact-.56f*trail);
            }
            if (joint=="Tail") rot.x = 22f*impact - 15f*trail;
            if (joint=="Head") rot.x = -11f*impact + 8f*trail;
            if (joint=="Key") rot.x = 34f*impact - 11f*trail;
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
