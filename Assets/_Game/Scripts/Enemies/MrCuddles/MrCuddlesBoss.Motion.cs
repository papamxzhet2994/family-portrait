using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;

namespace FamilyPortrait.Enemies
{
    public sealed partial class MrCuddlesBoss
    {
        private FoeRig plush;
        private Vector3 hipRest;
        private float hurt, breathing;
        private int pendingContacts, pendingStepSounds, scuffCount, walkFoot;
        private float scuffDistance, walkDistance;

        private void Flinch(DamageHit _) => hurt = 1f;

        private void ResetContactEffects()
        {
            pendingContacts = pendingStepSounds = scuffCount = 0;
            scuffDistance = walkDistance = 0f;
        }

        private void AddHugScuffs(float distance)
        {
            scuffDistance += distance;
            int next = CuddlesTiming.ScuffCount(scuffDistance);
            if (next > scuffCount)
            {
                // A maximum of four actual foot plants, even if a single long frame
                // crosses several sample points. Stops against walls do not shed dust.
                for (int i = scuffCount; i < next; ++i)
                {
                    int foot = (i & 1) == 0 ? 1 : 2;
                    pendingContacts |= foot;
                    pendingStepSounds |= foot;
                }
                scuffCount = next;
            }
        }

        private void AddWalkStep(float distance)
        {
            walkDistance += Mathf.Max(0f,distance);
            if (walkDistance < .86f) return;
            walkDistance %= .86f;
            pendingStepSounds |= (walkFoot++ & 1) == 0 ? 1 : 2;
        }

        private void FlushContactEffects()
        {
            int contacts = pendingContacts, steps = pendingStepSounds;
            pendingContacts = pendingStepSounds = 0;
            if ((contacts | steps) == 0 || state is State.Off or State.Dying)
                return;
            for (int i = 0; i < 4; ++i)
            {
                if (((contacts | steps) & (1 << i)) == 0)
                    continue;
                bool cloth = i >= 2;
                string joint = cloth ? (i == 2 ? "HandL" : "HandR") : (i == 0 ? "FootL" : "FootR");
                Vector3 p = plush != null ? plush[joint].position :
                    transform.position + transform.right * ((i & 1) == 0 ? -.48f : .48f) +
                    (cloth ? transform.forward * .9f + Vector3.up : Vector3.zero);
                if (!cloth)
                    p.y = baseY + .05f;
                if ((contacts & (1 << i)) != 0)
                    shots?.Effects?.PlayCuddlesContact(gameObject,p,aim,cloth ? .64f : .54f,cloth);
                if ((steps & (1 << i)) != 0)
                    Stage02Audio.Active?.PlayCuddlesCue(i == 0 ? CuddlesSound.StepLeft : CuddlesSound.StepRight,p);
            }
        }

