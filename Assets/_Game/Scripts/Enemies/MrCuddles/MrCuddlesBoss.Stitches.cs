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

        private void DrawThreads(float age)
        {
            if (state != State.Attack || move != CuddlesAttack.Stitch)
            {
                threads?.Clear();
                return;
            }

            threads ??= new BossCueMesh(transform,"Cuddles / pulled seams");
            var form = threads.Begin();
            var up = Vector3.up;
            for (int i=0; i<2; i++)
            {
                float delay = age-(i==0 ? FirstRip : SecondRip);
                if (delay<-.28f || delay>=.44f) continue;
                var hand = Paw(i);
                Vector3 dir = (stitchTo[i]-stitchFrom[i]).normalized;
                Vector3 side = Vector3.Cross(up,dir);
                Vector3 floorTip = stitchTo[i]+up*.083f;
                if (delay<0)
                {
                    float wind = FoeRig.Ease(-.28f,0,delay);
                    var end = hand+dir*.18f;
                    form.Arc(hand,hand-up*(.67f-.36f*wind)+side*.32f,end,.04f*wind,Cotton,Wool);
                    continue;
                }
                float outwards = CuddlesTiming.StitchReach(delay);
                float withdraw = FoeRig.Ease(CuddlesTiming.StitchExtension,.44f,delay);
                var tip = Vector3.Lerp(stitchFrom[i],floorTip,outwards);
                var endPoint = Vector3.Lerp(hand,tip+up*.095f,Mathf.Clamp01(outwards*6)*(1-withdraw));
                var tangent = endPoint-hand;
                float arch = .63f*Mathf.Sin(outwards*Mathf.PI)+.14f+withdraw*.64f;
                float pull = 1-withdraw;
                float radius = .045f*pull;
                // The twist travels along the lash. Its heavy knot always follows
                // the advancing hit, then the cords slacken and fall back together.
                for (int strand=0;strand<3;strand++)
                {
                    for (int j=0;j<=32;j++)
                    {
                        float u=j/32f, curve=Mathf.Sin(Mathf.PI*u);
                        float a=strand*2.0944f+15.7f*u-18*delay;
                        var p=Vector3.Lerp(hand,endPoint,u)+up*(curve*arch);
                        p+=side*(curve*.14f*Mathf.Sin(u*8-delay*22));
                        p+=(side*Mathf.Cos(a)+up*Mathf.Sin(a))*radius*1.14f;
                        form.Ring(p,tangent+up*(arch*Mathf.PI*Mathf.Cos(Mathf.PI*u)),radius,
                            strand==0 ? Wool : strand==1 ? Cotton : new Color(.56f,.29f,.14f),j==0,j==32);
                    }
                }
                for (int j=0;j<3;j++)
                {
                    var q=Quaternion.AngleAxis(j*60,dir)*side;
                    float r=.19f*pull;
                    form.Arc(endPoint-dir*r,endPoint+q*(2*r),endPoint+dir*r,.093f*pull,Wool,Cotton);
                    form.Arc(endPoint-dir*r,endPoint-q*(2*r),endPoint+dir*r,.093f*pull,Cotton,Wool);
                }
                if (delay>=CuddlesTiming.StitchExtension)
                    form.Debris(floorTip,withdraw,.63f,.44f,.068f,i*4.6f,
                        CombatVisuals.Details(10,2),Cotton,Wool,baseY);
            }
            threads.Upload();
        }
    }
}
