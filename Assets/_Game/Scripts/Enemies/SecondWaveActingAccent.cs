using System.Collections.Generic;
using UnityEngine;
using Kind = FamilyPortrait.Enemies.Stage02Enemy.Archetype;

namespace FamilyPortrait.Enemies
{
    // A small second acting pass over the existing skinned poses. The legacy clips
    // retain the planted body and own the clock; this never moves the gameplay root.
    [DisallowMultipleComponent]
    internal sealed class SecondWaveActingAccent : MonoBehaviour
    {
        private enum Part { Leg, Jaw, Gut, Sack, Bud }
        private struct Joint
        {
            internal Transform bone;
            internal Part part;
            internal int side, row;
            internal Quaternion basis, invertedBasis, savedTurn;
            internal Vector3 right, up, ahead, savedPosition, savedScale;
        }

        private struct Acting
        {
            internal float gather, contact, returnBeat, hurt, gaitA, gaitB;
        }

        private Animation rig;
        private AnimationState prep, strike, recover, hit, walk, reposition;
        private Stage02Enemy actor;
        private Kind kind;
        private Joint[] joints;
        private bool written;

        internal static void Attach(Animation rig, Kind kind)
        {
            if (!rig || kind is not (Kind.Tick or Kind.Spitter or Kind.Popper or Kind.Splitter or Kind.SplitterWhelp)
                || rig.GetComponent<SecondWaveActingAccent>() != null) return;
            var body = rig.transform.Find("ActingRoot/Art/Puppet/Body");
            // Do not attach to legacy fallback meshes whose bind axes are unknown.
            if (!body) return;
            var layer = rig.gameObject.AddComponent<SecondWaveActingAccent>();
            layer.Bind(rig, body, kind);
        }

        private void Bind(Animation source, Transform body, Kind archetype)
        {
            rig = source;
            kind = archetype;
            actor = rig.GetComponentInParent<Stage02Enemy>();
            prep = rig["Telegraph"]; strike = rig["Attack"]; recover = rig["Recovery"];
            hit = rig["Hurt"]; walk = rig["Chase"]; reposition = rig["Reposition"];
            var parts = new List<Joint>(10);
            foreach (Transform bone in body)
            {
                string n = bone.name;
                Part part;
                if (n.StartsWith("Leg",System.StringComparison.Ordinal)) part = Part.Leg;
                else if (n.StartsWith("Mandible",System.StringComparison.Ordinal) || n.StartsWith("Jaw",System.StringComparison.Ordinal)) part = Part.Jaw;
                else if (n == "Gut") part = Part.Gut;
                else if (n == "Sack") part = Part.Sack;
                else if (n == "BudL" || n == "BudR") part = Part.Bud;
                else continue;
                if ((kind == Kind.Spitter && part == Part.Leg) ||
                    ((kind == Kind.Splitter || kind == Kind.SplitterWhelp) && part != Part.Bud)) continue;
                // The raw FBX uses centimetres and rolled sockets. Author poses in
                // metres along the visual's axes, measured in the rig's bind pose.
                var basis = Quaternion.Inverse(body.rotation) * rig.transform.rotation;
                float lateral = rig.transform.InverseTransformPoint(bone.position).x;
                parts.Add(new Joint {
                    bone = bone, part = part, basis = basis, invertedBasis = Quaternion.Inverse(basis),
                    side = n == "JawUpper" ? 1 : n == "JawLower" ? -1 : lateral > 0f ? 1 : -1,
                    row = n[n.Length-1] >= '0' && n[n.Length-1] <= '9' ? n[n.Length-1]-'0' : 0,
                    right = body.InverseTransformVector(rig.transform.TransformVector(Vector3.right)),
                    up = body.InverseTransformVector(rig.transform.TransformVector(Vector3.up)),
                    ahead = body.InverseTransformVector(rig.transform.TransformVector(Vector3.forward))
                });
            }
            joints = parts.ToArray();
        }

        // Remove exactly the offset we own BEFORE this frame's native Animation
        // samples the unmodified clips. This also handles culled/paused clips.
        private void Update() => Restore();
        private void OnDisable() => Restore();
        private void Restore()
        {
            if (!written) return;
            written = false;
            for (int i=0; i<joints.Length; ++i)
            {
                ref var j = ref joints[i];
                if (!j.bone) continue;
                j.bone.SetLocalPositionAndRotation(j.savedPosition, j.savedTurn);
                if (j.part is Part.Gut or Part.Sack) j.bone.localScale = j.savedScale;
            }
        }

        private static float Phase(AnimationState clip, out float weight)
        {
            weight = clip != null && clip.enabled ? Mathf.Clamp01(clip.weight) : 0f;
            return weight > .0001f ? Mathf.Clamp01(clip.normalizedTime) : 0f;
        }
        private static float Wave(AnimationState clip, float phase)
        {
            if (clip == null || !clip.enabled || clip.weight <= .0001f) return 0f;
            return Mathf.Clamp01(clip.weight) * Mathf.Sin((Mathf.Repeat(clip.normalizedTime,1f)+phase)*2f*Mathf.PI);
        }
        private static float Ramp(float a, float b, float t)
        {
            float u = Mathf.Clamp01((t-a)/(b-a));
            return u*u*(3f-2f*u);
        }
        private static float Beat(float a, float b, float c, float t) =>
            Ramp(a,b,t)*(1f-Ramp(b,c,t));