        // All impacts read the same slowed attack clock as the damage checks.
        private void PosePlush(float age, float phase, float dt)
        {
            breathing += dt*(1.9f+.25f*Phase);
            hurt = Mathf.MoveTowards(hurt,0,dt*6);
            bool walking = state is State.Ready or State.Rest;
            float walk = walking ? shuffleWeight : 0;
            float step = walk*Mathf.Sin(shufflePhase);
            float inhale = Mathf.Sin(breathing);
            float intro = state==State.Intro ? Beat(phase,.03f,.52f,1f) : 0;
            float roar = state==State.Transition ? Beat(phase,0,.37f,1) : 0;
            float faint = state==State.Dying ? Ease(.015f,.45f,age) : 0;
            float despair = state==State.Dying ? Beat(age,.03f,.38f,.79f) : 0;
            float snap = state==State.Dying ? Beat(age,.44f,.83f,1.15f) : 0;
            float rest = state==State.Rest ? 1-Ease(.02f,.56f,phase) : 0;
            float attack = state==State.Attack ? age : -1;
            float load = state==State.Warn ? Ease(0,.88f,phase) :
                state==State.Attack ? 1-Ease(0,move==CuddlesAttack.Hug ? .28f : .155f,age) : 0;
            float hug = move==CuddlesAttack.Hug ? load : 0;
            float squeeze = move==CuddlesAttack.Hug && attack >= 0f ?
                CuddlesTiming.Grip(attack,hugContactAt) : 0;
            float lunge = move==CuddlesAttack.Hug ? Beat(attack,.05f,.28f,.61f) : 0;
            float reach = move==CuddlesAttack.Hug ? Beat(attack,.02f,.19f,.43f)*(1f-squeeze) : 0;
            float coil = move==CuddlesAttack.Leap ? load : 0;
            float flight = move==CuddlesAttack.Leap ? Mathf.Clamp01(attack/CuddlesTiming.LeapImpact) : 0;
            float tuck = Beat(flight,.01f,.51f,1);
            float land = move==CuddlesAttack.Leap ? Beat(attack,.43f,CuddlesTiming.LeapImpact,.78f) : 0;
            if (state==State.Rest && move==CuddlesAttack.Leap) land=.28f*(1-Ease(0,.26f,age));
            float raise = move==CuddlesAttack.Stomp ? load : 0;
            float stamp = move==CuddlesAttack.Stomp ? Beat(attack,.10f,CuddlesTiming.StompImpact,.37f) : 0;
            float answer = move==CuddlesAttack.Stomp ? Beat(attack,.36f,CuddlesTiming.StompOuterImpact,.81f) : 0;
            float secondWind = move==CuddlesAttack.Stomp ? Beat(attack,.22f,.41f,.56f) : 0;
            float leftPull = move==CuddlesAttack.Stitch ? load : 0;
            float rightPull = move==CuddlesAttack.Stitch ? Beat(attack,FirstRip,.69f,SecondRip) : 0;
            float leftSnap = move==CuddlesAttack.Stitch ? Beat(attack,.03f,FirstRip,.53f) : 0;
            float rightSnap = move==CuddlesAttack.Stitch ? Beat(attack,.68f,SecondRip,1.24f) : 0;
            float clutch = move==CuddlesAttack.Button ? load : 0;
            float cast = move==CuddlesAttack.Button ? Beat(attack,.02f,CastAt,.67f) : 0;
            float strain = move==CuddlesAttack.Button ? Beat(attack,.65f,TugAt,1.68f) : 0;
            float catchDisc = move==CuddlesAttack.Button ? Beat(attack,1.62f,CaughtAt,ButtonEnd) : 0;
            float twist = leftPull-leftSnap-rightPull+rightSnap-clutch+cast-strain;
            float brace = cast+catchDisc;
            float scoop = move==CuddlesAttack.Yarn ? load : 0;
            float toss = move==CuddlesAttack.Yarn ? Beat(attack,.01f,ThrowAt,.65f) : 0;
            float spin = move==CuddlesAttack.Carousel ? Ease(.02f,SpinStart,attack)*(1-Ease(SpinEnd,CarouselEnd,attack)) : 0;
            float sway = spin*Mathf.Sin(2*Mathf.PI*Mathf.InverseLerp(SpinStart,SpinEnd,attack));
            float wind = move==CuddlesAttack.Carousel ? load : 0;
            twist += .87f*sway-.83f*wind;
            float aftershock = move == CuddlesAttack.Leap ? CuddlesTiming.Recoil(attack-CuddlesTiming.LeapImpact) :
                move == CuddlesAttack.Stomp ? CuddlesTiming.Recoil(attack-CuddlesTiming.StompImpact) +
                    CuddlesTiming.Recoil(attack-CuddlesTiming.StompOuterImpact) :
                move == CuddlesAttack.Stitch ? .75f*(CuddlesTiming.Recoil(attack-FirstRip)+CuddlesTiming.Recoil(attack-SecondRip)) :
                move == CuddlesAttack.Yarn ? CuddlesTiming.Recoil(attack-ThrowAt) :
                move == CuddlesAttack.Carousel ? CuddlesTiming.Recoil(attack-SpinEnd) :
                .65f*CuddlesTiming.Recoil(attack-(hugContactAt >= 0f ? hugContactAt : CuddlesTiming.HugEnd));
            float weight = land+stamp+answer+.64f*(leftSnap+rightSnap);
            float fold = 1.37f*coil + .96f*weight + .26f*hug + .37f*rest + 1.04f*faint+.70f*brace-.52f*strain;
            fold += 1.12f*scoop-.44f*toss+.58f*wind-.26f*spin;
            float drag = move==CuddlesAttack.Hug ? Beat(attack,.21f,.43f,.66f) :
                move==CuddlesAttack.Leap ? Beat(flight,.23f,.76f,1) : secondWind;
            float tilt = -18*raise+18*secondWind+9*stamp-8*answer-18*sway;
            float compress = Mathf.Max(land,Mathf.Max(stamp,answer));
            if (state is State.Warn or State.Transition ||
                state == State.Attack && move != CuddlesAttack.Leap)
            {
                // Start every grounded pose at its bind height before foot planting;
                // never let the previous correction accumulate into hovering.
                visual.localRotation = visualBind * Quaternion.Euler(8f*lunge,0,0);
                visual.localPosition = Vector3.zero;
            }
            plush.Turn("Hips",0f);
            plush["Hips"].localPosition = hipRest+new Vector3(.045f*step+.13f*(raise-secondWind),
                -.23f*fold+.026f*inhale-.045f*aftershock-.17f*compress,.075f*squeeze+.11f*reach-.13f*land);
            plush.Turn("Torso",19*fold+24*land+14*compress+18*despair-43*snap+17*squeeze+14*lunge-9*hug+8*reach+7*aftershock-14*roar-8*intro-5*hurt,
                8*step+9*raise-13*secondWind+24*twist,tilt+8*twist-4*step+5*inhale);
            plush.Turn("Head",4*inhale-18*coil+21*weight-24*roar-12*hurt+17*faint+22*despair-46*snap-16*compress+17*strain,
                -13*intro-7*step+11*drag,-13+6*inhale-9*drag-9*hurt);
            float flap = 24*weight-13*drag+14*hurt+27*aftershock+38*snap-19*despair+22*toss+25*sway;
            plush.Turn("EarL",flap+8*step,0,8*inhale+15*roar);
            plush.Turn("EarR",-flap-6*step,0,-12*inhale-19*roar);
            Limb(-1,"ArmL","ElbowL","HandL","LegL","KneeL","FootL");
            Limb(1,"ArmR","ElbowR","HandR","LegR","KneeR","FootR");
            plush.Settle(dt,Mathf.Clamp01(Mathf.Max(weight,squeeze)));
            // In deep folds the heel can be lower than the rotated bind-pose
            // sole. Sample both feet after smoothing, even on the first landing frame.
            if (flight<=0 || flight>=.999f)
            {
                float low = Mathf.Min(SoleHeight(plush["FootL"]),SoleHeight(plush["FootR"]));
                float toeRoll = .074f*land+.051f*Beat(age,.34f,.52f,.68f)*faint;
                visual.position += Vector3.up*Mathf.Clamp(baseY+toeRoll-low,-.19f,.58f);
            }
            ContactPose(age,phase);

            static float SoleHeight(Transform foot) => foot.position.y-.249f
                -.135f*Mathf.Abs(foot.forward.y)-.075f*Mathf.Abs(foot.right.y);

            void Limb(int side,string arm,string elbow,string hand,string thigh,string shin,string foot)
            {
                float lift = (side<0 ? raise : secondWind)+.31f*Mathf.Max(0f,side*sway);
                float high = side<0 ? secondWind+leftPull : raise+rightPull;
                float pull = side<0 ? leftSnap : rightSnap;
                float lag = Mathf.Sin(shufflePhase-.6f)*walk*side;
                float runningLeg = lunge * side * Mathf.Sin(attack * 22f);
                plush.Turn(arm,17*step*side-37*hug-82*squeeze-63*reach+28*coil-63*tuck-54*high-21*lift-22*weight-28*land-28*intro-71*pull-31*clutch-55*brace+27*strain-65*snap,
                    -side*(52*squeeze+17*drag+31*pull),side*(37*hug+26*reach+23*tuck+21*high+8*inhale+33*roar-11*rest-14*faint+54*snap+20*strain));
                plush.Turn(elbow,-10-14*roar-23*high+21*pull-25*drag-19*tuck-17*land+8*lag,side*(-16*squeeze+9*coil));
                plush.Turn(hand,14*lag+27*drag-23*weight-13*hug-18*faint-17*aftershock,side*(15*hug-24*squeeze));
                plush.Turn(thigh,-23*side*step-26*fold-92*lift-69*tuck-29*compress-35*faint-12*squeeze-30*runningLeg,0,side*(7*coil+10*tuck));
                plush.Turn(shin,35*fold+56*lift+77*tuck+57*compress+66*faint+20*Mathf.Max(0,side*step)+26*Mathf.Max(0,runningLeg));
                plush.Turn(foot,-12*fold+26*lift-24*compress-28*faint-9*tuck);
            }
        }
    }
}
