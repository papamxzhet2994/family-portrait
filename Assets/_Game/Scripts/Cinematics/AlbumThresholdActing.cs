using FamilyPortrait.Characters;
using UnityEngine;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Cinematics
{
    // The shoulder in the foreground and the face in the reverse shot belong
    // to the playable Adam. Sample both from one clock, including on a seek.
    internal sealed class AlbumThresholdActing
    {
        readonly HeroRig hero;
        readonly Animator animator;
        readonly bool wasAnimating, wasPerforming;
        readonly MaterialPropertyBlock originalSkin=new();
        readonly float[] expressions;
        readonly AlbumRig actor;
        readonly int fear;

        internal AlbumThresholdActing(GameObject player)
        {
            hero=player.GetComponentInChildren<HeroRig>();
            animator=player.GetComponentInChildren<Animator>();
            wasPerforming=hero.enabled;
            wasAnimating=animator.enabled;
            // Start from the controller's relaxed stance even when jumping
            // straight here. Holding it also keeps the pose still on pause.
            if(wasAnimating)animator.Update(0);
            hero.enabled=false;
            animator.enabled=false;
            var skin=hero.Face;
            skin.GetPropertyBlock(originalSkin);
            fear=skin.sharedMesh.GetBlendShapeIndex("Fear");
            expressions=new float[skin.sharedMesh.blendShapeCount];
            for(int i=0;i<expressions.Length;i++)expressions[i]=skin.GetBlendShapeWeight(i);
            actor=new AlbumRig(player.transform);
        }

        internal void Release()
        {
            actor.Restore();
            var skin=hero.Face;
            skin.SetPropertyBlock(originalSkin);
            for(int i=0;i<expressions.Length;i++)skin.SetBlendShapeWeight(i,expressions[i]);
            animator.enabled=wasAnimating;
            hero.enabled=wasPerforming;
        }

        internal void Sample(float t,float call,AlbumGazeAtlas gaze)
        {
            actor.Restore();
            float F(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            float Hold(float a,float b,float c,float d)=>F(a,b)-F(c,d);
            float live=1-F(401.55f,403.84f);
            float brace=1-F(387.68f,389.23f);
            float peer=Hold(389.28f,390.93f,391.31f,391.98f);
            float pull=Hold(391.32f,391.96f,392.38f,394.77f);
            float listen=Hold(392.66f,394.38f,call+.09f,call+.48f);
            float jolt=Hold(call+.09f,call+.35f,call+.54f,call+1.23f);
            float recognise=Hold(call+.40f,call+1.28f,call+2.54f,call+3.99f);
            float decide=Hold(398.24f,399.58f,400.18f,401.31f);
            float inhale=Hold(387.85f,388.38f,388.52f,389.77f)
                +.62f*Hold(391.38f,391.94f,392.42f,393.82f)
                +Hold(call+.15f,call+.57f,call+1.06f,call+2.61f);
            float breath=live*(.5f+.5f*Mathf.Sin(2.94f*(t-387.23f)))*(1-listen)*(1-recognise);
            var front=actor.Front;
            var side=actor.Side;
            float stride=Step(t,live,brace,peer,pull,jolt,decide);
            float pitch=live*3+13*brace+6*peer-9*pull+4*listen-6*jolt+4*recognise+6*decide;
            actor.Bend(pitch-2*inhale-breath,17*brace-7*peer+11*pull-6*listen+9*jolt-4*recognise+5*stride,
                5*brace-4*pull-2*listen+3*jolt-2*recognise);
            float shrug=brace*.84f+.71f*pull+.64f*jolt+.44f*inhale+.18f*breath;
            Shoulder(actor.Right,side,shrug);
            Shoulder(actor.Left,-side,.77f*shrug);

            // The eyes catch the moving door before the chin follows. On the
            // call, search lower, at the height of a child, then look back in.
            float find=1-F(387.59f,388.52f);
            float search=Hold(389.27f,390.28f,390.72f,391.54f);
            float dip=Hold(call+.61f,call+1.87f,call+2.64f,call+3.64f);
            float check=Hold(call+.07f,call+.40f,call+.57f,call+1.54f);
            var direction=front+side*(.54f*find-.27f*search+.19f*pull+.23f*check-.11f*dip);
            var height=-.54f*find-.075f-.15f*search+.14f*pull+.16f*check-.23f*dip-.085f*decide;
            actor.Look(actor.Pupils+2*(direction+up*height),-7*brace+5*pull-6*listen+4*check-8*dip,live);
            float glance=Hold(call+.35f,call+.57f,call+1.21f,call+1.67f);
            float returnEyes=Hold(call+2.32f,call+2.58f,call+2.84f,call+3.55f);
            actor.Look(actor.Pupils+front+side*(.13f-.29f*glance)+up*(-.09f-.34f*glance),
                0,0,Mathf.Max(glance,returnEyes));
            actor.Face(t,.8f,0,call+.17f,live*.26f+.27f*pull+.42f*recognise,
                1-F(387.53f,387.99f)+Hold(call+2.13f,call+2.22f,call+2.26f,call+2.43f));
            float part=Hold(call+.21f,call+.76f,call+1.44f,call+2.10f);
            actor.SetMouth(5*brace+2*peer+3*pull+5*inhale+4*part);
            if(fear>=0)hero.Face.SetBlendShapeWeight(fear,live*4+16*pull+17*jolt+8*recognise);

            // The nearer hand comes off his ear last. It comes back up when
            // the room stretches, then stalls halfway through the gesture.
            float guard=Hold(391.37f,392.16f,392.48f,394.51f);
            float hesitate=Hold(391.82f,393.25f,397.41f,399.54f);
            Arm(actor.Right,side,1-F(387.89f,389.85f),guard,hesitate,jolt,stride,live);
            Arm(actor.Left,-side,1-F(387.33f,388.98f),.28f*guard,.14f*hesitate,.31f*jolt,-stride,live);
            actor.FinishPose(live>0?gaze:null);
        }

        void Shoulder(AlbumRig.Limb arm,Vector3 lateral,float lift)
        {
            var clavicle=arm.A.parent;
            actor.Keep(clavicle);
            clavicle.rotation=Quaternion.AngleAxis(9*lift,Cross(lateral,up))*clavicle.rotation;
        }

        void Arm(AlbumRig.Limb arm,Vector3 lateral,float ear,float guard,float hold,float startle,float swing,float live)
        {
            var front=actor.Front;
            var shoulder=arm.A.position;
            var rest=shoulder+front*(.081f-.086f*swing)+lateral*.10f+down*.493f;
            var wait=shoulder+front*.222f-lateral*.073f+down*.193f;
            var lifted=shoulder+front*.311f+lateral*.019f+down*.041f;
            var wrist=Lerp(Lerp(rest,wait,hold),lifted,guard)+up*.034f*startle;
            var temple=actor.Head.position+actor.Head.right*(arm==actor.Right?.148f:-.148f)
                +actor.Head.forward*.085f-actor.Head.up*.087f;
            wrist=Lerp(wrist,temple,ear)+(front*.139f+lateral*.069f)*Mathf.Sin(ear*Mathf.PI);
            float high=Mathf.Max(ear,Mathf.Max(guard,.73f*hold));
            var fingers=front*(.46f+.47f*guard)+up*(-.87f+1.92f*high)-lateral*.32f*hold;
            var guide=lateral*(.48f+.28f*ear)+front*(-.81f+1.34f*ear)+down*1.22f;
            arm.Hand(wrist,fingers,-lateral-front*.36f*guard,.14f+.20f*hold,live,true,elbowGuide:guide);
        }

        float Step(float t,float live,float brace,float peer,float pull,float jolt,float decide)
        {
            float F(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            const float distance=.255f;
            float right=F(399.49f,400.19f),left=F(400.38f,401.09f);
            float transfer=F(399.39f,400.99f);
            float weight=-(F(398.92f,399.57f)-F(399.76f,400.37f))
                +F(399.97f,400.45f)-F(400.72f,401.58f);
            float rock=-.027f*brace+.028f*peer-.049f*pull-.029f*jolt+.027f*decide;
            float dip=.006f*live+.048f*brace+.023f*pull+.016f*jolt+.024f*decide
                +.027f*(F(399.67f,400.13f)-F(400.35f,401.16f));
            var shift=actor.Front*(distance*(transfer-1)+rock)+actor.Side*(.058f*weight)+down*dip;
            actor.Keep(actor.Hips);
            actor.Hips.position+=shift;
            Plant(actor.RightLeg,right);
            Plant(actor.LeftLeg,left);
            return right-left;

            void Plant(AlbumRig.Limb leg,float u)
            {
                var foot=leg.End;
                actor.Keep(foot);
                var planted=foot.rotation;
                var target=foot.position-shift+actor.Front*(distance*(u-1));
                float lift=Mathf.Sin(Mathf.PI*u);
                leg.Solve(target+up*(lift*.065f),actor.Front,live);
                foot.rotation=Quaternion.AngleAxis(9*lift*(1-2*u),actor.Side)*planted;
            }
        }
    }
}