        private void LateUpdate()
        {
            if (actor && actor.IsDefeated) { enabled = false; return; }
            if (!rig || !rig.isActiveAndEnabled || !rig.isPlaying || joints == null) return;
            var a = new Acting();
            float t = Phase(strike, out float w), p = Phase(prep, out float v);
            float r = Phase(recover, out float k), h = Phase(hit, out float z);
            a.hurt = z * Beat(.00f,.19f,.89f,h);
            a.gaitA = Wave(walk,0f)+Wave(reposition,0f);
            a.gaitB = Wave(walk,-.21f)+Wave(reposition,-.21f);
            switch (kind)
            {
                case Kind.Tick:
                    a.gather = v*Ramp(.08f,.81f,p) + w*Beat(0f,.26f,.58f,t);
                    // The jump already owns Y. Spread the leading hooks on the
                    // descent where the controller starts checking contact (62%).
                    a.contact = w*Beat(.42f,.66f,1f,t);
                    a.returnBeat = k*Beat(0f,.21f,.76f,r);
                    break;
                case Kind.Spitter:
                    a.gather = v*Ramp(.12f,.85f,p);
                    // Shot is emitted on entry in live rooms; recoil immediately,
                    // never add a fake aim pose after the projectile has left.
                    a.contact = w*(1f-Ramp(.17f,.72f,t));
                    a.returnBeat = k*Beat(.10f,.42f,.90f,r);
                    break;
                case Kind.Popper:
                    a.gather = v*(.45f*Beat(.03f,.25f,.48f,p)+.72f*Beat(.43f,.65f,.85f,p)+Ramp(.76f,.99f,p))
                             + w*Beat(0f,.22f,.58f,t);
                    // Keep the terminal swell open until the same-frame rupture.
                    a.contact = w*Ramp(.38f,.90f,t);
                    break;
                default:
                    bool small = kind == Kind.SplitterWhelp;
                    a.gather = v*Ramp(.08f,.82f,p) + w*Beat(0f,small?.15f:.21f,small?.37f:.43f,t);
                    a.contact = w*Beat(.17f,small?.41f:.45f,small?.76f:.82f,t);
                    a.returnBeat = w*Beat(.43f,.68f,1f,t) + k*Beat(.03f,.26f,.83f,r)*.6f;
                    break;
            }
            if (Mathf.Abs(a.gaitA)+Mathf.Abs(a.gaitB)+a.gather+a.contact+a.returnBeat+a.hurt < .0001f) return;
            for (int i=0; i<joints.Length; ++i)
            {
                ref var j = ref joints[i];
                Pose(j, a, out Vector3 turn, out Vector3 shift, out float swell);
                j.savedTurn = j.bone.localRotation;
                j.savedPosition = j.bone.localPosition;
                j.savedScale = j.bone.localScale;
                var delta = j.basis*Quaternion.Euler(turn)*j.invertedBasis;
                j.bone.SetLocalPositionAndRotation(j.savedPosition+j.right*shift.x+j.up*shift.y+j.ahead*shift.z,
                    delta*j.savedTurn);
                if (swell != 0f) j.bone.localScale = j.savedScale*(1f+swell);
            }
            written = true;
        }

        private void Pose(Joint j, Acting a, out Vector3 turn, out Vector3 shift, out float swell)
        {
            turn = shift = Vector3.zero; swell = 0f;
            float s = j.side, g = a.gather, c = a.contact, f = a.returnBeat, h = a.hurt;
            switch (kind)
            {
                case Kind.Tick:
                    if (j.part == Part.Jaw)
                    {
                        turn.y = s*(16f*c-9f*g-8f*h);
                        shift.z = .021f*c;
                    }
                    else if (j.part == Part.Leg)
                    {
                        float front = 1f-j.row/3f;
                        turn.y = s*(g*(6f-11f*front)+c*(21f*front-9f)-5f*front*f);
                        shift = new Vector3(s*(.012f*g+.018f*c)*front,.023f*g*(1f-front),.045f*c*front);
                    }
                    break;
                case Kind.Spitter:
                    if (j.part == Part.Jaw)
                    {
                        turn.x = s*(c*13f-g*8f-f*6f);
                        turn.y = (s < 0f ? 7f : -2f)*f;
                        shift.z = (s < 0f ? .025f : -.011f)*c;
                    }
                    else if (j.part == Part.Gut)
                    {
                        shift = new Vector3(.012f*a.gaitB, .009f*f, .032f*g-.044f*c+.018f*f);
                        swell = .055f*g-.084f*c+.04f*f-.049f*h;
                    }
                    break;
                case Kind.Popper:
                    if (j.part == Part.Sack)
                    {
                        turn.z = -5f*a.gaitB + 8f*g - 10f*c + 8f*h;
                        shift = new Vector3(.026f*a.gaitB+.019f*c,.025f*c,.022f*g-.033f*c);
                        swell = .06f*g+.074f*c-.08f*h;
                    }
                    else if (j.part == Part.Leg)
                        turn.y = s*(4f*g+8f*c);
                    break;
                case Kind.Splitter:
                    if (j.part == Part.Bud)
                    {
                        // One lobe leads, the other yields then catches up.
                        float lead = s < 0f ? c-.48f*f : f-.43f*c;
                        turn.y = s*(-13f*lead-5f*g) + 6f*a.gaitA;
                        turn.z = s*(9f*g-7f*c+7f*h);
                        shift = new Vector3(s*(.021f*g+.012f*h),.014f*lead,.048f*lead+s*.011f*a.gaitB);
                    }
                    break;
                case Kind.SplitterWhelp:
                    if (j.part == Part.Bud)
                    {
                        turn.y = -10f*g+17f*c-10f*f+5f*a.gaitB;
                        turn.z = 8f*c-6f*f+10f*h;
                        shift = new Vector3(.016f*c-.010f*f,.010f*c,.022f*c-.018f*f);
                    }
                    break;
            }
        }
    }
}
