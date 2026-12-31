using UnityEngine;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Cinematics
{
    // Finger chains on the portrait skins. Bend each segment towards a surface
    // tangent, retaining the spread and segment lengths of the individual hand.
    internal sealed class AlbumFingers
    {
        readonly AlbumRig rig;
        readonly Transform[,] joints = new Transform[5,3];
        internal readonly float IndexLength;

        internal AlbumFingers(AlbumRig rig, Transform wrist)
        {
            this.rig=rig;
            string[] names={"Index","Middle","Ring","Pinky","Thumb"};
            for(int i=0;i<names.Length;i++)
            {
                var parent=wrist;
                for(int j=0;j<3;j++)
                {
                    if(!parent)break;
                    parent=parent.Find(wrist.name+names[i]+(j+1));
                    joints[i,j]=parent;
                }
            }
            IndexLength=Distance(joints[0,0].position,joints[0,1].position)
                +Distance(joints[0,1].position,joints[0,2].position)+.016f;
        }

        internal void Point(Vector3 along,Vector3 inward,float weight)
        {
            for(int j=0;j<3;j++)
            {
                Aim(0,j,along,weight);
                for(int i=1;i<4;i++)
                {
                    float angle=(.58f+.125f*i)*(j+1);
                    Aim(i,j,along*Mathf.Cos(angle)+inward*Mathf.Sin(angle),weight);
                }
            }
        }

        void Aim(int finger,int segment,Vector3 direction,float weight)
        {
            var joint=joints[finger,segment];
            if(!joint || weight<=0)return;
            rig.Keep(joint);
            var next=segment<2?joints[finger,segment+1]:null;
            var axis=next ? next.position-joint.position : joint.up;
            var swing=Quaternion.FromToRotation(axis,direction);
            joint.rotation=Quaternion.Slerp(Quaternion.identity,swing,weight)*joint.rotation;
        }

        internal void Wrap(Vector3 centre,Vector3 axis,Vector3 along,Vector3 inward,float radius,float close,float reach)
        {
            // End each phalanx one finger pad outside the cylinder, including
            // when the forearm has already reached its extension limit.
            Vector3 Curl(Transform joint,float length,float shell,float winding)
            {
                var radial=ProjectOnPlane(joint.position-centre,axis);
                float r=Mathf.Max(.001f,radial.magnitude);
                var tangent=Cross(axis,radial.normalized)*winding;
                float turn=Mathf.Clamp((r*r+length*length-shell*shell)/(2*r*length),-.22f,.87f);
                return tangent*Mathf.Sqrt(1-turn*turn)-radial.normalized*turn;
            }
            float direction=Mathf.Sign(Dot(Cross(axis,-inward),along));
            for(int i=0;i<4;i++)
            {
                float pressure=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.035f*i,.85f+.05f*i,close));
                for(int j=0;j<3;j++)
                {
                    var joint=joints[i,j];
                    if(!joint)break;
                    var next=j<2?joints[i,j+1]:null;
                    float length=next ? Distance(joint.position,next.position) : .019f;
                    var arc=Curl(joint,length,radius+(j==0?.011f:.0085f),direction);
                    Aim(i,j,Lerp(along+inward*(.10f+.13f*j),arc,pressure),reach);
                }
            }
            if(!joints[4,0])return;
            // The thumb opposes the other fingers. Follow the actual radius
            // from each knuckle so the long thumb on Viktor also curls in.
            var opposed=centre-along*(radius+.012f)+axis*.026f;
            Aim(4,0,opposed-joints[4,0].position,reach);
            for(int j=1;j<=2;j++)
            {
                var joint=joints[4,j];
                float length=j==1?Distance(joint.position,joints[4,2].position):.017f;
                var arc=Curl(joint,length,radius+(j==1?.011f:.0085f),-direction);
                Aim(4,j,Lerp(inward-along*.5f,arc-axis*.12f,close),reach);
            }
        }
        // Two parallel padded loops, 21 mm apart. Curl the first phalanx
        // below both handles, then bring the fingertips up on the inside.
        internal void CarryBag(Vector3 centre,Vector3 axis,Vector3 inward)
        {
            for(int i=0;i<4;i++)
            {
                float offset=Dot(joints[i,0].position-centre,axis);
                var under=centre+axis*offset+down*(.023f+.15f*Mathf.Abs(offset));
                var first=under-inward*(.015f+.002f*i)-joints[i,0].position;
                Aim(i,0,RotateTowards(down,first.normalized,.80f,0),1);
                Aim(i,1,under+inward*.015f-joints[i,1].position,1);
                Aim(i,2,up+inward*.65f,1);
            }
            Aim(4,0,centre+axis*.042f+up*.016f-joints[4,0].position,.68f);
            Aim(4,1,inward+down*.78f,.84f);
            Aim(4,2,down+inward*.12f,.8f);
        }

        internal void RestPortraitHand(Vector3 along,Vector3 palm,float weight)
        {
            var spread=Cross(along,palm).normalized;
            for(int i=0;i<4;i++)
                for(int j=0;j<3;j++)
                    Aim(i,j,along+palm*(.06f+.14f*j+.02f*i)+spread*(1.5f-i)*.035f,weight*.68f);
        }

        internal void Relax(Vector3 along,Vector3 palm,float weight)
        {
            // Cumulative flexion from the knuckle out. The index leads the
            // reach while the ring and little fingers stay closer to the palm.
            for(int i=0;i<4;i++)
            for(int j=0;j<3;j++)
            {
                float bend=(j==0?13+4*i:j==1?34+7*i:46+8*i)*Mathf.Deg2Rad;
                Aim(i,j,along*Mathf.Cos(bend)+palm*Mathf.Sin(bend),weight);
            }
        }
        internal void CuppedForearmHold(Vector3 centre,Vector3 axis,Vector3 handAxis,float radius,float weight)
        {
            for(int i=0;i<5;i++)
                for(int j=0;j<3;j++)
                {
                    var joint=joints[i,j];if(!joint)continue;
                    var next=j<2?joints[i,j+1]:null;
                    var current=next?(next.position-joint.position).normalized:joint.up;
                    float length=next?Distance(next.position,joint.position):.017f;
                    var radial=ProjectOnPlane(joint.position-centre,axis);
                    float r=Mathf.Max(.001f,radial.magnitude);
                    var radialDir=radial.normalized;
                    var fringe=i==4?current:handAxis+Cross(handAxis,radialDir).normalized*(1.5f-i)*.050f;
                    var tangent=ProjectOnPlane(fringe,radialDir);
                    if(i!=4)tangent-=axis*Dot(tangent,axis)*.56f;
                    tangent.Normalize();
                    if(tangent.sqrMagnitude<.1f)tangent=ProjectOnPlane(current,radialDir).normalized;
                    float shell=radius+(i==4?.014f:j==0?.013f:j==1?.011f:.010f);
                    float turn=Mathf.Clamp((r*r+length*length-shell*shell)/(2*r*length),-.15f,.90f);
                    var goal=tangent*Mathf.Sqrt(1-turn*turn)-radialDir*turn;
                    // A gentle linked-finger gesture, not a clenched fist.
                    goal=Vector3.RotateTowards(current,goal,(i==4?32f:43f+4f*j)*Mathf.Deg2Rad,0);
                    Aim(i,j,goal,weight*(i==4?.62f:.91f+.03f*j));
                }
        }
        internal void Cradle(Vector3 centre,Vector3 edge,Vector3 top,Vector3 screen,float weight,bool recording,float hover)
        {
            for(int i=0;i<4;i++)
            {
                var joint=joints[i,0];
                if(!joint)continue;
                var axis=recording?top+edge*.44f:top*.44f-edge;
                var back=Dot(centre-joint.position,screen)-.014f;
                Aim(i,0,axis+screen*Mathf.Clamp(back/.025f,-.4f,.42f),weight);
                Aim(i,1,axis+screen*.08f,weight);
                Aim(i,2,axis+screen*.37f,weight);
            }
            if(!joints[4,0])return;
            Aim(4,0,recording?edge+top*(.31f+.22f*hover)+screen*.53f:top+screen*.63f-edge*.28f,weight);
            Aim(4,1,recording?top*(.41f+.16f*hover)+screen+edge*(.45f-.24f*hover):top*.64f+screen*.57f-edge*.67f,weight);
            Aim(4,2,recording?top+edge*(.36f-.27f*hover)-screen*.1f:top*.24f-edge-screen*.1f,weight);
        }
    }
}
