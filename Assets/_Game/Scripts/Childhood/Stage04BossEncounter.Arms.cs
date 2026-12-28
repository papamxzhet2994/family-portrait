using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;
using static FamilyPortrait.Enemies.UninvitedProps;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage04BossEncounter
    {
        private Vector3 crawlerFocus;
        internal const float GripStart=.68f, GripEnd=1.48f, ClapStart=.83f, ClapAt=1.22f;

        // Both the palm mesh and its contact sweep use the same path. A long
        // frame cannot turn the inside of a curved sweep into a damaging chord.
        private Vector3 PalmAt(int sign,float t)
        {
            Vector3 right=Vector3.Cross(Vector3.up,facing)*sign;
            if (attack==Clap)
            {
                float open=Ease(.14f,ClapStart,t);
                float close=Ease(ClapStart,ClapAt,t);
                float span=Mathf.Lerp(.69f,2.95f,open)*(1-close)+.19f*close;
                float reach=Mathf.Lerp(.61f,chainReach*.61f,open)+chainReach*.39f*close;
                return Clamp(attackPoint+right*span+facing*reach,.39f)+
                    Vector3.up*(1.26f+.31f*open-.73f*close);
            }
            float punch=Ease(GripStart,.99f,t);
            float yank=Ease(1.09f,GripEnd,t);
            var elbow=attackPoint+right*(.69f+.48f*Ease(0,.52f,t))+facing*.43f;
            var tip=ArenaEnd(attackPoint,facing,5.13f);
            var p=Vector3.Lerp(elbow,tip,punch)+right*(.31f*Mathf.Sin(punch*Mathf.PI));
            return Clamp(Vector3.Lerp(p,attackPoint+facing*.83f-right*.32f,yank),.36f)+
                Vector3.up*(1.48f+.53f*Ease(.03f,.59f,t)-1.26f*punch+.34f*yank);
        }

        private void TickArms(float age,float dt)
        {
            bool clap=attack==Clap;
            float begin=clap ? ClapStart : GripStart, end=clap ? ClapAt : GripEnd;
            if (!impact && age>=begin)
            {
                impact=true;
                Stage04BossAudio.Play(2,2,attack,body.position);
            }
            if (!landedContact && age>=begin && age-dt<=end)
            {
                float from=Mathf.Max(begin,age-dt), to=Mathf.Min(age,end);
                int steps=Mathf.Max(1,Mathf.CeilToInt((to-from)*90f));
                for (int sign=-1;sign<=1;sign+=2)
                {
                    if (!clap && sign!=swingSide) continue;
                    var a=PalmAt(sign,from);
                    for (int i=1;i<=steps;i++)
                    {
                        var b=PalmAt(sign,Mathf.Lerp(from,to,(float)i/steps));
                        if (TouchesAttack(actor.position,a,b,clap ? 1.14f : .91f) &&
                            ClearPath(attackPoint+RushProbe,Flat(b)+Vector3.up*(attackPoint.y+.68f),.055f))
                            GuestContact(b,clap ? facing : -facing);
                        a=b;
                    }
                }
            }
            if (struck==0 && age>=(clap ? ClapAt : 1.06f))
            {
                struck=1;
                Vector3 p=clap ? PalmAt(1,ClapAt) : PalmAt(swingSide,1.06f);
                Stage04BossAudio.Play(2,2,5,p);
                cameraFeedback?.Shake(clap ? .13f : .063f);
            }
        }

        private void DrawArms(AttackSolids f,float age)
        {
            bool clap=attack==Clap;
            float settle=clap ? Ease(1.32f,ClapDuration,age) : Ease(GripEnd,GrabDuration,age);
            float weight=Ease(.07f,.47f,age)*(1-settle);
            var side=Vector3.Cross(Vector3.up,facing);
            for (int s=-1;s<=1;s+=2)
            {
                if (!clap && s!=swingSide) continue;
                var wrist=rig is UninvitedSkin skin ? skin.Wrist(s).position : body.position+Vector3.up;
                var palm=Vector3.Lerp(PalmAt(s,age),wrist,settle);
                float stretch=clap ? 1-Ease(ClapStart,ClapAt,age) : 1-Ease(GripStart,.99f,age);
                var elbow=(wrist+palm)*.5f+side*(s*(.23f+.71f*stretch))+Vector3.up*(.15f+.61f*stretch);
                var cuff=palm+(elbow-palm).normalized*(weight*.46f);
                f.Arc(wrist,elbow,cuff,.30f*weight,Sleeve,Skin,1,16);
                BossCueMesh.Cord(f,cuff,palm,.22f*weight,Sleeve);
                float close=clap ? .25f*stretch : Ease(.95f,1.12f,age)*(1-Ease(1.4f,1.7f,age));
                var lateral=clap ? Vector3.up*s : side;
                Hand(f,palm,facing,lateral,(clap ? .59f : .46f)*weight,close,s);
            }
            float t=(age-(clap ? ClapAt : 1.06f))/.49f;
            if (t is <0 or >1) return;
            var at=clap ? PalmAt(1,ClapAt)-side*.19f : PalmAt(swingSide,1.06f);
            f.Debris(at,t,clap ? 1.57f : .78f,1.03f,.09f,3.8f,
                CombatVisuals.Details(23,3),Sleeve,Nail,attackPoint.y);
        }

        internal const float FirstHand=.76f, HandInterval=.116f;
        private Vector3 ProcessionAxis(int i) =>
            Quaternion.AngleAxis(WaveHeading((i+4)%7,swingSide),Vector3.up)*facing;

        private void ReleaseProcession(float age)
        {
            while (struck<7 && age>=FirstHand+struck*HandInterval)
            {
                var dir=ProcessionAxis(struck);
                if (struck%3==0) Stage04BossAudio.Play(2,2,2,body.position);
                Fire(attackPoint,ArenaEnd(attackPoint,dir,8.8f),5.5f);
                struck++;
                impact=true;
            }
        }

        private void DrawProcession(AttackSolids f,float age)
        {
            for (int i=struck;i<7;i++)
            {
                var dir=ProcessionAxis(i);
                float appear=Ease(.075f*i,.075f*i+.39f,age);
                float drop=Ease(FirstHand+HandInterval*i-.28f,FirstHand+HandInterval*i,age);
                var from=rig is UninvitedSkin skin ? skin.BackHand : attackPoint+Vector3.up*2.35f;
                var raised=attackPoint+dir*1.03f+Vector3.up*(2.33f+.34f*Mathf.Sin(age*5f+i));
                var palm=Vector3.Lerp(Vector3.Lerp(from,raised,appear),
                    attackPoint+dir*.52f+Vector3.up*.29f,drop);
                Hand(f,palm,dir,Vector3.Cross(Vector3.up,dir),.243f*appear,1-drop,i%2==0?1:-1);
            }
        }

        // Detached hands scuttle into position, then pounce one after the other.
        // No invisible projectile is spawned by the minion while it is in flight.
        private static Vector3 CrawlerAt(Figure figure,float now)
        {
            float t=Ease(figure.End-.78f,figure.End-.18f,now);
            return Vector3.Lerp(figure.Position,figure.Target,t)+Vector3.up*(2.1f*t*(1-t));
        }

        private void TickCrawlers(float dt)
        {
            for (int i=0;i<figures.Length;i++)
            {
                ref Figure fig=ref figures[i];
                if (!fig.Active) continue;
                if (clock>=fig.End-.78f)
                {
                    if (!fig.Fired)
                    {
                        fig.Fired=true;
                        Stage04BossAudio.Play(2,2,3,fig.Position);
                    }
                    var from=CrawlerAt(fig,clock-dt);
                    var to=CrawlerAt(fig,clock);
                    if (clock-dt<fig.End-.18f &&
                        TouchesAttack(actor.position,from,to,.68f) &&
                        ClearPath(fig.Position+RushProbe,to+RushProbe,.045f))
                        GuestContact(to,Direction(fig.Position,fig.Target));
                }
                if (clock<fig.End) continue;
                fig.Active=false;
                minions[i]?.Hide();
            }
        }

        private void HeelDrop()
        {
            Vector3 at=body.position+facing*.46f;
            if (Flat(actor.position-at).sqrMagnitude<1.46f*1.46f)
                GuestContact(at,Direction(at,actor.position));
            cameraFeedback?.Shake(.119f);
            Burst(Flourish.Summon,at,facing,1.25f);
        }
    }
}
