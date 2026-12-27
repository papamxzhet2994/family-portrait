using FamilyPortrait.Enemies;
using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;

namespace FamilyPortrait.Childhood
{
    internal sealed class UninvitedSkin : Stage04BossRig
    {
        private readonly FoeRig rig;
        private readonly Vector3 hips;
        internal int LeadingSide { get; set; } = 1;
        internal Transform Wrist(int side) => rig[side<0 ? "HandL" : "HandR"];

        internal UninvitedSkin(Transform root)
        {
            rig = new FoeRig(root,"Hips");
            hips = rig["Hips"].localPosition;
        }

        internal override void Pose(float time,int phase,int attack,float action,float stride,float hurt,float death)
        {
            const float contact = Stage04BossEncounter.PrimaryImpactProgress;
            float breath = Mathf.Sin(time*(2.55f+phase*.47f));
            float step = Mathf.Sin(FootPhase(time*4))*stride;
            float intro = attack==-2 ? Beat(action,.01f,.56f,1) : 0;
            float load = attack>=0 ? Beat(action,0,.49f,contact) : 0;
            float hit = Beat(action,.51f,contact,attack is 1 or 4 ? .78f : .97f);
            float back = Beat(action,contact,.81f,1);
            float rush = attack==0 ? Beat(action,.51f,.69f,1) : 0;
            float wind = attack==1 ? Beat(action,.60f,.823f,.89f) : 0;
            float returnHit = attack==1 ? Beat(action,.81f,.89f,1) : 0;
            float ring = attack==2 ? hit : 0;
            float tear = attack==3 ? hit : 0;
            float split = attack==4 ? hit : 0;
            float rip = attack==0 && phase>0 ? Beat(action,.783f,.89f,1) : 0;
            float voice = attack==4 ? Beat(action,.813f,.89f,1) : 0;
            float kneel = Ease(.02f,.49f,death);
            float fall = Ease(.36f,.91f,death);
            float soften = Mathf.Sin(30*death)*Beat(death,.68f,.84f,1);
            float shift = attack==1 ? LeadingSide*(load-hit-wind+returnHit) : 0;
            float rear = attack==3 ? load : intro*.55f;
            float fold = 15*load+23*rush+16*split+9*back+28*kneel+23*fall;
            rig.Root.localPosition = new Vector3(.075f*step-.11f*shift+.43f*fall,
                -.08f*load-.07f*split-.51f*kneel-.34f*fall+.03f*soften,.17f*rush);
            rig["Hips"].localPosition = hips+new Vector3(.077f*step,.026f*breath,0);
            rig.Turn("Hips",7*kneel,6*step,-5*step-21*fall);
            rig.Turn("Torso",fold-31*rip-15*ring-13*voice-11*hurt-7*intro,29*shift+9*step-19*tear,
                7*step+9*shift-16*fall+4*soften);
            rig.Turn("Head",-9-12*rush+9*hit-24*ring-19*voice-27*rip-15*hurt+27*kneel,
                -19*shift+12*intro+8*breath,10*breath+6*phase+16*back);
            // The smaller face flinches away from the swing. The back hand opens
            // before the detached hands appear, then recoils on their release.
            rig.Turn("Witness",6*breath-26*intro-24*tear+14*back-9*phase,22*shift-18*ring,-21*hurt);
            rig.Turn("Rear",-21*rear+37*tear-14*load+15*fall,19*breath-26*split,15*step-23*ring);
            rig.Turn("Grasp",17*breath+46*rear-33*tear+24*back,21*intro,11*step-18*phase);
            Limb(-1,"ArmL","ElbowL","HandL","LegL","KneeL","FootL");
            Limb(1,"ArmR","ElbowR","HandR","LegR","KneeR","FootR");
            rig.Settle(Time.deltaTime,Mathf.Max(hit,Mathf.Max(returnHit,voice)));
            if (death==0) rig.Plant(rig.Root.parent.position.y);

            void Limb(int side,string arm,string elbow,string hand,string leg,string knee,string foot)
            {
                bool first = side==LeadingSide;
                float cock = attack==1 ? first ? load : wind : load*.46f;
                float swing = attack==1 ? first ? hit : returnHit : split;
                float open = ring+intro*.62f+voice*.8f+1.6f*rip;
                float strideUp = Mathf.Max(0,side*step);
                rig.Turn(arm,17*side*step+39*cock-72*swing-31*rush-24*open+16*kneel,
                    side*(22*cock-29*swing+11*open),side*(23*cock-11*swing+31*open-17*kneel));
                rig.Turn(elbow,-37*cock-28*rush-13*intro-14*tear-12*strideUp,side*(-16*swing+9*ring));
                rig.Turn(hand,17*cock-31*swing+21*back+9*breath-27*kneel,side*(15*open-16*tear));
                rig.Turn(leg,-22*side*step-18*load-35*kneel-11*rush,0,side*(6*load+8*fall));
                rig.Turn(knee,29*strideUp+28*load+61*kneel+17*rush);
                rig.Turn(foot,-12*strideUp-14*load-26*kneel);
            }
        }
    }
}
