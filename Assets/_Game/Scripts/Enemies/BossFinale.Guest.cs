using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    internal sealed partial class BossFinale
    {
        private Vector3 collar, grasp, hangingKey;
        private Quaternion keyRotation;

        internal void FollowGuest(Vector3 chest,Vector3 hand)
        {
            collar=chest;
            grasp=hand;
        }

        private void BindGuest(AttackSolids f,float t)
        {
            float show=FoeRig.Ease(.035f,.43f,t);
            float pull=FoeRig.Ease(.31f,.96f,t);
            var front=root.forward;
            var side=root.right;
            float shiver=.028f*Mathf.Sin(69*t)*pull;
            hangingKey=collar+front*(.37f+.24f*pull)+Up*(-.41f+.64f*pull)+side*shiver;
            keyRotation=Quaternion.LookRotation((-Up+front*(.14f+pull*.86f)).normalized,front)*
                Quaternion.AngleAxis(23f*Mathf.Sin(11*t)*(1-pull),Vector3.forward);
            var bow=hangingKey-keyRotation*Vector3.forward*(.38f*show);
            for (int j=-1;j<=1;j+=2)
            {
                var shoulder=collar+side*((.85f-.29f*pull)*j)+Up*(.19f+shiver);
                UninvitedProps.Chain(f,grasp,shoulder-front*.55f+Up*.31f,shoulder,show);
                UninvitedProps.Chain(f,shoulder,shoulder+front*.48f-Up*(.84f*(1-pull)),bow,show);
            }
            UninvitedProps.Key(f,hangingKey,keyRotation*Vector3.forward,keyRotation*Vector3.right,show);
        }

        private void BreakLatch(AttackSolids f,float age)
        {
            float t=Mathf.Clamp01(age/.69f);
            float bounce=Mathf.Clamp01((age-.69f)/.31f);
            var destination=InRoom(floor+root.right*1.27f+root.forward*.83f,room,floor.y+.085f);
            var key=Vector3.Lerp(hangingKey,destination,t*(1.22f-.22f*t))+
                Up*(5.3f*t*(1-t)+.78f*bounce*(1-bounce));
            var rest=Quaternion.LookRotation((root.forward-root.right*.64f).normalized,Up);
            var rotation=Quaternion.Slerp(keyRotation,rest,t)*
                Quaternion.Euler(720*t+18*Mathf.Sin(bounce*Mathf.PI),0,360*t);
            UninvitedProps.Key(f,key,rotation*Vector3.forward,rotation*Vector3.right,1);
            LastReach(f,age,destination);
            for (int i=0;i<CombatVisuals.Details(15,4);i++)
            {
                var radial=Quaternion.AngleAxis(spray[i].x*99-49,Up)*root.right*(i%2==0?1:-1);
                var land=InRoom(floor+radial*(.46f+spray[i].y*1.82f),room,floor.y+.041f);
                float flight=Mathf.Clamp01(age/(.51f+spray[i].x*.39f));
                float hop=Mathf.Clamp01((age-.51f-spray[i].x*.39f)/.18f);
                var from=Vector3.Lerp(collar,grasp,.42f*spray[i].z)+radial*.27f;
                var p=Vector3.Lerp(from,land,flight)+Up*(flight*(1-flight)*(1.3f+2.94f*spray[i].z)+.39f*hop*(1-hop));
                var q=Quaternion.Euler(360*flight,360*spray[i].y+222*flight,360*flight+34*Mathf.Sin(Mathf.PI*hop));
                UninvitedProps.Loop(f,p,q*Vector3.forward*.109f,q*Vector3.right*.062f,.022f,12);
            }
        }

        // The extra hand survives the first shock. It crawls after the key,
        // closes too soon, then drops a few centimetres short of the bow.
        private void LastReach(AttackSolids f,float age,Vector3 destination)
        {
            if (CombatVisuals.Density<=.01f) return;
            Vector3 flat=Vector3.ProjectOnPlane(destination-floor,Up);
            var dir=flat.sqrMagnitude>.04f ? flat.normalized : root.right;
            var side=Vector3.Cross(Up,dir);
            float seize=FoeRig.Beat(age,.48f,.78f,1.12f);
            float drop=FoeRig.Ease(.08f,.48f,age);
            float advance=FoeRig.Ease(.43f,.78f,age);
            float sag=FoeRig.Ease(.79f,1.12f,age);
            var land=InRoom(floor+dir*.46f,room,floor.y+.18f);
            var miss=InRoom(destination-dir*.59f,room,floor.y+.16f);
            var palm=Vector3.Lerp(grasp,land,drop)+Up*(1.63f*drop*(1-drop));
            palm=Vector3.Lerp(palm,miss,advance)+Up*(.28f*seize)-dir*(.17f*sag);
            var heading=Quaternion.AngleAxis(-49*(1-drop)-24*seize,side)*dir;
            UninvitedProps.Hand(f,palm,heading,side,.29f+.064f*seize,.16f+.84f*seize,-1);
        }
    }
}
