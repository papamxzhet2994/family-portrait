using FamilyPortrait.Enemies;
using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;
using Encounter = FamilyPortrait.Childhood.Stage04BossEncounter;

namespace FamilyPortrait.Childhood
{
    internal sealed class UninvitedSkin : Stage04BossRig
    {
        private readonly FoeRig rig;
        private readonly Vector3 hips;
        internal int LeadingSide { get; set; } = 1;
        internal Transform Wrist(int side) => rig[side<0 ? "HandL" : "HandR"];
        internal Vector3 Collar => rig["Torso"].position+rig.Root.parent.forward*.21f+Vector3.up*.39f;
        internal Vector3 BackHand => rig["Grasp"].position;

        internal UninvitedSkin(Transform root)
        {
            rig = new FoeRig(root);
            hips = rig["Hips"].localPosition;
        }

        internal override void Pose(float time,int phase,int attack,float action,float stride,float hurt,float death)
        {
            const float contact = Stage04BossEncounter.PrimaryImpactProgress;
            float breath = Mathf.Sin(time*(2.55f+phase*.47f));
            float step = Mathf.Sin(FootPhase(time*4))*stride;
            float intro = attack==-2 ? Beat(action,.01f,.56f,1) : 0;
            bool knocks=attack==Stage04BossEncounter.Knocks;
            bool chain=attack==Stage04BossEncounter.DoorChain;
            bool ordinary=attack is 0 or 3;
            float load = ordinary ? Beat(action,0,.49f,contact) : 0;
            float hit = ordinary ? Beat(action,.51f,contact,.97f) : 0;
            float back = ordinary ? Beat(action,contact,.81f,1) : 0;
            float windKnock=0, hammer=0, bias=0;
            if (knocks)
            {
                for (int j=0;j<3;j++)
                {
                    float delay=action*Stage04BossEncounter.KnockDuration-
                        Stage04BossEncounter.KnockWait-j*Stage04BossEncounter.KnockGap;
                    float cock=Beat(delay,-.61f,-.21f,-.02f);
                    float strike=Beat(delay,-.17f,.015f,.33f);
                    windKnock+=cock;
                    hammer+=strike;
                    bias+=(j==1 ? -1 : 1)*(cock-strike);
                }
            }
            float castTime=action*Stage04BossEncounter.ChainDuration;
            float cast=chain ? Ease(.06f,.64f,castTime)*(1-Ease(1.84f,2.38f,castTime)) : 0;
            float draw=cast*(2*Ease(Stage04BossEncounter.SweepStart,Stage04BossEncounter.SweepEnd,castTime)-1);
            float recoil=chain ? Beat(castTime,1.76f,1.98f,2.34f) : 0;
            float rush = attack==0 ? Beat(action,.51f,.69f,1) : 0;
            float grabTime=action*Encounter.GrabDuration;
            float returnHit = 0, ring = 0, split = 0, spread = 0, flurry = 0;
            if (attack==Encounter.SleeveGrab)
            {
                load=Beat(grabTime,.03f,.52f,Encounter.GripStart+.07f);
                hit=Beat(grabTime,Encounter.GripStart,.99f,1.32f);
                returnHit=Beat(grabTime,1.09f,Encounter.GripEnd,Encounter.GrabDuration);
            }
            if (attack==Encounter.Procession)
            {
                float procession=action*Encounter.ProcessionDuration;
                ring=Ease(.06f,.64f,procession)*(1-Ease(1.47f,Encounter.ProcessionDuration,procession));
                flurry=ring*Mathf.Sin((procession-Encounter.FirstHand)*Mathf.PI/Encounter.HandInterval);
            }
            if (attack==Encounter.Clap)
            {
                float clapTime=action*Encounter.ClapDuration;
                spread=Ease(.12f,Encounter.ClapStart,clapTime)*(1-Ease(Encounter.ClapStart,Encounter.ClapAt,clapTime));
                split=Beat(clapTime,Encounter.ClapStart,Encounter.ClapAt,Encounter.ClapDuration);
            }
            float tear = attack==3 ? hit : 0;
            float rip = attack==0 && phase>0 ? Beat(action,.783f,.89f,1) : 0;
            float kneel = Ease(.02f,.49f,death);
            float struggle=Beat(death,.13f,.64f,.96f);
            float wrench=Beat(death,.50f,.85f,1.15f);
            float fall = Ease(.67f,1f,death);
            float soften = Mathf.Sin(30*death)*Beat(death,.68f,.84f,1);
            float shift = attack==1 ? LeadingSide*(load-hit+returnHit) : .77f*bias+1.24f*draw*LeadingSide;
            float rear = (attack==3 ? load : intro*.55f)+windKnock+struggle+ring+.34f*flurry;
            float fold = 15*load+29*rush+21*split+9*back+29*kneel+18*fall-44*wrench+
                33*hammer-19*windKnock+19*recoil+6*cast+21*hit-24*returnHit-17*spread;
            rig.Root.localPosition = new Vector3(.075f*step-.11f*shift+.29f*fall,
                -.08f*load-.07f*split-.51f*kneel-.23f*fall+.03f*soften,.17f*rush+.14f*hammer);
            rig["Hips"].localPosition = hips+new Vector3(.077f*step,.026f*breath,0);
            rig.Turn("Hips",7*kneel,6*step,-5*step-21*fall);
            rig.Turn("Torso",fold+24*rip-15*ring-11*hurt-7*intro,29*shift+9*step-19*tear,
                7*step+9*shift-16*fall+4*soften);
            rig.Turn("Head",-9-12*rush+9*hit-24*ring+11*rip-15*hurt+27*kneel-
                27*wrench+16*hammer,-22*shift+12*intro+8*breath,10*breath+6*phase+16*back-27*struggle);
            // The smaller face flinches away from the swing. The back hand opens
            // before the detached hands appear, then recoils on their release.
            rig.Turn("Witness",6*breath-26*intro-24*tear+14*back-9*phase-30*hammer+34*wrench,
                22*shift-18*ring-42*struggle,-21*hurt+24*struggle);
            rig.Turn("Rear",-33*rear+47*tear-14*load+15*fall+62*hammer+51*wrench,19*breath-26*split,15*step-23*ring+31*cast);
            rig.Turn("Grasp",17*breath+52*rear-39*tear+24*back-49*hammer,21*intro+22*cast,11*step-18*phase+43*struggle);
            Limb(-1,"ArmL","ElbowL","HandL","LegL","KneeL","FootL");
            Limb(1,"ArmR","ElbowR","HandR","LegR","KneeR","FootR");
            rig.Settle(Time.deltaTime,Mathf.Max(hammer,Mathf.Max(hit,Mathf.Max(returnHit,split))));
            if (death==0) rig.Plant(rig.Root.parent.position.y);

            void Limb(int side,string arm,string elbow,string hand,string leg,string knee,string foot)
            {
                bool first = side==LeadingSide;
                float cock = attack==1 ? first ? load+returnHit : 0 : load*.46f;
                float swing = attack==1 ? first ? hit : 0 : split;
                float open = ring+.19f*flurry*side+intro*.62f+1.86f*spread+.62f*rip+.85f*tear+1.3f*wrench;
                float keyArm=first ? cast : .29f*cast;
                float knockArm=Mathf.Lerp(hammer,windKnock,.5f+.5f*side*bias);
                float strideUp = Mathf.Max(0,side*step);
                rig.Turn(arm,17*side*step+39*cock-84*swing-44*rush-31*open+16*kneel-
                    78*keyArm-103*knockArm-65*struggle-32*tear,
                    side*(22*cock-29*swing+11*open+37*draw-32*struggle),side*(23*cock-11*swing+
                    38*open-17*kneel+27*keyArm+22*windKnock));
                rig.Turn(elbow,-37*cock-28*rush-13*intro-14*tear-12*strideUp-57*windKnock-66*struggle-27*recoil,side*(-16*swing+9*ring));
                rig.Turn(hand,17*cock-31*swing+21*back+9*breath-27*kneel,side*(15*open-16*tear));
                rig.Turn(leg,-22*side*step-18*load-35*kneel-11*rush-23*hammer-17*recoil,0,side*(6*load+8*fall+11*cast));
                rig.Turn(knee,29*strideUp+28*load+61*kneel+17*rush+35*hammer+29*recoil);
                rig.Turn(foot,-12*strideUp-14*load-26*kneel);
            }
        }
    }
}
