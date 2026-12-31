using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    // One sampling pass per frame. Timeline can still be scrubbed in either direction.
    internal sealed partial class AlbumRig
    {
        internal readonly Transform Root, Hips, Chest, Head, Eyes;
        internal readonly Limb Left, Right, LeftLeg, RightLeg;
        readonly Transform leftEye, rightEye, neck;
        readonly Quaternion leftEyeRest,rightEyeRest;
        readonly Quaternion neckRest, headRest;

        // Rest rotations come from the skin, even if Timeline is already posing the actor.
        Quaternion Rest(Transform bone)
        {
            foreach(var renderer in Root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bones=renderer.bones;
                int a=System.Array.IndexOf(bones,bone.parent), b=System.Array.IndexOf(bones,bone);
                if(a<0 || b<0)continue;
                var bind=renderer.sharedMesh.bindposes;
                return (bind[a]*bind[b].inverse).rotation;
            }
            return bone.localRotation;
        }
        readonly List<(Transform joint, Vector3 position, Quaternion rotation)> saved = new();
        readonly HashSet<Transform> changed = new();
        readonly List<(SkinnedMeshRenderer mesh, int mouth, int blink, int brow, int lip, int round, int[] visemes, AdamEyelids eyelids)> faces = new();
        internal Vector3 Eye => Eyes ? Eyes.position : (leftEye.position + rightEye.position) * .5f;
        // Adam's camera mount is above the pupils on the current portrait mesh.
        internal Vector3 Pupils => Eyes ? Eyes.TransformPoint(0,-.048f,-.003f) : Eye;
        internal Vector3 Front => Vector3.ProjectOnPlane(Root.forward, Vector3.up).normalized;
        internal Vector3 Side => Vector3.Cross(Vector3.up, Front);
        internal Vector3 Shoulder => (Left.A.position + Right.A.position) * .5f;

        internal AlbumRig(Transform root)
        {
            var bones=root.GetComponentsInChildren<Transform>(true);
            Transform Find(string n)=>bones.FirstOrDefault(b=>b.name==n);
            Root=Find("Motion") ?? root;
            Hips=Find("Hips") ?? Find("Pelvis");
            Chest=Find("Spine2") ?? Find("Chest");
            Head=Find("Head");
            neck=Head.parent;
            neckRest=Rest(neck);
            headRest=Rest(Head);
            Eyes=Find("Eyes Mount");
            leftEye=Find("LeftEye");
            rightEye=Find("RightEye");
            if(leftEye && rightEye)
            {
                leftEyeRest=leftEye.localRotation;
                rightEyeRest=rightEye.localRotation;
            }
            Left=new Limb(this,Find("LeftHand") ?? Find("Hand_L"),-1);
            Right=new Limb(this,Find("RightHand") ?? Find("Hand_R"),1);
            LeftLeg=new Limb(this,Find("LeftFoot") ?? Find("Foot_L"),0);
            RightLeg=new Limb(this,Find("RightFoot") ?? Find("Foot_R"),0);
            foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh m=r.sharedMesh;
                if(!m || m.blendShapeCount==0)continue;
                int mouth=m.GetBlendShapeIndex(Eyes?"Scream":"MouthOpen");
                int blink=m.GetBlendShapeIndex("Blink");
                int brow=m.GetBlendShapeIndex("Concern");
                if(m.GetBlendShapeIndex("Album Concern")>=0 || m.GetBlendShapeIndex("Mouth_Smile")>=0)
                    expressions.Add(new ExpressionKeys(r));
                if(mouth>=0 || blink>=0 || brow>=0)
                    faces.Add((r,mouth,blink,brow,m.GetBlendShapeIndex("Tremble"),m.GetBlendShapeIndex("RoundVowel"),
                        AdamSpeechShapes.Names.Select(m.GetBlendShapeIndex).ToArray(), AdamEyelids.Bind(r)));
            }
        }

        (Transform bone,Quaternion pose)[] seated;
        internal void BlendFromSeat(float t)
        {
            if(t>=1)return;
            seated??=new[]{Chest,neck,Head,Left.A.parent,Left.A,Left.B,Left.End,
                            Right.A.parent,Right.A,Right.B,Right.End}
                .Select(b=>(b,b.localRotation)).ToArray();
            foreach(var (bone,pose) in seated)
            {
                Keep(bone);
                bone.localRotation=Quaternion.Slerp(pose,bone.localRotation,t);
            }
        }

        // Two gestures per phrase at most. Only the mouth follows individual syllables.
        internal void Phrase(float seconds,float age,float duration,float offset,float emphasis)
        {
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,age));
            float nod=duration<=0?0:Ease(-.03f,.25f)-Ease(.30f,.84f);
            float second=duration<1.6f?0:Ease(duration-.84f,duration-.49f)-Ease(duration-.42f,duration+.03f);
            float breath=Mathf.Sin(seconds*(1.34f+offset*.091f)+offset+.31f*Mathf.Sin(.84f*seconds+offset));
            float stress=emphasis*(nod-.53f*second);
            Bend(.78f*breath+1.86f*stress,1.35f*stress*Mathf.Cos(offset),.52f*breath);
            accent=Quaternion.Euler(3.35f*stress-.66f*breath,1.93f*stress*Mathf.Sin(offset),-.83f*stress);
            Keep(Left.A.parent);Keep(Right.A.parent);
            Left.A.parent.rotation=Quaternion.AngleAxis(1.24f*breath-1.42f*stress,Front)*Left.A.parent.rotation;
            Right.A.parent.rotation=Quaternion.AngleAxis(-.91f*breath+1.78f*stress,Front)*Right.A.parent.rotation;
        }

        internal void Keep(Transform joint)
        {
            if(changed.Add(joint))saved.Add((joint,joint.localPosition,joint.localRotation));
        }

        internal void Restore()
        {
            foreach(var b in saved)
                if(b.joint)b.joint.SetLocalPositionAndRotation(b.position,b.rotation);
            saved.Clear();
            changed.Clear();
            viewDirection=Vector3.zero;
        }

        internal void Face(float t,float phase,float energy,float blinkAt = -1,float worry=0,float shut=0,
            AdamSpeechShapes.Pose speech=default)
        {
            // Stagger the blinks even when the camera holds on two listeners.
            // A short closure and a longer release stay deterministic on a seek.
            float period=3.8f+phase*.47f;
            float cycle=Mathf.Floor((t+phase)/period);
            float centre=cycle*period-phase+1.24f+.81f*Mathf.Sin(2.41f*cycle+phase);
            float Blink(float at)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(at-.073f,at,t))*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(at+.023f,at+.151f,t)));
            float blink=Mathf.Abs(centre-blinkAt)<.6f ? Blink(blinkAt) : Mathf.Max(Blink(centre),Blink(blinkAt));
            if(t>207.61f && t<208.12f)blink=0;
            blink=Mathf.Max(shut,blink);
            closure=blink;
            articulation=speech;
            float jaw=74*energy;
            if(speech.IsSet)
            {
                // Teeth and tongue share the jaw. Keep it nearly closed on labials.
                jaw=25*energy+.64f*speech.Weight(0)+.33f*speech.Weight(1)+.52f*speech.Weight(2)+.24f*speech.Weight(3);
                jaw*=1-Mathf.Clamp01(.0107f*speech.Weight(4)+.007f*speech.Weight(5));
            }
            float vowel=energy*Mathf.SmoothStep(0,1,.5f+.5f*Mathf.Sin(21*t+.43f*Mathf.Sin(t*6)));
            foreach(var f in faces)
            {
                if(f.mouth>=0)f.mesh.SetBlendShapeWeight(f.mouth,Eyes?(speech.IsSet?0:52*energy):jaw);
                for(int i=0;i<f.visemes.Length;i++)
                    if(f.visemes[i]>=0)f.mesh.SetBlendShapeWeight(f.visemes[i],speech.Weight(i));
                if(f.brow>=0)f.mesh.SetBlendShapeWeight(f.brow,Mathf.Clamp01(worry+.077f*energy)*100);
                if(f.lip>=0)f.mesh.SetBlendShapeWeight(f.lip,worry*(43+19*Mathf.Sin(21*t)));
                if(f.round>=0)f.mesh.SetBlendShapeWeight(f.round,79*vowel);
                if(f.blink>=0)f.mesh.SetBlendShapeWeight(f.blink,Mathf.Clamp01(blink)*100);
                f.eyelids?.Apply(blink);
            }
        }

        internal void Swallow(float touch,float gulp)
        {
            // Hold the lip contact through the existing dialogue accents.
            accent=Quaternion.Slerp(accent,Quaternion.identity,touch);
            Keep(neck);
            neck.position+=Vector3.up*(.004f*gulp);
            closure=Mathf.Max(closure,.34f*touch+.58f*gulp);
            foreach(var face in faces)
            {
                if(face.mouth>=0)face.mesh.SetBlendShapeWeight(face.mouth,(Eyes?3f:8f)*touch);
                if(face.blink>=0)face.mesh.SetBlendShapeWeight(face.blink,closure*100);
                face.eyelids?.Apply(closure);
            }
        }

        internal void SetMouth(float weight)
        {
            foreach (var f in faces)
            {
                if (f.mouth >= 0) f.mesh.SetBlendShapeWeight(f.mouth, weight);
                if (f.round >= 0) f.mesh.SetBlendShapeWeight(f.round, 0f);
                foreach(int index in f.visemes)
                    if(index>=0)f.mesh.SetBlendShapeWeight(index,0f);
            }
        }

        internal void Place(Vector3 pelvis,float yaw)
        {
            Keep(Root);
            Root.rotation=Quaternion.Euler(0,yaw,0);
            Root.position+=pelvis-Hips.position;
        }

        (Transform bone,Quaternion rotation)[] photoSpine;
        internal void PhotoStance(float weight,Vector3 partner)
        {
            if(weight<=0)return;
            if(photoSpine==null)
            {
                var spine=new List<(Transform,Quaternion)>();
                for(var b=Chest;b&&b!=Hips;b=b.parent)spine.Add((b,Rest(b)));
                photoSpine=spine.ToArray();
            }
            // The old authored clip still turns the torso and hikes one
            // shoulder during the picture. Restore the anatomical spine
            // without moving the already planted hips or foot targets.
            foreach(var (bone,rotation) in photoSpine)
            {
                Keep(bone);
                bone.localRotation=Quaternion.Slerp(bone.localRotation,rotation,weight);
            }
            if(photoSpine.Length>0)
            {
                var trunk=photoSpine[photoSpine.Length-1].bone;
                var direction=Vector3.ProjectOnPlane(partner-Hips.position,Vector3.up).normalized;
                var axis=(Shoulder-Hips.position).normalized;
                var target=(Vector3.up+direction*.035f).normalized;
                trunk.rotation=Quaternion.Slerp(trunk.rotation,
                    Quaternion.FromToRotation(axis,target)*trunk.rotation,weight);
            }
        }
        internal void Bend(float pitch,float turn,float tilt)
        {
            Keep(Chest);
            Chest.rotation=Quaternion.AngleAxis(turn,Vector3.up)*Quaternion.AngleAxis(pitch,Side)*
                Quaternion.AngleAxis(tilt,Front)*Chest.rotation;
        }

        internal void ShiftInSeat(Vector3 delta)
        {
            Keep(Hips);
            Hips.position+=delta;
            Plant(LeftLeg);
            Plant(RightLeg);

            void Plant(Limb leg)
            {
                var ankle=leg.End.rotation;
                var shin=leg.B.position-leg.A.position;
                leg.Solve(leg.End.position-delta,shin);
                Keep(leg.End);
                leg.End.rotation=ankle;
            }
        }

        internal void Look(Vector3 target,float tilt=0,float strength=1,float eyeStrength=-1)
        {
            if(eyeStrength<0)eyeStrength=strength;
            if(strength<=0 && eyeStrength<=0)return;
            // Blend orientations, not a moving point passing through the actor's face.
            var neutral=neck.parent.rotation*neckRest*headRest;
            var local=Quaternion.Inverse(neutral)*(target-neck.position);
            float horizontal=new Vector2(local.x,local.z).magnitude;
            float limit=expressions.Count==0 ? 56 : 67;
            float yaw=Mathf.Clamp(Mathf.Atan2(local.x,Mathf.Max(.17f,local.z))*Mathf.Rad2Deg,-limit,limit);
            float pitch=Mathf.Clamp(-Mathf.Atan2(local.y-.14f,Mathf.Max(.24f,horizontal))*Mathf.Rad2Deg,-24,31);
            var turn=Quaternion.Euler(pitch,yaw,Mathf.Clamp(tilt,-11,11));
            Keep(neck);Keep(Head);
            var follow=Quaternion.Slerp(Quaternion.identity,turn,.41f);
            neck.localRotation=Quaternion.Slerp(neck.localRotation,neckRest*headRest*follow*Quaternion.Inverse(headRest),strength);
            Head.localRotation=Quaternion.Slerp(Head.localRotation,headRest*Quaternion.Inverse(follow)*turn,strength);
            if(Eyes)
                viewDirection=Vector3.Slerp(viewDirection==Vector3.zero?Eyes.forward:viewDirection,(target-Pupils).normalized,eyeStrength);
            if(!leftEye)return;
            Track(leftEye);Track(rightEye);
            void Track(Transform eye)
            {
                Keep(eye);
                // Several cues can overlap. Bound the total gaze from neutral,
                // including the children and listeners in the dinner scene.
                var goal=(target-eye.position).normalized;
                var rest=eye.parent.rotation*(eye==leftEye?leftEyeRest:rightEyeRest);
                var focus=Quaternion.FromToRotation(rest*Vector3.up,goal);
                var aim=Quaternion.RotateTowards(Quaternion.identity,focus,expressions.Count>0?16f:10f)*rest;
                eye.rotation=Quaternion.Slerp(eye.rotation,aim,eyeStrength);
            }
        }

        internal sealed class Limb
        {
            internal readonly Transform A,B,End;
            readonly AlbumRig rig;
            readonly Transform middle,index,pinky;
            readonly Transform forearmBase,forearmMid,elbowHinge;
            readonly Transform[] fingers;
            readonly int side;
            readonly Quaternion elbowRest, handRest;
            readonly Vector3 armAxis, hinge, fingersAxis, palm;
            readonly Quaternion gripFrame;
            float contactWeight;
            AlbumFingers digits;
            internal AlbumFingers Digits=>digits??=new AlbumFingers(rig,End);
            internal Limb(AlbumRig rig,Transform end,int side)
            {
                this.rig=rig; this.side=side;
                End=end; B=end.parent; A=B.parent;
                if(side==0)return;
                forearmBase=B.Find(B.name+"Base");
                forearmMid=B.Find(B.name+"Mid");
                elbowHinge=B.Find(B.name+"Hinge");
                middle=end.Find(end.name+"Middle1") ?? end.Find(side<0?"Socket_LeftHand":"Socket_RightHand");
                index=end.Find(end.name+"Index1");
                pinky=end.Find(end.name+"Pinky1");
                elbowRest=rig.Rest(B);
                handRest=rig.Rest(End);
                armAxis=B.localPosition.normalized;
                hinge=Vector3.ProjectOnPlane(elbowRest*End.localPosition.normalized,armAxis).normalized;
                fingersAxis=middle?middle.localPosition.normalized:Vector3.up;
                palm=index?Vector3.Cross(fingersAxis,index.localPosition-pinky.localPosition).normalized*side:Vector3.back;
                gripFrame=Quaternion.Inverse(Quaternion.LookRotation(fingersAxis,palm));
                fingers=end.GetComponentsInChildren<Transform>(true)
                    .Where(f=>f!=end && f.name.StartsWith(end.name) && !f.name.Contains("Thumb")).ToArray();
            }

            // Solve the triangle in world space. Lengths are read from this take, never scaled.
            internal void Solve(Vector3 goal,Vector3 pole,float weight=1)
            {
                if(weight<=0)return;
                Vector3 start=A.position, first=B.position-start,second=End.position-B.position;
                float a=first.magnitude,b=second.magnitude;
                Vector3 delta=Vector3.Lerp(End.position,goal,weight)-start;
                // Soften the last few centimetres of extension. At a straight
                // knee the derivative of the triangle solution becomes infinite.
                float radius=a+b-.001f;
                float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.004f,radius);
                const float ease=.026f;
                if(d>radius-ease)
                {
                    float u=Mathf.Clamp01((radius+ease-delta.magnitude)/(2*ease));
                    d=radius-ease*u*u;
                }
                Vector3 axis=delta.normalized;
                // Ease the elbow from the sampled pose as well as easing the wrist.
                var initial=Vector3.ProjectOnPlane(first,axis).normalized;
                Vector3 bend=Vector3.Slerp(initial,Vector3.ProjectOnPlane(pole,axis).normalized,weight).normalized;
                if(bend.sqrMagnitude<.1f)bend=Vector3.ProjectOnPlane(first,axis).normalized;
                float along=(a*a-b*b+d*d)/(2*d);
                Vector3 elbow=axis*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                rig.Keep(A); rig.Keep(B);
                A.rotation=Quaternion.FromToRotation(first,elbow)*A.rotation;
                B.rotation=Quaternion.FromToRotation(End.position-B.position,start+axis*d-B.position)*B.rotation;
            }

            internal void Foot(Vector3 ankle,Vector3 forward,float weight=1)
            {
                if(weight<=0)return;
                var previous=End.rotation;
                // As the thigh approaches horizontal the knee has to point up.
                // A horizontal pole alone becomes singular in the seated pose.
                var stride=(ankle-A.position).normalized;
                float tuck=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.88f,Vector3.Dot(stride,forward.normalized)));
                Solve(ankle,forward+Vector3.up*tuck,weight);
                rig.Keep(End);
                // The long local Y axis of both rigs runs from ankle towards toes.
                var flat=Quaternion.LookRotation(forward)*Quaternion.Euler(116,0,0)*Quaternion.Euler(0,rig.Eyes?0:180,0);
                End.rotation=Quaternion.Slerp(previous,flat,weight);
            }

            internal void RelaxFingers(float weight)
            {
                if(weight>0)Digits.Relax(End.rotation*fingersAxis,End.rotation*palm,weight);
            }

            // The prop defines a contact on the middle metacarpal. Solve backwards to
            // the wrist before bending the arm, so a change of roll cannot slide the grip.
            // The photo has a fully authored wrist trajectory and elbow
            // guide. Unlike prop fitting, do not choose a different elbow
            // branch while the fingers travel towards the shoulder.
            // Photo-only refinement after FinishPose. Keep the IK wrist point
            // and elbow untouched, reducing the wrist bend alone.
            internal void RelaxPortraitHand(float weight)
            {
                if(weight<=0)return;
                var axis=(End.position-B.position).normalized;
                var direction=End.rotation*fingersAxis;
                var neutral=Vector3.RotateTowards(axis,direction,6f*Mathf.Deg2Rad,0);
                End.rotation=Quaternion.Slerp(End.rotation,Quaternion.FromToRotation(direction,neutral)*End.rotation,weight);
                Digits.RestPortraitHand(End.rotation*fingersAxis,End.rotation*palm,weight);
            }
            internal Vector3 PhotoHandAxis => End.rotation*fingersAxis;
            internal void SoftenPhotoWrist(float weight)
            {
                var axis=(End.position-B.position).normalized;
                var direction=End.rotation*fingersAxis;
                var neutral=Vector3.RotateTowards(axis,direction,23*Mathf.Deg2Rad,0);
                End.rotation=Quaternion.Slerp(End.rotation,Quaternion.FromToRotation(direction,neutral)*End.rotation,weight);
            }
            internal void PosePhotoWrist(Vector3 wrist,Vector3 direction,Vector3 normal,Vector3 pole,float weight)
            {
                var frame=Quaternion.LookRotation(direction,normal)*gripFrame;
                Solve(wrist,pole,weight);
                rig.Keep(End);
                End.rotation=Quaternion.Slerp(End.rotation,frame,weight);
                contactWeight=weight;
            }

            internal void Grip(Vector3 knuckle,Vector3 direction,Vector3 normal,Vector3 pole,float weight)
            {
                if(weight<=0)return;
                FitGrip(knuckle,middle,direction,normal,pole,weight,0);
            }

            internal void Tap(Vector3 pad,Vector3 direction,Vector3 normal,Vector3 pole,float weight)
            {
                if(weight<=0)return;
                var axis=FitGrip(pad,index,direction,normal,pole,weight,Digits.IndexLength);
                Digits.Point(axis,normal,weight);
            }

            Vector3 FitGrip(Vector3 point,Transform joint,Vector3 direction,Vector3 normal,Vector3 pole,float weight,float extra)
            {
                var a=A.localRotation;
                var b=B.localRotation;
                var h=End.localRotation;
                var axis=direction.normalized;
                var frame=Quaternion.LookRotation(axis,normal)*gripFrame;
                var wrist=point-frame*Vector3.Scale(joint.localPosition,End.lossyScale)-axis*extra;
                // Fit at full strength first. At a reach limit, swing the palm around
                // the contact rather than letting the final wrist limiter lift it off.
                var guide=pole.normalized-axis*.75f;
                for(int i=0;i<4;i++)
                {
                    Hand(wrist,axis,normal,elbowGuide:guide,grip:frame);
                    var forearm=(End.position-B.position).normalized;
                    var next=Vector3.RotateTowards(forearm,axis,37*Mathf.Deg2Rad,0);
                    var adjust=Quaternion.FromToRotation(axis,next);
                    var target=point-adjust*(joint.position-End.position)-next*extra;
                    wrist=target+Vector3.ClampMagnitude(wrist-End.position,.009f);
                    frame=adjust*frame;
                    axis=next;
                    A.localRotation=a;B.localRotation=b;End.localRotation=h;
                }
                Hand(wrist,axis,normal,weight:weight,elbowGuide:guide,grip:frame);
                return axis;
            }

            internal void Hand(Vector3 wrist,Vector3 direction,Vector3 normal,float curl=0,float weight=1,bool raised=false,float support=0,Vector3 elbowGuide=default,Quaternion? grip=null)
            {
                if(weight<=0)return;
                contactWeight=grip.HasValue?weight:0;
                var axis=wrist-A.position;
                var upper=B.position-A.position;
                var lower=End.position-B.position;
                float a=upper.magnitude,b=lower.magnitude;
                float folded=Mathf.Sqrt(a*a+b*b+2*a*b*Mathf.Cos(146*Mathf.Deg2Rad));
                float d=Mathf.Clamp(axis.magnitude,Mathf.Max(.16f,folded),a+b-.008f);
                axis=axis.normalized;
                float rise=raised?Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.39f,-.035f,wrist.y-A.position.y)):0;
                var outwards=rig.Side*side;
                // When the hand hangs straight down, the elbow trails the shoulder.
                var bend=Vector3.ProjectOnPlane(outwards*.73f-Vector3.up*.89f+
                    rig.Front*Mathf.Lerp(-.69f,1.24f,rise),axis);
                if(support>0)
                {
                    var under=Vector3.ProjectOnPlane(-direction.normalized+outwards*.19f,axis);
                    bend=Vector3.Lerp(bend,under,support);
                }
                if(elbowGuide.sqrMagnitude>.001f)bend=Vector3.ProjectOnPlane(elbowGuide,axis);
                if(bend.sqrMagnitude<.015f)bend=Vector3.ProjectOnPlane(outwards,axis);
                float along=(a*a-b*b+d*d)/(2*d);
                var elbow=axis*along+bend.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                var forearm=(axis*d-elbow).normalized;
                // Align the hinge plane as well as the reach, so the upper arm cannot
                // keep twisting when a clip changes underneath a held pose.
                var shoulder=Quaternion.LookRotation(elbow,forearm)*Quaternion.Inverse(Quaternion.LookRotation(armAxis,hinge));
                var flex=Quaternion.FromToRotation(shoulder*elbowRest*End.localPosition.normalized,forearm)*shoulder*elbowRest;
                rig.Keep(A);rig.Keep(B);rig.Keep(End);
                var natural=flex*handRest;
                var straight=Quaternion.FromToRotation(natural*fingersAxis,forearm)*natural;
                // Pronation belongs to the forearm. A soft roll limit avoids choosing
                // opposite solutions when the requested palm faces backwards.
                var across=Vector3.ProjectOnPlane(normal,forearm);
                var restPalm=straight*palm;
                float x=Vector3.Dot(restPalm,across);
                float y=Vector3.Dot(Vector3.Cross(restPalm,across),forearm);
                float roll=Mathf.Atan2(y,Mathf.Max(grip.HasValue?.18f:.49f,x))*Mathf.Rad2Deg;
                var twist=Quaternion.AngleAxis(roll,forearm);
                flex=twist*flex;
                straight=twist*straight;
                var thumb=Vector3.Cross(forearm,straight*palm);
                float forward=Mathf.Max(.49f,Vector3.Dot(direction.normalized,forearm));
                float curlAngle=Mathf.Clamp(Mathf.Atan2(Vector3.Dot(direction.normalized,straight*palm),forward)*Mathf.Rad2Deg,-32,37);
                float deviation=Mathf.Clamp(Mathf.Atan2(Vector3.Dot(direction.normalized,thumb),forward)*Mathf.Rad2Deg,-19,19);
                var hand=grip ?? Quaternion.AngleAxis(curlAngle,thumb)*Quaternion.AngleAxis(-deviation,straight*palm)*straight;
                A.rotation=Quaternion.Slerp(A.rotation,shoulder,weight);
                B.localRotation=Quaternion.Slerp(B.localRotation,Quaternion.Inverse(shoulder)*flex,weight);
                End.localRotation=Quaternion.Slerp(End.localRotation,Quaternion.Inverse(flex)*hand,weight);
                if(curl<=0)return;
                var knuckleAxis=End.rotation*Vector3.Cross(fingersAxis,palm);
                foreach(var f in fingers)
                {
                    rig.Keep(f);
                    f.rotation=Quaternion.AngleAxis((f.name.EndsWith("2")?39:22)*curl*weight,knuckleAxis)*f.rotation;
                }
            }

            // Fit the metacarpal to a moving edge without stretching the forearm.
            internal void Contact(Vector3 target,Vector3 direction,Vector3 normal,Vector3 point,Vector3 guide,float influence,float weight)
            {
                var a=A.localRotation;
                var b=B.localRotation;
                var h=End.localRotation;
                var wrist=target;
                for(int i=0;i<3;i++)
                {
                    Hand(wrist,direction,normal,elbowGuide:guide);
                    wrist+=Vector3.ClampMagnitude(point-Knuckles,.057f)*.84f;
                    A.localRotation=a;B.localRotation=b;End.localRotation=h;
                }
                Hand(Vector3.Lerp(target,wrist,influence),direction,normal,.32f,weight,elbowGuide:guide);
            }

            internal Vector3 Knuckles => middle?middle.position:End.position;

            internal void RelaxWrist()
            {
                rig.Keep(End);
                var axis=(End.position-B.position).normalized;
                var pose=End.rotation;
                var neutral=B.rotation*handRest;
                var swing=Quaternion.FromToRotation(neutral*fingersAxis,pose*fingersAxis);
                var relaxed=swing*neutral;
                // In a grasp, keep the world-space palm and let the radius turn
                // about the elbow-to-wrist axis. Free gestures relax to neutral.
                if(contactWeight>0)
                {
                    float roll=Vector3.SignedAngle(relaxed*palm,pose*palm,pose*fingersAxis);
                    float transfer=(roll-Mathf.Clamp(roll,-16,16))*contactWeight;
                    if(Mathf.Abs(transfer)>.001f)
                    {
                        rig.Keep(B);
                        B.rotation=Quaternion.AngleAxis(transfer,axis)*B.rotation;
                        neutral=B.rotation*handRest;
                        relaxed=Quaternion.FromToRotation(neutral*fingersAxis,pose*fingersAxis)*neutral;
                    }
                }
                pose=Quaternion.RotateTowards(relaxed,pose,16f);
                contactWeight=0;
                var limit=Vector3.RotateTowards(axis,pose*fingersAxis,41*Mathf.Deg2Rad,0);
                End.rotation=Quaternion.FromToRotation(pose*fingersAxis,limit)*pose;
                if(forearmBase && forearmMid)
                {
                    // The elbow follows only flexion. Blend axial rotation along the
                    // two extra skin bones without disturbing the hand hierarchy.
                    rig.Keep(forearmBase);
                    rig.Keep(forearmMid);
                    var rest=A.rotation*elbowRest;
                    var bent=Quaternion.FromToRotation(rest*End.localPosition,axis)*rest;
                    var unwind=Quaternion.Inverse(B.rotation)*bent;
                    forearmBase.localRotation=unwind;
                    forearmMid.localRotation=Quaternion.Slerp(Quaternion.identity,unwind,.5f);
                    if(elbowHinge)
                    {
                        rig.Keep(elbowHinge);
                        elbowHinge.rotation=Quaternion.Slerp(rest,bent,.5f);
                    }
                }
            }
        }

        Quaternion accent=Quaternion.identity;
        internal void FinishPose(AlbumGazeAtlas gaze=null)
        {
            Keep(neck);
            neck.localRotation*=accent;
            accent=Quaternion.identity;
            if(gaze!=null && Eyes)
            {
                var look=Eyes.InverseTransformDirection(viewDirection);
                var direction=Vector2.ClampMagnitude(new Vector2(look.x*3.2f,look.y*4.5f)+eyeOffset,1);
                foreach(var f in faces)f.eyelids?.Apply(closure,gaze,direction);
            }
            Left.RelaxWrist();
            Right.RelaxWrist();
        }
    }
}
