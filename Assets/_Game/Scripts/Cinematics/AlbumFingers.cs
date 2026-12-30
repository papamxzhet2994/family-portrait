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
        // A relaxed hand rests along a sleeve, rather than clamping it like a
        // cylinder or leaving the fingers rigid. Preserve each phalanx length.
        // Loose, cupped fingers for a familiar under-arm hold, without
        // squeezing through skin or changing the model's phalanx lengths.
        // Finger-specific soft grip around a deformed forearm's radial shell.
        // Use the *actual* phalanx lengths and avoid driving a pad beyond the
        // surface. The thumb remains on its own side instead of covering fingers.
        internal void RestPortraitHand(Vector3 along,Vector3 palm,float weight)
        {
            var spread=Cross(along,palm).normalized;
            for(int i=0;i<4;i++)
                for(int j=0;j<3;j++)
                    Aim(i,j,along+palm*(.06f+.14f*j+.02f*i)+spread*(1.5f-i)*.035f,weight*.68f);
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
                    var tangent=ProjectOnPlane(fringe,radialDir).normalized;
                    if(tangent.sqrMagnitude<.1f)tangent=ProjectOnPlane(current,radialDir).normalized;
                    float shell=radius+(i==4?.019f:j==0?.018f:j==1?.016f:.015f);
                    float turn=Mathf.Clamp((r*r+length*length-shell*shell)/(2*r*length),-.15f,.90f);
                    var goal=tangent*Mathf.Sqrt(1-turn*turn)-radialDir*turn;
                    // A gentle linked-finger gesture, not a clenched fist.
                    goal=Vector3.RotateTowards(current,goal,(i==4?32f:38f+4f*j)*Mathf.Deg2Rad,0);
                    Aim(i,j,goal,weight*(i==4?.62f:.78f+.05f*j));
                }
        }
        internal void SoftForearmHold(Vector3 along,Vector3 inward,float weight)
        {
            var spread=Cross(along,inward).normalized;
            for(int i=0;i<4;i++)
                for(int j=0;j<3;j++)
                    Aim(i,j,along+spread*(1.5f-i)*.037f+inward*(.12f+.45f*j+.035f*i),weight);
            Aim(4,0,along*.35f-spread*.52f+inward*.17f,.52f*weight);
            Aim(4,1,along*.55f-spread*.32f+inward*.25f,.52f*weight);
            Aim(4,2,along*.75f-spread*.18f+inward*.30f,.52f*weight);
        }
        internal void DrapeSleeve(Vector3 along,Vector3 inward,float weight)
        {
            var spread=Cross(along,inward).normalized;
            for(int i=0;i<4;i++)
            for(int j=0;j<3;j++)
            {
                float fan=(1.5f-i)*.043f*(1-.18f*j);
                Aim(i,j,along+spread*fan+inward*(.035f+.075f*j),weight);
            }
            // The opposed thumb lightly rests against the top of the sleeve.
            Aim(4,0,along*.52f-spread*.38f+inward*.17f,.52f*weight);
            Aim(4,1,along*.72f-spread*.22f+inward*.13f,.52f*weight);
            Aim(4,2,along+inward*.12f,.52f*weight);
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
