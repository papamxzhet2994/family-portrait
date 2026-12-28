using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;

namespace FamilyPortrait.Enemies
{
    public sealed partial class MrCuddlesBoss
    {
        private readonly Quaternion[] lastPose = new Quaternion[6];
        private static readonly string[] Sleeve = { "ArmL","ArmR","ElbowL","ElbowR","HandL","HandR" };
        private Vector3 lastButton, releaseButton;
        private Quaternion lastSeat, releaseSeat;

        private void SaveLastPose()
        {
            if (plush==null) return;
            for (int i=0;i<Sleeve.Length;i++) lastPose[i]=plush[Sleeve[i]].localRotation;
            releaseButton = lastSeat.Equals(default(Quaternion)) ? ButtonSocket : lastButton;
            releaseSeat = lastSeat.Equals(default(Quaternion)) ? plush["Torso"].rotation : lastSeat;
        }

        // Second pass over the smoothed pose. Keep the elbow outside the chest and
        // solve the actual two segment lengths without scaling the forearm.
        private void PlacePaw(int side,Vector3 targetPoint,float weight,Vector3 bend)
        {
            if (weight<=0) return;
            Transform shoulder = plush[side<0?"ArmL":"ArmR"];
            Transform elbow = plush[side<0?"ElbowL":"ElbowR"];
            Transform hand = plush[side<0?"HandL":"HandR"];
            Vector3 a = shoulder.position;
            float upper = Vector3.Distance(elbow.position,a), lower = Vector3.Distance(hand.position,elbow.position);
            Vector3 toward = Vector3.Lerp(hand.position,targetPoint,weight)-a;
            float distance = Mathf.Clamp(toward.magnitude,Mathf.Abs(upper-lower)+.005f,upper+lower-.008f);
            Vector3 axis = toward.normalized;
            Vector3 pole = Vector3.ProjectOnPlane(bend,axis).normalized;
            if (pole.sqrMagnitude<.01f || axis.sqrMagnitude<.01f) return;
            float length = (upper*upper-lower*lower+distance*distance)/(2f*distance);
            float height = Mathf.Sqrt(Mathf.Max(0,upper*upper-length*length));
            Vector3 joint = axis*length+pole*height;
            Quaternion lift = Quaternion.FromToRotation(elbow.position-a,joint);
            shoulder.rotation = Quaternion.Slerp(Quaternion.identity,lift,weight)*shoulder.rotation;
            Quaternion reach = Quaternion.FromToRotation(hand.position-elbow.position,a+axis*distance-elbow.position);
            elbow.rotation = Quaternion.Slerp(Quaternion.identity,reach,weight)*elbow.rotation;
        }

        private void ContactPose(float age,float phase)
        {
            Vector3 front = transform.forward, right = transform.right, up = Vector3.up;
            var chest = ButtonSocket;
            for (int s=-1; s<=1; s+=2)
            {
                var outwards = right*s;
                var pole = outwards-up*.65f-front*.27f;
                if (state==State.Dying)
                {
                    float close = Beat(age,.055f,.32f,.71f);
                    PlacePaw(s,chest+outwards*.135f+up*(s*.14f),close,pole);
                    continue;
                }
                if (state is not (State.Warn or State.Attack)) continue;
                float t = state==State.Warn ? (phase-1f)*(until-since) : age;
                switch(move)
                {
                    case CuddlesAttack.Hug:
                        float reach = Beat(t,-.12f,.17f,.71f);
                        float shut = CuddlesTiming.Grip(t,hugContactAt);
                        var around = transform.position+front*(1.04f+.13f*shut)+up*(1.21f-.21f*shut)+
                            outwards*Mathf.Lerp(1.05f,.09f,shut);
                        PlacePaw(s,around,Mathf.Max(reach,shut),pole);
                        break;
                    case CuddlesAttack.Leap:
                        float plant = Beat(t,.38f,CuddlesTiming.LeapImpact,.78f);
                        PlacePaw(s,transform.position+front*.85f+up*.22f+outwards*.59f,plant,outwards-front);
                        break;
                    case CuddlesAttack.Yarn:
                        float lift = Ease(-.03f,ThrowAt+.08f,t);
                        var cradle = origin+front*(.59f+.52f*lift)+outwards*(.44f+.52f*lift)+up*(.73f+1.12f*lift);
                        PlacePaw(s,cradle,Ease(-.33f,-.05f,t)*(1-Ease(.34f,.78f,t)),pole);
                        break;
                    case CuddlesAttack.Carousel:
                        float rise = Ease(-.09f,SpinStart,t)*(1-Ease(SpinEnd,SpinEnd+.35f,t));
                        float a = Mathf.InverseLerp(SpinStart,SpinEnd,t)*Mathf.PI*2;
                        var overhead = origin+up*(2.78f-.24f*s*Mathf.Cos(a))+
                            outwards*(.56f+.38f*Mathf.Cos(a))+front*(.32f-.65f*s*Mathf.Sin(a));
                        var low = origin+up*1.03f+front*.93f+outwards*.53f;
                        PlacePaw(s,Vector3.Lerp(low,overhead,rise),
                            Ease(-.39f,-.06f,t)*(1-Ease(SpinEnd+.18f,CarouselEnd,t)),outwards-front*.6f);
                        break;
                    case CuddlesAttack.Stitch:
                        float rip = t-(s<0?FirstRip:SecondRip);
                        var thrust = transform.position + outwards*.86f + front*1.04f + up*(1.25f-.58f*Ease(-.01f,.22f,rip));
                        PlacePaw(s,thrust,Beat(rip,-.15f,.03f,.35f),pole);
                        break;
                    case CuddlesAttack.Button:
                        float draw = Beat(t,-.39f,-.17f,.13f);
                        float cast = Beat(t,-.13f,.19f,.55f);
                        float pull = Beat(t,.78f,TugAt,1.56f);
                        float grab = Beat(t,1.61f,CaughtAt+.06f,ButtonEnd);
                        var catchPoint = transform.position+up*1.07f+front*.97f+outwards*.26f;
                        PlacePaw(s,chest+outwards*.18f,draw,pole);
                        if (s>0) PlacePaw(s,catchPoint+up*.16f,cast,pole);
                        else PlacePaw(s,chest+outwards*.57f+up*.53f,pull,pole);
                        PlacePaw(s,catchPoint,grab,pole);
                        break;
                }
            }
            if (state==State.Dying && age<.19f)
                for (int i=0;i<Sleeve.Length;i++)
                {
                    Transform joint=plush[Sleeve[i]];
                    joint.localRotation=Quaternion.Slerp(lastPose[i],joint.localRotation,Ease(0,.19f,age));
                }
        }
    }
}
