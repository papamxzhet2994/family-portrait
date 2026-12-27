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
        private static readonly Color Wool = new(.97f,.81f,.56f);
        private static readonly Color Cotton = new(.64f,.095f,.074f);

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
            var a = stitchFrom[index];
            var b = stitchTo[index];
            if (!snagged && ArenaLine.DistanceSquaredToSegment(Flat(target.transform.position),
                    Flat(a),Flat(b)) <= SeamWidth*SeamWidth)
            {
                snagged = true;
                target.ApplyDamage(1f,Direction(a-target.transform.position)*2.1f,gameObject);
            }
            Stage02Audio.Active?.PlayToyChestCue((a+b)*.5f,true);
            CameraFeedback?.Shake(index==0 ? .057f : .082f);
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
                        float t = Mathf.Clamp01(delay/.35f);
                        for (int s=-1; s<=1; s++)
                        {
                            var end = Vector3.Lerp(b,a,t*t)+edge*(s*.28f)+up*(.08f+.4f*t);
                            var mid = (hand+end)*.5f + up*(.76f-1.42f*t);
                            form.Arc(hand,mid,end,.108f*(1-t),Cotton,Wool);
                        }
                        form.Debris(Vector3.Lerp(b,a,t*t),t,.45f,.34f,.045f,i*4.6f,
                            CombatVisuals.Details(6,1),Cotton,Wool,a.y);
                    }
                }
            }
            threads.Upload();
        }
    }
}
