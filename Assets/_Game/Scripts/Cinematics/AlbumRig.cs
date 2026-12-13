using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    // One sampling pass per frame. Timeline can still be scrubbed in either direction.
    internal sealed class AlbumRig
    {
        internal readonly Transform Root, Hips, Chest, Head, Eyes;
        internal readonly Limb Left, Right, LeftLeg, RightLeg;
        readonly Transform leftEye, rightEye;
        readonly List<(Transform joint, Vector3 position, Quaternion rotation)> saved = new();
        readonly HashSet<Transform> changed = new();
        readonly List<(SkinnedMeshRenderer mesh, int mouth, int blink, int brow, int lip, int round)> faces = new();
        internal Vector3 Eye => Eyes ? Eyes.position : (leftEye.position + rightEye.position) * .5f;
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
            Eyes=Find("Eyes Mount");
            leftEye=Find("LeftEye");
            rightEye=Find("RightEye");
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
                if(mouth>=0 || blink>=0 || brow>=0)
                    faces.Add((r,mouth,blink,brow,m.GetBlendShapeIndex("Tremble"),m.GetBlendShapeIndex("RoundVowel")));
            }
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
        }

        internal void Face(float t,float phase,float energy,float blinkAt = -1,float worry=0,float shut=0)
        {
            float cycle=Mathf.Repeat(t+phase,3.8f+phase*.47f);
            float blink=Mathf.Max(1f-Mathf.Abs(cycle-.08f)/.08f,1f-Mathf.Abs(t-blinkAt)/.10f);
            if(t>207.61f && t<208.12f)blink=0;
            blink=Mathf.Max(shut,blink);
            float vowel=energy*Mathf.SmoothStep(0,1,.5f+.5f*Mathf.Sin(21*t+.43f*Mathf.Sin(t*6)));
            foreach(var f in faces)
            {
                if(f.mouth>=0)f.mesh.SetBlendShapeWeight(f.mouth,(Eyes?24:81)*energy);
                if(f.brow>=0)f.mesh.SetBlendShapeWeight(f.brow,Mathf.Clamp01(worry+.077f*energy)*100);
                if(f.lip>=0)f.mesh.SetBlendShapeWeight(f.lip,worry*(43+19*Mathf.Sin(21*t)));
                if(f.round>=0)f.mesh.SetBlendShapeWeight(f.round,79*vowel);
                if(f.blink>=0)f.mesh.SetBlendShapeWeight(f.blink,Mathf.Clamp01(blink)*100);
            }
        }

        internal void Place(Vector3 pelvis,float yaw)
        {
            Keep(Root);
            Root.rotation=Quaternion.Euler(0,yaw,0);
            Root.position+=pelvis-Hips.position;
        }

        internal void Bend(float pitch,float turn,float tilt)
        {
            Keep(Chest);
            Chest.rotation=Quaternion.AngleAxis(turn,Vector3.up)*Quaternion.AngleAxis(pitch,Side)*
                Quaternion.AngleAxis(tilt,Front)*Chest.rotation;
        }

        internal void Look(Vector3 target,float tilt=0,float strength=1)
        {
            Vector3 local=Root.InverseTransformDirection(target-Eye);
            float yaw=Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-67,67);
            float pitch=Mathf.Clamp(-Mathf.Atan2(local.y,new Vector2(local.x,local.z).magnitude)*Mathf.Rad2Deg,-31,39);
            Keep(Head);
            Head.rotation=Quaternion.Slerp(Head.rotation, Root.rotation*Quaternion.Euler(pitch,yaw,tilt),strength);
            if(!leftEye)return;
            Track(leftEye);Track(rightEye);
            void Track(Transform eye)
            {
                Keep(eye);
                var turn=Quaternion.FromToRotation(eye.up,(target-eye.position).normalized);
                eye.rotation=Quaternion.RotateTowards(Quaternion.identity,turn,11*strength)*eye.rotation;
            }
        }

        internal sealed class Limb
        {
            internal readonly Transform A,B,End;
            readonly AlbumRig rig;
            readonly Transform middle,index,pinky;
            readonly Transform[] fingers;
            readonly int side;
            internal Limb(AlbumRig rig,Transform end,int side)
            {
                this.rig=rig; this.side=side;
                End=end; B=end.parent; A=B.parent;
                if(side==0)return;
                middle=end.Find(end.name+"Middle1") ?? end.Find(side<0?"Socket_LeftHand":"Socket_RightHand");
                index=end.Find(end.name+"Index1");
                pinky=end.Find(end.name+"Pinky1");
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
                float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.004f,a+b-.001f);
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

            internal void Foot(Vector3 ankle,Vector3 forward,float roll=0)
            {
                Solve(ankle,forward);
                rig.Keep(End);
                // The long local Y axis of both rigs runs from ankle towards toes.
                End.rotation=Quaternion.LookRotation(forward)*Quaternion.Euler(116+roll,0,0)*Quaternion.Euler(0,rig.Eyes?0:180,0);
            }

            internal void Hand(Vector3 wrist,Vector3 direction,Vector3 normal,float curl=0,float weight=1,bool raised=false)
            {
                if(weight<=0)return;
                Vector3 pole=rig.Side*(side*.85f)-Vector3.up-rig.Front*.38f;
                if(raised)
                {
                    float rise=Mathf.InverseLerp(-.36f,.063f,wrist.y-A.position.y);
                    pole=Vector3.Lerp(pole,rig.Front*1.56f+rig.Side*(side*.59f)-Vector3.up*.71f,rise);
                }
                var original=End.rotation;
                Solve(wrist,pole,weight);
                if(!middle)return;
                rig.Keep(End);
                Vector3 along=(middle.position-End.position).normalized;
                Vector3 across=index?index.position-pinky.position:Vector3.zero;
                Quaternion turn=Quaternion.FromToRotation(along,direction.normalized);
                if(index)
                {
                    Vector3 palm=Vector3.Cross(along,across)*side;
                    turn=Quaternion.LookRotation(direction,normal)*Quaternion.Inverse(Quaternion.LookRotation(along,palm));
                }
                End.rotation=Quaternion.Slerp(original,turn*End.rotation,weight);
                if(curl<=0)return;
                foreach(var f in fingers)
                {
                    rig.Keep(f);
                    f.rotation=Quaternion.AngleAxis((f.name.EndsWith("2")?47:27)*curl*weight,
                        Vector3.Cross(direction,normal).normalized)*f.rotation;
                }
            }
        }
    }
}
