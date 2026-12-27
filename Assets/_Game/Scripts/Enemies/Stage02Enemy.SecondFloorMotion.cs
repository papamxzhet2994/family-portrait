using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        // Used by both the existing hit code and the pose sampler. Never gate a hit on animation.
        private float SecondContactAt => SecondRanged ? secondMove == SecondMove.Fork ? .28f : .23f :
            continuousCombat ? archetype == Archetype.Grudge ? .31f : .21f : .10f;
        private const float SecondEchoAt = .60f;
        private const float ScissorGap = .145f;
        private FoeRig firstSkin, partnerSkin;
        private FoeRig LiveSkin => twinSecondary ? partnerSkin : firstSkin;
        private AnimationState floorAccent, floorAttack, floorTell, floorRest, floorGait;
        private float floorAccentWeight, dollStride, skinStride, skinDelta;

        private void BindSecondFloorMotion()
        {
            if (visual && archetype != Archetype.BrokenDoll)
            {
                var stage = visual.Find("Acting root");
                if (stage && stage.childCount > 0 && stage.GetChild(0).Find("Hips"))
                {
                    firstSkin = new FoeRig(stage.GetChild(0));
                    if (stage.childCount > 1) partnerSkin = new FoeRig(stage.GetChild(1));
                }
            }
            Animation rig = legacyAnimation ? legacyAnimation : visual ? visual.GetComponentInChildren<Animation>(true) : null;
            if (!rig) return;
            floorAccent = rig["Body accent"];
            floorGait = rig["Chase"];
            floorAttack = rig["Attack"];
            floorTell = rig["Telegraph"];
            floorRest = rig["Recovery"];
            if (floorAccent == null) return;
            // Base states crossfade on layer 0. The accent is a delta from an identity
            // first frame and touches only authored joints, never the body collider.
            floorAccent.layer = 2;
            floorAccent.blendMode = AnimationBlendMode.Additive;
            floorAccent.wrapMode = WrapMode.ClampForever;
            floorAccent.speed = 0f;
            ClearSecondFloorMotion();
            StateChanged += (_, state) =>
            {
                if (state is State.Idle or State.Spawn or State.Death or State.Hurt)
                    ClearSecondFloorMotion();
            };
        }

        private void ClearSecondFloorMotion()
        {
            floorAccentWeight = dollStride = 0f;
            if (floorAccent == null) return;
            floorAccent.weight = 0f;
            floorAccent.enabled = false;
        }

        private static void AlignSecondClip(AnimationState clip, float phase)
        {
            if (clip == null) return;
            clip.speed = 0f;
            clip.normalizedTime = Mathf.Clamp01(phase);
        }

        private void SampleSecondFloorMotion(float travelledSpeed, float dt)
        {
            if (LiveSkin != null)
            {
                skinDelta = dt;
                float weight = CurrentState == State.Chase ? Mathf.Clamp01(travelledSpeed / Mathf.Max(.1f,Speed)) : 0f;
                skinStride = Mathf.Lerp(skinStride,weight,1f-Mathf.Exp(-16f*dt));
            }
            // Chase height comes from the foot plant, scaled by *travelled* speed.
            // A doll pushing into furniture must not keep bouncing on the spot.
            if (archetype == Archetype.BrokenDoll && visual)
            {
                float target = CurrentState == State.Chase ? Mathf.Clamp01(travelledSpeed / Mathf.Max(.1f, Speed)) : 0f;
                dollStride = Mathf.MoveTowards(dollStride, target, dt * 12f);
                if (CurrentState == State.Attack && SecondLeap)
                    visual.localPosition += Vector3.up * (.83f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(stateAge / secondDuration)));
                else if (CurrentState == State.Chase && floorGait != null)
                {
                    float phase = Mathf.Repeat(floorGait.normalizedTime, 1f);
                    // The doll's two compression/takeoff pairs are not evenly spaced in her authored gait.
                    float hop = Mathf.Max(DollHop(phase, .16f, .34f, .54f), DollHop(phase, .62f, .83f, 1f));
                    visual.localPosition += Vector3.up * (.11f * dollStride * hop);
                }
            }

            if (floorAccent == null) return;
            float pose, strength;
            if (CurrentState == State.Telegraph)
            {
                float t = Mathf.Clamp01(stateAge / Mathf.Max(.01f, warningTime));
                AlignSecondClip(floorTell, t);
                pose = .30f * Mathf.SmoothStep(0f, 1f, t / .84f);
                strength = 1f;
            }
            else if (CurrentState == State.Attack)
            {
                float duration = Mathf.Max(.01f, secondDuration);
                float t = Mathf.Clamp01(stateAge / duration);
                // Rush damage is swept along the path and leap damage is on landing.
                // Neither gets a fake midair impact beat from a melee-swing clip.
                if (SecondRush || SecondLeap)
                {
                    AlignSecondClip(floorAttack, t);
                    pose = SecondLeap
                        ? t < .58f ? Mathf.Lerp(.30f,.50f,t/.58f) : Mathf.Lerp(.50f,.69f,(t-.58f)/.42f)
                        : t < .32f ? Mathf.Lerp(.30f,.50f,t/.32f) : Mathf.Lerp(.50f,.86f,(t-.32f)/.68f);
                    strength = secondMove == SecondMove.LongRush ? 1f : .86f;
                }
                else
                {
                    float contact = Mathf.Min(SecondContactAt, duration);
                    // Normalized peaks in the original articulated takes (the two Twins have separate rigs).
                    float key = archetype switch
                    {
                        Archetype.Puppet => .13f, Archetype.Hollow => .16f,
                        Archetype.Twins => twinSecondary ? .13f : .18f,
                        Archetype.Grudge => .29f, _ => .15f
                    };
                    float frame = stateAge <= contact ? key * Mathf.Clamp01(stateAge/contact)
                        : Mathf.Lerp(key, 1f, Mathf.InverseLerp(contact, duration, stateAge));
                    AlignSecondClip(floorAttack, frame);
                    float start = warningTime > 0f ? .30f : 0f;
                    if (secondMove == SecondMove.Repeat && stateAge >= (contact + SecondEchoAt) * .5f)
                    {
                        float reset = (contact + SecondEchoAt) * .5f;
                        float second = stateAge <= SecondEchoAt
                            ? Mathf.Lerp(0,key,Mathf.InverseLerp(reset,SecondEchoAt,stateAge))
                            : Mathf.Lerp(key,1,Mathf.InverseLerp(SecondEchoAt,duration,stateAge));
                        AlignSecondClip(floorAttack, second);
                        pose = SecondAccentPhase(stateAge - reset, SecondEchoAt - reset, duration - reset, 0f);
                    }
                    else
                    {
                        float end = secondMove == SecondMove.Repeat ? (contact + SecondEchoAt) * .5f : duration;
                        if (secondMove == SecondMove.Repeat && stateAge > contact)
                            AlignSecondClip(floorAttack,Mathf.Lerp(key,1,Mathf.InverseLerp(contact,end,stateAge)));
                        if (secondMove == SecondMove.Scissor && stateAge > contact)
                            AlignSecondClip(floorAttack,stateAge <= contact + ScissorGap
                                ? Mathf.Lerp(key,.37f,(stateAge-contact)/ScissorGap)
                                : Mathf.Lerp(.37f,1,Mathf.InverseLerp(contact+ScissorGap,end,stateAge)));
                        pose = SecondAccentPhase(stateAge, contact, end, start);
                    }
                    strength = secondMove is SecondMove.Scissor or SecondMove.Fork or SecondMove.Repeat ? 1f : .78f;
                }
            }
            else if (CurrentState == State.Recovery)
            {
                AlignSecondClip(floorRest, Mathf.Clamp01(stateAge / Mathf.Max(.01f, timeLeft + stateAge)));
                // Don't rewind a just-blocked rush into a second attack. Keep its actual
                // last silhouette and let the existing recovery clip absorb it.
                pose = floorAccent.normalizedTime;
                strength = 0f;
            }
            else if (CurrentState == State.Chase && floorGait != null)
            {
                float stride = Mathf.Clamp01(travelledSpeed / Mathf.Max(.1f, Speed));
                float phase = Mathf.Repeat(floorGait.normalizedTime, 1f);
                // Drag -> catch in the arms of the Grudge; string twitch at the light step
                // of Puppet. Ranged bodies stay still enough to distinguish their release.
                float lead = archetype switch
                {
                    Archetype.Puppet => .10f, Archetype.Grudge => .63f, Archetype.BrokenDoll => .16f,
                    Archetype.Twins => twinSecondary ? .31f : .13f, _ => .25f
                };
                pose = .15f + .15f * Mathf.Cos((phase - lead) * (2f*Mathf.PI));
                strength = (SecondFloorBackline ? .26f : .50f) * stride;
            }
            else { pose = 0f; strength = 0f; }

            float rate = strength > floorAccentWeight ? 16f : 9f;
            floorAccentWeight = Mathf.MoveTowards(floorAccentWeight, strength, rate * dt);
            floorAccent.enabled = floorAccentWeight > .0001f;
            if (!floorAccent.enabled) return;
            floorAccent.normalizedTime = Mathf.Clamp01(pose);
            floorAccent.weight = floorAccentWeight;
        }

        // Ready, load, release, settle. The additive pose is back at identity (1)
        // before a repeated shot reloads the accent from its identical frame 0.
        internal static float SecondAccentPhase(float age, float contact, float end, float start)
        {
            if (age <= contact)
            {
                float t = Mathf.Clamp01(age / Mathf.Max(.001f,contact));
                return t < .65f ? Mathf.Lerp(start,.30f,t/.65f) : Mathf.Lerp(.30f,.50f,(t-.65f)/.35f);
            }
            return Mathf.Lerp(.50f,1f,Mathf.InverseLerp(contact,end,age));
        }

        private static float DollHop(float phase, float takeoff, float apex, float landing)
        {
            if (phase <= takeoff || phase >= landing) return 0f;
            return phase <= apex ? Mathf.SmoothStep(0f,1f,(phase-takeoff)/(apex-takeoff))
                : Mathf.SmoothStep(1f,0f,(phase-apex)/(landing-apex));
        }
    }
}
