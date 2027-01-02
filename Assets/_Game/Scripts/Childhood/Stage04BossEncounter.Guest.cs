using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;
using static FamilyPortrait.Enemies.UninvitedProps;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage04BossEncounter
    {
        internal const int SleeveGrab=1, Procession=2, Clap=4, Knocks=5, DoorChain=6;
        internal const float GrabDuration=1.89f, ProcessionDuration=1.94f, ClapDuration=1.97f;
        internal const float KnockWait=.73f, KnockGap=.67f, KnockDuration=2.64f;
        internal const float SweepStart=.81f, SweepEnd=1.83f, ChainDuration=2.38f;
        private const float KnuckleRadius=.84f;
        private bool GuestSpecial => variant==2 && (attack is SleeveGrab or Procession or Clap or Knocks or DoorChain);
        private readonly Vector3[] knockSites=new Vector3[3];
        private int announced, struck, swingSide;
        private float chainReach;
        private BossCueMesh guestArt;
        private Quaternion guestTurnFrom;

        private void PlanGuestSpecial()
        {
            announced=struck=0;
            landedContact=false;
            swingSide=(sequence&1)==0 ? 1 : -1;
            chainReach=Mathf.Clamp(Flat(actor.position-attackPoint).magnitude,2.85f,5.25f);
            if (attack==Knocks)
            {
                // Commit to a single three-beat pattern. No new aim between knocks.
                var side=Vector3.Cross(Vector3.up,facing)*swingSide;
                knockSites[0]=Clamp(actor.position,.7f);
                knockSites[1]=Clamp(knockSites[0]+side*1.95f+facing*.52f,.7f);
                knockSites[2]=Clamp(knockSites[0]-side*1.95f+facing*.52f,.7f);
                announced=1;
            }
        }

        private Vector3 KeyPosition(float age)
        {
            float swing=Ease(SweepStart,SweepEnd,age);
            var radial=Quaternion.AngleAxis(swingSide*Mathf.Lerp(-78f,78f,swing),Vector3.up)*facing;
            var end=ArenaEnd(attackPoint,radial,chainReach);
            // The key rides up when the chain would run into the wall.
            float high=1f-Ease(2f,2.76f,Flat(end-attackPoint).magnitude);
            return end+Vector3.up*(.47f+high*2.15f+.18f*Mathf.Cos(swing*2*Mathf.PI));
        }

        private void TickGuestSpecial(float dt)
        {
            float age=clock-startAttack;
            if (attack==SleeveGrab || attack==Clap)
                TickArms(age,dt);
            else if (attack==Procession)
                ReleaseProcession(age);
            else if (attack==Knocks)
            {
                while (announced<3 && age>=announced*KnockGap)
                {
                    Stage04BossAudio.Play(2,1,Knocks,body.position+Vector3.up*(1f+.24f*announced));
                    announced++;
                }
                while (struck<announced && age>=KnockWait+struck*KnockGap)
                {
                    Vector3 p=knockSites[struck++];
                    impact=true;
                    Stage04BossAudio.Play(2,2,Knocks,p);
                    cameraFeedback?.Shake(struck==3 ? .10f : .054f);
                    if (Flat(actor.position-p).sqrMagnitude<=KnuckleRadius*KnuckleRadius)
                        GuestContact(p,Direction(p,actor.position));
                }
            }
            else
            {
                if (!impact && age>=SweepStart)
                {
                    impact=true;
                    Stage04BossAudio.Play(2,2,DoorChain,KeyPosition(SweepStart));
                }
                if (!landedContact && age>=SweepStart && age-dt<=SweepEnd)
                    SweepKey(Mathf.Max(SweepStart,age-dt),Mathf.Min(SweepEnd,age));
                if (struck==0 && age>=SweepEnd)
                {
                    struck=1;
                    cameraFeedback?.Shake(.075f);
                    Stage04BossAudio.Play(2,2,Knocks,KeyPosition(SweepEnd));
                }
            }
            if (age<attackDuration) return;
            attack=-1;
            nextAttack=clock+Mathf.Max(.70f,RecoveryWindow(variant,phase,HardPatterns)*TacticalRecovery);
        }

        private void SweepKey(float start,float end)
        {
            int steps=Mathf.Max(1,Mathf.CeilToInt((end-start)*90f));
            var a=KeyPosition(start);
            for (int j=1;j<=steps;j++)
            {
                var b=KeyPosition(Mathf.Lerp(start,end,(float)j/steps));
                if (Mathf.Min(a.y,b.y)<attackPoint.y+1.65f && TouchesAttack(actor.position,a,b,.94f))
                {
                    var tangent=Vector3.Cross(Vector3.up,Direction(attackPoint,b))*swingSide;
                    GuestContact(b,tangent);
                    if (landedContact) return;
                }
                a=b;
            }
        }

        private void GuestContact(Vector3 p,Vector3 force)
        {
            if (landedContact) return;
            var probe=Flat(p)+Vector3.up*(attackPoint.y+.68f);
            if (!ClearPath(probe,actor.position+Vector3.up*.68f,.04f)) return;
            landedContact=true;
            Vector3 incoming=attack==SleeveGrab ? facing : force;
            actorHealth.ApplyDirectedDamage(1f,force*3.1f,body.gameObject,incoming);
            cameraFeedback?.Shake(.079f);
        }

        private void DrawKnocks(AttackSolids f,float age)
        {
            for (int i=0;i<announced;i++)
            {
                float t=age-i*KnockGap-KnockWait;
                if (t>.55f) continue;
                var site=knockSites[i];
                float lift=Ease(-KnockWait,-.26f,t);
                float strike=Ease(-.27f,.01f,t);
                float size=Ease(-KnockWait,-.49f,t)*(1-Ease(.19f,.55f,t));
                var side=Vector3.Cross(Vector3.up,facing);
                var from=rig is UninvitedSkin skin ? skin.BackHand : attackPoint+Vector3.up*2.35f;
                var top=site+Vector3.up*3.18f;
                var palm=Vector3.Lerp(from,top,lift)+Vector3.up*(2.3f*lift*(1-lift));
                palm=Vector3.Lerp(palm,site+Vector3.up*(.45f+.31f*Ease(.08f,.52f,t)),strike);
                Hand(f,palm,Vector3.down,side,.63f*size,Ease(-.47f,-.15f,t),i==1 ? -1 : 1);
                if (t>=0) f.Debris(site,t/.55f,1.08f,1.13f,.106f,1.12f*i,CombatVisuals.Details(16,3),Sleeve,Nail,site.y);
            }
        }

        private void DrawKeySwing(AttackSolids f,float age)
        {
            var palm=rig is UninvitedSkin skin ? skin.Wrist(swingSide).position :
                body.position+Vector3.up*1.52f;
            float take=Ease(.02f,.36f,age)*(1-Ease(SweepEnd+.32f,ChainDuration,age));
            float taut=Ease(.24f,SweepStart,age)*(1-Ease(SweepEnd+.08f,ChainDuration,age));
            var head=KeyPosition(age);
            var radial=Direction(attackPoint,head);
            var tangent=Vector3.Cross(Vector3.up,radial)*swingSide;
            var key=Vector3.Lerp(palm+radial*.37f,head,taut)+Vector3.up*(4f*taut*(1-taut));
            var middle=Vector3.Lerp(palm,key,.51f)+Vector3.up*(taut*2.25f-.46f)
                -tangent*(.82f*taut*Mathf.Sin(Mathf.PI*Ease(SweepStart,SweepEnd,age)));
            float roll=age*9f;
            var teeth=tangent*Mathf.Cos(roll)+Vector3.up*Mathf.Sin(roll);
            Chain(f,palm,middle,key-radial*(.49f*take),take);
            Key(f,key,radial,teeth,take*1.19f);
            if (age>SweepStart && age<SweepEnd && head.y<attackPoint.y+.57f)
            {
                for (int j=0;j<CombatVisuals.Details(11);j++)
                {
                    float t=Mathf.Repeat(age*5.2f+.381f*j,1);
                    var p=KeyPosition(age-.13f*t)+radial*(.28f*t*Mathf.Sin(j*7));
                    p.y=attackPoint.y+.054f+.84f*t*(1-t);
                    float r=.048f*(1-t);
                    f.Chip(p,radial*r,Vector3.up*r,tangent*(r*2.5f),Brass,Nail);
                }
            }
        }
    }
}
