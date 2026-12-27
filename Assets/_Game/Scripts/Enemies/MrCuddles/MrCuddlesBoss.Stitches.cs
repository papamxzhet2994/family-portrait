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
            if (state is not (State.Warn or State.Attack) ||
                move is not (CuddlesAttack.Stitch or CuddlesAttack.Hug))
            {
                threads?.Clear();
                return;
            }

            threads ??= new BossCueMesh(transform,"Cuddles / pulled seams");
            var form = threads.Begin();
            var ink = CombatVisuals.Hazard(new Color(.98f,.38f,.17f));
            var up = Vector3.up;
            if (move == CuddlesAttack.Hug)
            {
                // Pin the farthest possible reach, trim the threads as the arms close.
                float reach = Mathf.Min(CuddlesTiming.HugDistanceAt(CuddlesTiming.HugEnd),
                    Mathf.Max(0,Vector3.Dot(locked-origin,aim)))+1.16f;
                Vector3 side = Vector3.Cross(up,aim);
                for (int s=-1; s<=1 && !first; s+=2)
                {
                    if (state==State.Attack && age>=CuddlesTiming.HugEnd) break;
                    Vector3 pin = origin+aim*reach+side*(s*radius)+up*.082f;
                    Vector3 here = transform.position+side*(s*radius)+up*.082f;
                    int count = Mathf.Max(1,Mathf.CeilToInt((pin-here).magnitude/.49f));
                    for (int i=0;i<count;i++)
                        BossCueMesh.Cord(form,Vector3.Lerp(here,pin,i/(float)count),
                            Vector3.Lerp(here,pin,(i+.65f)/count),.035f,ink);
                    BossFinale.Button(form,pin,side*.14f,up*.14f,aim*.14f,Cotton,Wool);
                }
            }
            else
            {
                float clock = state==State.Warn ? (progress-1f)*(until-since) : age;
                for (int i=0; i<2; i++)
                {
                    float strike = i==0 ? FirstRip : SecondRip;
                    float delay = clock-strike;
                    if (i==1 && !first || delay>.35f) continue;
                    float pull = Mathf.SmoothStep(0,1,Mathf.InverseLerp(i==0 ? -1.14f : FirstRip,strike,clock));
                    var a = stitchFrom[i]+up*.076f;
                    var b = stitchTo[i]+up*.076f;
                    var forward = (b-a).normalized;
                    var edge = Vector3.Cross(up,forward);
                    var hand = Paw(i);
                    if (delay < 0)
                    {
                        for (int side=-1; side<=1; side+=2)
                        {
                            var v = edge*(side*SeamWidth);
                            BossCueMesh.Cord(form,a+v,b+v,.026f+.018f*pull,ink);
                            for(int j=1; j<=7; j++)
                            {
                                Vector3 p = Vector3.Lerp(a,b,j*.124f);
                                Vector3 raised = p+up*(.06f+pull*.084f);
                                form.Arc(p+v*.85f,raised,raised+forward*.21f,.028f,Wool,ink,1,4);
                            }
                        }
                        BossFinale.Button(form,b,edge*.24f,up*.24f,forward*.24f,Cotton,Wool);
                        form.Arc(hand,Vector3.Lerp(hand,b,.54f)+up*(1.9f*(1-pull)-.42f),b,
                            .054f,Cotton,ink,.88f);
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
                        form.Debris((a+b)*.5f,t,2.4f,1.14f,.099f,i*4.6f,
                            CombatVisuals.Details(21,3),Cotton,Wool,a.y);
                    }
                }
            }
            threads.Upload();
        }
    }
}
