using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class MrCuddlesBoss
    {
        private const float FirstRip = .18f, SecondRip = .86f, SeamWidth = .55f;
        private BossCueMesh threads;
        private readonly Vector3[] stitchFrom = new Vector3[2], stitchTo = new Vector3[2];
        private bool snagged;
        private static readonly Color Wool = new(.76f,.63f,.44f);
        private static readonly Color Cotton = new(.35f,.13f,.10f);

        private void PinStitches(Vector3 targetPoint)
        {
            snagged = false;
            var cross = origin + aim*Mathf.Clamp(Vector3.Dot(targetPoint-origin,aim),1.6f,5.6f);
            var side = Vector3.Cross(Vector3.up,aim);
            var area = Rect.MinMaxRect(arena.min.x+.21f,arena.min.z+.21f,arena.max.x-.21f,arena.max.z-.21f);
            for (int i=0; i<2; i++)
            {
                var from = stitchFrom[i] = origin + side*(i==0 ? -1.13f : 1.13f);
                var dir = (cross-from).normalized;
                stitchTo[i] = from + dir*ArenaLine.Travel(area,Flat(from),Flat(dir),6.9f);
            }
        }

        private void Rip(int index)
        {
            Stage02Audio.Active?.PlayCuddlesCue(index == 0 ? CuddlesSound.RipLeft : CuddlesSound.RipRight,
                Paw(index));
            CameraFeedback?.Shake(index==0 ? .057f : .082f);
        }

        // The cord itself is the damaging object; a distant player cannot get hit
        // until its advancing tip has actually reached that part of the floor.
        private void SweepStitch(int index, float age, float dt)
        {
            float delay = age - (index == 0 ? FirstRip : SecondRip);
            if (snagged || delay < 0f || delay - dt > CuddlesTiming.StitchExtension)
                return;
            Vector3 a = stitchFrom[index], b = stitchTo[index];
            Vector3 tip = Vector3.Lerp(a, b, CuddlesTiming.StitchReach(delay));
            if (ArenaLine.DistanceSquaredToSegment(Flat(target.transform.position), Flat(a), Flat(tip))
                > SeamWidth * SeamWidth)
                return;
            snagged = true;
            target.ApplyDamage(1f, Direction(a-target.transform.position)*2.1f, gameObject);
        }

        private Vector3 Paw(int index) => plush == null ? stitchFrom[index]+Vector3.up :
            plush[index==0 ? "HandL" : "HandR"].position;

        private void DrawThreads(float age, float progress)
        {
            if (state != State.Attack || move != CuddlesAttack.Stitch)
            {
                threads?.Clear();
                return;
            }

            threads ??= new BossCueMesh(transform,"Cuddles / pulled seams");
            var form = threads.Begin();
            var up = Vector3.up;
            {
                float clock = age;
                for (int i=0; i<2; i++)
                {
                    float strike = i==0 ? FirstRip : SecondRip;
                    float delay = clock-strike;
                    if (i==1 && !first || delay>.35f) continue;
                    var a = stitchFrom[i]+up*.076f;
                    var b = stitchTo[i]+up*.076f;
                    var forward = (b-a).normalized;
                    var edge = Vector3.Cross(up,forward);
                    var hand = Paw(i);
                    if (delay < 0)
                    {
                        // Only the loose seam at the paw is visible before a rip.
                        // No projected boundaries, buttons or full-length aiming lines.
                        float coil = Mathf.Clamp01(1f + delay / .28f);
                        if (coil > 0f)
                        {
                            Vector3 loop = hand - up * (.24f + .18f * (1f - coil));
                            form.Arc(hand, loop + transform.right * .13f, hand + transform.forward * .13f,
                                .027f * Mathf.Lerp(.5f, 1f, coil), Cotton, Wool, .82f, 8);
                        }
                    }
                    else
                    {
                        float extend = CuddlesTiming.StitchReach(delay);
                        float retract = Mathf.Clamp01((delay - CuddlesTiming.StitchExtension) /
                            (.35f - CuddlesTiming.StitchExtension));
                        float reach = extend * (1f - retract * retract);
                        Vector3 tip = Vector3.Lerp(a,b,reach);
                        // A thick frayed cord follows the moving paw and unfurls away
                        // from the bear, then drops and recoils. No line on the floor.
                        Vector3 end = Vector3.Lerp(hand,tip + up * .09f,Mathf.Clamp01(reach * 5f));
                        float bow = Mathf.Sin(extend * Mathf.PI) * .55f + .13f * (1f - retract);
                        Vector3 mid = Vector3.Lerp(hand,end,.54f) + up * bow +
                            edge * (.17f * Mathf.Sin(delay * 26f) * (1f - retract));
                        float thickness = .074f * (1f - retract);
                        form.Arc(hand,mid,end,thickness,Cotton,Wool,1f,12);
                        for (int strand = -1; strand <= 1; strand += 2)
                            form.Arc(hand,mid+edge*strand*.065f,end+edge*strand*.07f,
                                thickness*.36f,Wool,Cotton,.85f,9);
                        if (delay >= CuddlesTiming.StitchExtension)
                            form.Debris(tip,retract,.36f,.25f,.037f,i*4.6f,
                                CombatVisuals.Details(5,1),Cotton,Wool,a.y);
                    }
                }
            }
            threads.Upload();
        }
    }
}
