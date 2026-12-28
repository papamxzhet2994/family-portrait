using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;
using static FamilyPortrait.Enemies.UninvitedProps;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage04BossEncounter
    {
        // Called after the skin is posed so the sleeve follows this frame's wrist.
        private void DrawGuest()
        {
            if (attack<0 && !figures[0].Active && !figures[1].Active)
            {
                guestArt?.Clear();
                return;
            }
            guestArt ??= new BossCueMesh(transform,"Uninvited / hands and latch",castShadows:true);
            var f=guestArt.Begin();
            float age=clock-startAttack;
            if (attack==Knocks) DrawKnocks(f,age);
            else if (attack==DoorChain) DrawKeySwing(f,age);
            else if (attack is SleeveGrab or Clap) DrawArms(f,age);
            else if (attack==Procession) DrawProcession(f,age);
            else if (attack==0)
            {
                if (rushing)
                {
                    float progress=Mathf.Clamp01((clock-rushStart)/RushDuration);
                    for (int i=0;i<CombatVisuals.Details(14,3);i++)
                    {
                        float u=Mathf.Repeat(i*.37f+progress*2.7f,1);
                        var p=Vector3.Lerp(body.position,rushFrom,.76f*u)+body.right*((i%2==0?1:-1)*(.36f+u*.44f));
                        float r=.076f*(1-u);
                        f.Chip(p+Vector3.up*(.06f+1.68f*u*(1-u)),body.right*r,Vector3.up*r,
                            body.forward*(r*2.4f),Sleeve,Brass);
                    }
                }
                if (impact && hasFollow)
                {
                    float time=clock-followAt;
                    float open=FoeRig.Ease(-.56f,-.21f,time)*(1-FoeRig.Ease(.035f,.16f,time));
                    var from=rig is UninvitedSkin rear ? rear.BackHand : body.position+Vector3.up*2.7f;
                    var down=body.position+facing*.46f;
                    var raised=body.position+Vector3.up*3.3f+facing*.85f;
                    var fist=Vector3.Lerp(Vector3.Lerp(from,raised,open),down+Vector3.up*.51f,
                        FoeRig.Ease(-.22f,0,time));
                    f.Arc(from,raised,fist,.25f*open,Sleeve,Skin);
                    Hand(f,fist,Vector3.down,body.right,.74f*open,1,1);
                    if (time>=0) f.Debris(down,time/.18f,1.48f,.65f,.11f,3.98f,CombatVisuals.Details(19,3),Sleeve,Nail,down.y);
                }
            }
            for (int i=0;i<figures.Length;i++)
            {
                var figure=figures[i];
                if (!figure.Active) continue;
                float live=clock-figure.Start, left=figure.End-clock;
                float jump=Mathf.Clamp01(live/.3f);
                float load=1-Mathf.Clamp01((left-.78f)/.32f);
                var from=rig is UninvitedSkin skin ? skin.Wrist(i==0 ? -1 : 1).position : figure.Origin;
                var p=Vector3.Lerp(from,CrawlerAt(figure,clock),jump)+Vector3.up*(2.45f*jump*(1-jump));
                minions[i] ??= Stage04BossMinionArt.Build(transform,variant);
                minions[i].Pose(p,Direction(figure.Position,figure.Target),live,
                    figure.Fired ? 0f : load,1f-Mathf.Clamp01(left/.18f));
            }
            guestArt.Upload();
        }
    }
}
