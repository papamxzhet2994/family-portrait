using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    internal sealed partial class BossFinale
    {
        // One recognizable piece survives the explosion. Its resting pose is
        // authored so the broken prop still reads from the overhead camera.
        private void Keepsake(AttackSolids form, float time)
        {
            float t = Mathf.Clamp01(time/.67f);
            float bounce = Mathf.Clamp01((time-.67f)/.25f);
            var toward = Quaternion.Euler(0,32+74*(int)kind,0)*Vector3.forward;
            var end = InRoom(floor+toward*.82f,room,floor.y+.09f);
            var p = Vector3.Lerp(center,end,t);
            p.y += 3.2f*t*(1-t)+.63f*bounce*(1-bounce);
            var q = Quaternion.Euler(360*t,37f+201*t, 22*(1-t)-19f*Mathf.Sin(bounce*Mathf.PI));
            Vector3 x = q*Vector3.right, y = q*Up, z = q*Vector3.forward;
            if (t>=1) form.Bead(end-Up*.075f,x*.44f,z*.26f,.017f,2.1f,Char*.45f,Char*.77f,16);
            switch (kind)
            {
                case Breakup.Plush:
                    // The button trails both broken ends of the seam.
                    Button(form,p,x*.36f,y*.36f,z*.36f,Red,accent);
                    for (int j=-1;j<=1;j+=2)
                    {
                        var tail = p+x*(.74f*j)+z*.43f;
                        form.Arc(p,p+x*j*.53f+y*(.19f+.62f*(1-t)),tail,.042f,accent,Red);
                        form.Arc(tail,tail+z*.44f-x*j*.2f,tail+x*j*.23f+z*.53f,.026f,Red,baseTone);
                    }
                    break;
                case Breakup.Receiver:
                    // Broken two-pin plug and a coil of heavy insulated cable.
                    form.Ring(p-z*.27f,z,.075f,Char,true,false);
                    form.Ring(p-z*.11f,z,.205f,baseTone,false,false,.77f);
                    form.Ring(p+z*.15f,z,.193f,Char,false,true,.74f);
                    for (int j=-1;j<=1;j+=2)
                    {
                        var pin = p+z*.13f+x*(j*.09f);
                        BossCueMesh.Cord(form,pin,pin+z*.28f,.032f,new Color(.87f,.62f,.34f));
                    }
                    var bend = p-x*.55f-z*.51f;
                    form.Arc(p-z*.14f,p-z*.87f+y*.22f,bend,.076f,Char,baseTone);
                    form.Arc(bend,p-x*1.1f+z*.16f,p-x*.78f+z*.72f,.071f,baseTone,Char);
                    break;
                case Breakup.Puppet:
                    // Cross bar with the brass attachments still in it.
                    BossCueMesh.Cord(form,p-x*.75f,p+x*.75f,.081f,baseTone);
                    BossCueMesh.Cord(form,p-z*.41f+y*.06f,p+z*.41f+y*.06f,.089f,baseTone);
                    for (int j=-1;j<=1;j+=2)
                    {
                        var pin = p+x*(j*.64f);
                        BossCueMesh.Cord(form,pin-y*.06f,pin+y*.13f,.051f,accent);
                        form.Arc(pin,pin+z*.48f+x*.18f,pin+z*(.74f*j),.023f,accent,baseTone);
                    }
                    break;
                case Breakup.Mirror:
                    // Split headphones, crooked headband and unplugged lead.
                    for (int j=-1; j<=1; j+=2)
                    {
                        var pad = p+x*(j*.38f);
                        form.Ring(pad-y*.07f,y,.17f,Char,true,false);
                        form.Ring(pad+y*.09f,y,.21f,Red,false,false);
                        form.Ring(pad+y*.13f,y,.14f,Char,false,true);
                        form.Arc(pad,pad+z*.63f,p+z*(.46f+.06f*j),.062f,Char,baseTone);
                    }
                    form.Arc(p-x*.36f,p-z*.8f,p+x*.69f-z*.4f,.019f,Char,baseTone);
                    break;
                default:
                    // The exposed backbone collapses with the ribs still attached.
                    form.Arc(p-z*.53f,p+y*.12f,p+z*.52f,.112f,Red,accent);
                    for (int j=-1;j<=1;j+=2)
                    for (int r=-1;r<=1;r++)
                    {
                        var joint = p+z*(r*.21f);
                        form.Arc(joint,joint+x*j*.53f+y*.45f,joint+x*j*(.53f+r*.11f)-z*.16f,
                            .066f,baseTone,accent,.91f,8);
                    }
                    break;
            }
        }
    }
}
