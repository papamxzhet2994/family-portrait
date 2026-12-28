using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;

namespace FamilyPortrait.Enemies
{
    public sealed partial class MrCuddlesBoss
    {
        private const float ThrowAt = .27f, BounceAt = .58f, ScatterAt = 1.35f, YarnEnd = 1.79f;
        private const float SpinStart = .32f, SpinEnd = 1.99f, CarouselEnd = 2.45f;
        private const float BallSize = .39f, ReelSize = .37f;
        private readonly Vector3[] lanes = new Vector3[3];
        private BossCueMesh sewingView;
        private Rect sewingBounds;
        private float orbit;
        private bool sewingHit, finishSound;

        private void PinSewing(Vector3 player)
        {
            sewingHit = finishSound = false;
            sewingBounds = Rect.MinMaxRect(arena.min.x+.47f,arena.min.z+.47f,arena.max.x-.47f,arena.max.z-.47f);
            orbit = Mathf.Clamp(Vector2.Distance(Flat(player),Flat(origin)),3.16f,4.35f);
            for (int i=0;i<3;i++)
            {
                var heading = Quaternion.AngleAxis((i-1)*32f,Vector3.up)*aim;
                lanes[i] = heading*ArenaLine.Travel(sewingBounds,Flat(origin),Flat(heading),i==1 ? 8f : 7.5f);
            }
        }

        // A low underarm throw, followed by two successively smaller bounces.
        // Lock all three lanes before the paws open. The gaps stay put.
        private Vector3 Ball(int i,float t)
        {
            float u = Mathf.InverseLerp(ThrowAt,ScatterAt,t);
            float drop = Mathf.InverseLerp(ThrowAt,BounceAt,t);
            float hop = Mathf.InverseLerp(BounceAt,.98f,t);
            float skip = Mathf.InverseLerp(.98f,ScatterAt,t);
            float height = BallSize+.96f*(1-drop*drop)+.82f*drop*(1-drop)
                +2.46f*hop*(1-hop)+.79f*skip*(1-skip);
            Vector3 release = aim*.94f+transform.right*((i-1)*.52f);
            return origin+Vector3.Lerp(release,lanes[i],u*(1.34f-.34f*u))+Vector3.up*height;
        }

        // The bobbins spin above the safe centre on long threads. Near a wall
        // they lift clear of the player instead of cutting through the inside lane.
        private Vector3 Reel(int i,float t)
        {
            float u = Mathf.InverseLerp(SpinStart,SpinEnd,t);
            float angle = 360f*(.65f*u+.35f*Mathf.SmoothStep(0f,1f,u));
            var radial = Quaternion.AngleAxis(angle,Vector3.up)*transform.right*(i==0 ? -1 : 1);
            float extent = ArenaLine.Travel(sewingBounds,Flat(origin),Flat(radial),orbit);
            float rise = 1f-Ease(2.62f,3.10f,extent);
            float bob = .16f*(1-Mathf.Cos(u*4f*Mathf.PI));
            return origin+radial*extent+Vector3.up*(.55f+bob+rise*2.35f);
        }

        private void StrikeSewing(float age,float dt)
        {
            bool fan = move==CuddlesAttack.Yarn;
            float begin = fan ? ThrowAt : SpinStart, end = fan ? ScatterAt : SpinEnd;
            if (!first && age>=begin)
            {
                first=true;
                pendingContacts |= 12;
                Stage02Audio.Active?.PlayCuddlesCue(fan ? CuddlesSound.Grip : CuddlesSound.RipLeft,origin);
            }
            if (!second && age>=(fan ? BounceAt : (SpinStart+SpinEnd)*.5f))
            {
                second=true;
                if (fan)
                {
                    for (int i=0;i<3;i++)
                        shots?.Effects?.PlayCuddlesContact(gameObject,Ball(i,BounceAt)-Vector3.up*BallSize,
                            lanes[i].normalized,.64f,false);
                }
                Stage02Audio.Active?.PlayCuddlesCue(fan ? CuddlesSound.Stomp : CuddlesSound.RipRight,
                    fan ? Ball(1,BounceAt) : origin);
                CameraFeedback?.Shake(.045f);
            }
            if (!finishSound && age>=end)
            {
                finishSound=true;
                Stage02Audio.Active?.PlayCuddlesCue(fan ? CuddlesSound.GripMiss : CuddlesSound.Grip,origin);
                if (!fan) pendingContacts |= 12;
            }

            if (sewingHit || age<begin || age-dt>end) return;
            float from = Mathf.Max(begin,age-dt), to = Mathf.Min(age,end);
            // Subdivide curved sweeps on slow frames. Only the balls and wooden
            // ends hurt, never their tails or a full chord across the safe centre.
            int steps = Mathf.Max(1,Mathf.CeilToInt((to-from)*90f));
            var player = Flat(target.transform.position);
            float hitRadius = (fan ? BallSize : ReelSize)+.22f;
            for (int i=0;i<(fan ? 3 : 2);i++)
            {
                Vector3 a = fan ? Ball(i,from) : Reel(i,from);
                for (int j=1;j<=steps;j++)
                {
                    float t = Mathf.Lerp(from,to,(float)j/steps);
                    var b = fan ? Ball(i,t) : Reel(i,t);
                    if (Mathf.Min(a.y,b.y) < baseY+1.79f &&
                        ArenaLine.DistanceSquaredToSegment(player,Flat(a),Flat(b)) <= hitRadius*hitRadius)
                    {
                        sewingHit=true;
                        Vector3 impulse = fan ? lanes[i].normalized : Vector3.Cross(Vector3.up,Direction(b-origin));
                        target.ApplyDamage(1f,impulse*2.8f,gameObject);
                        shots?.Effects?.PlayCuddlesContact(gameObject,b,impulse,.76f,true);
                        CameraFeedback?.Shake(.063f);
                        return;
                    }
                    a=b;
                }
            }
        }
    }
}
