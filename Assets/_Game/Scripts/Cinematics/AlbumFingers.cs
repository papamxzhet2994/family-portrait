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
            for(int i=0;i<4;i++)
            {
                float pressure=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.035f*i,.85f+.05f*i,close));
                for(int j=0;j<3;j++)
                {
                    var joint=joints[i,j];
                    if(!joint)break;
                    var next=j<2?joints[i,j+1]:null;
                    float length=next ? Distance(joint.position,next.position) : .019f;
                    var radial=ProjectOnPlane(joint.position-centre,axis);
                    float r=Mathf.Max(.001f,radial.magnitude);
                    var tangent=Cross(axis,radial.normalized);
                    if(Dot(Cross(axis,-inward),along)<0)tangent=-tangent;
                    // End of each phalanx sits one finger pad outside the glass.
                    float shell=radius+(j==0?.011f:.0085f);
                    float turn=Mathf.Clamp((r*r+length*length-shell*shell)/(2*r*length),-.22f,.78f);
                    var arc=tangent*Mathf.Sqrt(1-turn*turn)-radial.normalized*turn;
                    Aim(i,j,Lerp(along+inward*(.10f+.13f*j),arc,pressure),reach);
                }
            }
            var back=-along;
            var opposed=centre+back*(radius+.012f)+axis*.032f;
            if(joints[4,0])Aim(4,0,opposed-joints[4,0].position,reach);
            Aim(4,1,inward+axis*.17f+back*(.5f-.42f*close),reach);
            Aim(4,2,inward+along*(.14f+.61f*close)-axis*.12f,reach);
        }
        internal void Cradle(Vector3 centre,Vector3 edge,Vector3 top,Vector3 screen,float weight,bool recording)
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
            Aim(4,0,recording?edge+top*.34f+screen*.53f:top+screen*.63f-edge*.28f,weight);
            Aim(4,1,recording?top*.46f+screen+edge*.45f:top*.64f+screen*.57f-edge*.67f,weight);
            Aim(4,2,recording?top+edge*.36f-screen*.1f:top*.24f-edge-screen*.1f,weight);
        }
    }
}
