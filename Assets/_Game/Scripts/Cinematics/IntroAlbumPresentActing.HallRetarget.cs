using System.Linq;
using UnityEngine;
namespace FamilyPortrait.Cinematics
{
    internal sealed partial class IntroAlbumPresentActing
    {
        readonly Quaternion hallLeftFootFrame,hallRightFootFrame;
        readonly AnimationClip hallMotion;
        readonly Transform hallGuestModel,hallMotionRoot,hallGripMiddle,hallGripRing;
        readonly Transform[] hallMotionJoints;
        readonly Quaternion[] hallSettlePose,hallLastStep;
        const float HallWalkDuration=3.43f;
        // Paired yaw and roll samples exported with SonyaHallwayMotion at 30 Hz.
        static readonly float[] HallBagAngles=
        {
            0.00000f,0.00000f, -0.02946f,-0.03907f, -0.11091f,-0.14282f, -0.23397f,-0.29107f,
            -0.38824f,-0.46362f, -0.56335f,-0.64029f, -0.74891f,-0.80090f, -0.93452f,-0.92525f,
            -1.10982f,-0.99316f, -1.26440f,-0.97722f, -1.38788f,-0.84180f, -1.46987f,-0.59803f,
            -1.50000f,-0.26145f, -1.45091f,0.15238f, -1.31118f,0.62790f, -1.09572f,1.14957f,
            -0.81948f,1.70182f, -0.49741f,2.26910f, -0.14443f,2.83586f, 0.22452f,3.38654f,
            0.59448f,3.90560f, 0.95053f,4.37747f, 1.27773f,4.78660f, 1.56113f,5.11745f,
            1.78580f,5.35445f, 1.93679f,5.48204f, 1.99918f,5.47953f, 1.97590f,5.30977f,
            1.89325f,4.98437f, 1.75830f,4.52282f, 1.57781f,3.94461f, 1.35854f,3.26923f,
            1.10725f,2.51619f, 0.83071f,1.70498f, 0.53568f,0.85509f, 0.22892f,-0.01399f,
            -0.08281f,-0.88275f, -0.39274f,-1.73170f, -0.69412f,-2.54135f, -0.98018f,-3.29220f,
            -1.24416f,-3.96476f, -1.47930f,-4.53953f, -1.67884f,-4.99702f, -1.83601f,-5.31774f,
            -1.94405f,-5.48218f, -1.99620f,-5.47283f, -1.98634f,-5.29514f, -1.91602f,-4.96772f,
            -1.79193f,-4.50915f, -1.62082f,-3.93803f, -1.40945f,-3.27296f, -1.16459f,-2.53253f,
            -0.89300f,-1.73534f, -0.60143f,-0.89998f, -0.29666f,-0.04505f, 0.01456f,0.81085f,
            0.32547f,1.64913f, 0.62929f,2.45120f, 0.91928f,3.19846f, 1.18867f,3.87232f,
            1.43069f,4.45417f, 1.63859f,4.92542f, 1.80560f,5.26749f, 1.92496f,5.46177f,
            1.98991f,5.48990f, 1.99388f,5.34743f, 1.93623f,5.05116f, 1.82332f,4.61968f,
            1.66191f,4.07158f, 1.45877f,3.42546f, 1.22065f,2.69992f, 0.95432f,1.91356f,
            0.66655f,1.08496f, 0.36408f,0.23272f, 0.05370f,-0.62456f, -0.25786f,-1.46828f,
            -0.56381f,-2.27986f, -0.85740f,-3.04069f, -1.13187f,-3.73219f, -1.38045f,-4.33574f,
            -1.59639f,-4.83277f, -1.77292f,-5.20467f, -1.90328f,-5.43285f, -1.98070f,-5.49714f,
            -1.99923f,-5.26596f, -1.97689f,-4.72024f, -1.92619f,-3.93888f, -1.85050f,-3.00083f,
            -1.75320f,-1.98501f, -1.63768f,-0.97033f, -1.50731f,-0.03573f, -1.36548f,0.73986f,
            -1.21557f,1.27754f, -1.06095f,1.49836f, -0.90501f,1.46440f, -0.75114f,1.35436f,
            -0.60270f,1.18799f, -0.46309f,0.98379f, -0.33567f,0.76026f, -0.22385f,0.53589f,
            -0.13099f,0.32918f, -0.06047f,0.15864f, -0.01568f,0.04274f, 0.00000f,0.00000f,
        };


