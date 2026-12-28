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
            }
        }
    }
}