        static Transform AlignHallGuest(Transform guest,Transform parent)
        {
            var motion=new GameObject("Motion").transform;
            motion.SetParent(parent,false);guest.SetParent(motion,false);
            var all=guest.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name)=>all.Single(t=>t.name==name);
            Vector3 toe=motion.InverseTransformDirection(Bone("LeftToeBase").position-Bone("LeftFoot").position+Bone("RightToeBase").position-Bone("RightFoot").position);
            toe.y=0f;
            guest.localRotation=Quaternion.AngleAxis(Vector3.SignedAngle(toe,Vector3.forward,Vector3.up),Vector3.up)*guest.localRotation;
            return motion;
        }
        static Quaternion NeutralHallFoot(AlbumRig actor,AlbumRig.Limb leg)
            =>Quaternion.Inverse(Quaternion.LookRotation(actor.Front,Vector3.up))*leg.End.rotation;

        void SampleFullHallMotion(float localTime)
        {
            Guest.Keep(Guest.Root);Guest.Root.SetPositionAndRotation(new Vector3(6.34f,0f,.113f),Quaternion.Euler(0,100f,0));
            foreach(var bone in hallMotionJoints)Guest.Keep(bone);
            hallMotion.SampleAnimation(hallGuestModel.gameObject,Mathf.Clamp(localTime,0f,HallWalkDuration));
            // The authored clip carries the palm roll in the wrist alone. Keep
            // the sampled elbow and wrist marks and align the forearm hinge.
            SettleArm(Guest.Left);
            SettleArm(Guest.Right);

            void SettleArm(AlbumRig.Limb arm)
            {
                var axis=arm==Guest.Right ? Vector3.down+Guest.Front*.08f : arm.Knuckles-arm.End.position;
                arm.Hand(arm.End.position,axis,arm==Guest.Right?-Guest.Side:Guest.Side,
                    elbowGuide:(arm.B.position-arm.A.position).normalized);
            }
        }
        // Blend the exact authored stopping pose into the original conversational
        // blocking, in world joint rotations so translating the motion root cannot
        // double-apply the travelled distance. The feet finish at the same marks.
        void SettleHallMotion(float age)
        {
            float w=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(age/.38f));
            if(w>=1f)return;
            Vector3 motionPosition=Guest.Root.position,rootPosition=hallMotionRoot.position;
            Quaternion motionRotation=Guest.Root.rotation;
            for(int i=0;i<hallMotionJoints.Length;i++)hallSettlePose[i]=hallMotionJoints[i].rotation;
            SampleFullHallMotion(HallWalkDuration);
            Vector3 sourceRoot=hallMotionRoot.position;
            // Capture source world orientations before restoring the conversation root.
            for(int i=0;i<hallMotionJoints.Length;i++)hallLastStep[i]=hallMotionJoints[i].rotation;
            Guest.Root.SetPositionAndRotation(motionPosition,motionRotation);
            hallMotionRoot.position=Vector3.Lerp(sourceRoot,rootPosition,w);
            for(int i=0;i<hallMotionJoints.Length;i++)
                hallMotionJoints[i].rotation=Quaternion.Slerp(hallLastStep[i],hallSettlePose[i],w);
        }
        // The pelvis travels between support feet. Keep the embrace independent
        // of the turn to leave, even though the pose clock spans both actions.
        Vector3 HallPelvis(float hug,float check)
        {
            float travel=F(246.94f,248.92f);
            float loadRight=Pulse(233.61f,233.94f,234.17f,234.63f)+Pulse(236.05f,236.34f,236.58f,236.99f)
                +Pulse(240.94f,241.26f,241.57f,241.99f)+Pulse(245.87f,246.22f,246.45f,246.91f)
                +Pulse(246.84f,247.09f,247.21f,247.55f);
            float loadLeft=Pulse(241.63f,241.98f,242.29f,242.68f)+Pulse(245.18f,245.49f,245.74f,246.09f);
            float plant=Pulse(247.23f,247.67f,248.01f,248.3f);
            float pass=F(248.02f,248.51f);
            return new Vector3(8.27f+.33f*hug-.075f*check-.81f*travel,
                AlbumHallWalk.NeutralPelvis-.013f*check-.015f*(loadRight+loadLeft)-.035f*plant-.031f*pass-.007f*hug,
                .113f-.04f*hug-.032f*loadRight+.031f*loadLeft-.028f*plant+.042f*pass);
        }

        void PlaceHallFeet(float check)
        {
            // Pivot on the right foot at the call. Step in and out of the hug
            // in reverse order. On exit the left shoe ends on the near track.
            float open=Pulse(233.88f,234.47f,236.27f,236.89f);
            float near=Pulse(241.13f,241.79f,245.98f,246.62f);
            float far=Pulse(241.82f,242.49f,245.31f,245.95f);
            float turn=F(246.81f,247.43f);
            float step=F(247.45f,248.11f);
            float stride=F(248.13f,248.78f);
            static float Lift(float phase)=>4*phase*(1-phase);
            var left=new Vector3(8.275f-.194f*open+.24f*near-.224f*turn-.778f*stride,
                AlbumHallWalk.FlatAnkle+.046f*(Lift(open)+Lift(near)+Lift(turn)+Lift(stride)),
                .237f-.035f*open-.185f*turn+.043f*Lift(turn));
            var right=new Vector3(8.275f+.365f*far-.538f*step+.086f*Lift(step),
                AlbumHallWalk.FlatAnkle+.054f*(Lift(far)+Lift(step)),
                .022f+.22f*step+.066f*Lift(step));
            AlbumHallWalk.Foot(Guest,Guest.LeftLeg,left,7*Lift(stride),100-88*open-134*turn-44*stride,hallLeftFootFrame);
            AlbumHallWalk.Foot(Guest,Guest.RightLeg,right,6*Lift(step),100-32*check-54*turn-125*step,hallRightFootFrame);
        }

        void PlaceHallBag(float localTime)
        {
            int last=HallBagAngles.Length/2-1;
            float frame=Mathf.Clamp01(localTime/HallWalkDuration)*last;
            int a=Mathf.FloorToInt(frame),b=Mathf.Min(a+1,last);float blend=frame-a;
            float yaw=Mathf.Lerp(HallBagAngles[a*2],HallBagAngles[b*2],blend);
            float roll=Mathf.Lerp(HallBagAngles[a*2+1],HallBagAngles[b*2+1],blend)
                +6*Pulse(233.82f,234.38f,234.53f,235.53f)-5*Pulse(236.24f,236.74f,236.88f,237.8f)
                +9*Pulse(247.13f,247.75f,247.87f,248.41f)-5*F(248.18f,248.72f);
            Quaternion rotation=Quaternion.LookRotation(Guest.Side)*Quaternion.Euler(0,yaw,roll);
            Vector3 grip=(hallGripMiddle.position+hallGripRing.position)*.5f-rotation*Vector3.forward*.029f;
            Bag.SetPositionAndRotation(grip-rotation*(Vector3.up*.232f),rotation);
            Guest.Right.Digits.CarryBag(grip,-Bag.right,-Bag.forward);
        }
    }
}
