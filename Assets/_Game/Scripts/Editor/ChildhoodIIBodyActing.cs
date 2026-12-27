using UnityEditor;
using UnityEngine;
using System;
using System.Linq;
using FamilyPortrait.Enemies;
using Type = FamilyPortrait.Enemies.Stage02Enemy.Archetype;

namespace FamilyPortrait.Editor
{
    // Each performer has its own manually blocked key poses and rhythm, indexed by the existing AI states.
    // These tracks only bind to the model below Visual/Acting root, never the actor or its collider.
    internal static class ChildhoodIIBodyActing
    {
        private static readonly string[] Parts = { "Torso","Head","ArmL","ArmR","LegL","LegR" };
        private enum Performer { Puppet, Hollow, Striker, Receiver, Grudge, Reflection, Doll }
        private readonly struct Pose
        {
            private readonly Vector3 body, torso, head, left, right, leftLeg, rightLeg;
            internal readonly Vector3 Shift;
            internal Pose(Vector3 body,Vector3 shift,Vector3 torso,Vector3 head,
                Vector3 left,Vector3 right,Vector3 leftLeg,Vector3 rightLeg)
            {
                this.body=body; Shift=shift; this.torso=torso; this.head=head;
                this.left=left; this.right=right; this.leftLeg=leftLeg; this.rightLeg=rightLeg;
            }
            internal Vector3 Angle(int index)=>index switch
                {0=>torso,1=>head,2=>left,3=>right,4=>leftLeg,5=>rightLeg,_=>body};
        }

        private readonly struct Beat
        {
            internal readonly float At;
            internal readonly Pose Pose;
            internal readonly bool Hold;
            internal Beat(float at,Pose pose,bool hold) {At=at;Pose=pose;Hold=hold;}
        }

        internal static void Write(AnimationClip clip,Transform visual,Transform stage,Type type,string state,float duration)
        {
            foreach(Transform actor in stage)
            {
                var performer=type switch
                {
                    Type.Puppet=>Performer.Puppet, Type.Hollow=>Performer.Hollow,
                    Type.Twins=>actor.name=="TwinRight"?Performer.Receiver:Performer.Striker,
                    Type.Grudge=>Performer.Grudge, Type.Reflection=>Performer.Reflection, _=>Performer.Doll,
                };
                Beat[] beats=state switch
                {
                    "Chase" or "Reposition"=>Walk(performer),
                    "Telegraph" or "Attack" or "Recovery"=>Action(performer,state),
                    _=>Still(performer,state),
                };
                WritePart(actor,-1);
                for(int i=0;i<Parts.Length;i++)
                {
                    var joint=actor.Find(Parts[i]);
                    if(joint!=null)WritePart(joint,i);
                }

                void WritePart(Transform joint,int slot)
                {
                    string path=AnimationUtility.CalculateTransformPath(joint,visual);
                    Vector3 rest=joint.localEulerAngles, origin=joint.localPosition;
                    for(int axis=0;axis<3;axis++)
                    {
                        int a=axis;
                        string suffix=axis==0?".x":axis==1?".y":".z";
                        float angle=Mathf.DeltaAngle(0f,rest[a]);
                        Bind("localEulerAnglesRaw"+suffix,beat=>angle+beat.Pose.Angle(slot)[a]);
                        if(slot<0)Bind("m_LocalPosition"+suffix,beat=>origin[a]+beat.Pose.Shift[a]);
                    }

                    void Bind(string property,Func<Beat,float> value)
                    {
                        var curve=new AnimationCurve(beats.Select(beat=>new Keyframe(beat.At*duration,value(beat))).ToArray());
                        for(int k=0;k<beats.Length;k++)
                        {
                            AnimationUtility.SetKeyLeftTangentMode(curve,k,AnimationUtility.TangentMode.ClampedAuto);
                            AnimationUtility.SetKeyRightTangentMode(curve,k,
                                performer==Performer.Doll && beats[k].Hold && k<beats.Length-1
                                    ? AnimationUtility.TangentMode.Constant : AnimationUtility.TangentMode.ClampedAuto);
                        }
                        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),property),curve);
                    }
                }
            }
        }

        private static Vector3 V(float x=0,float y=0,float z=0)=>new(x,y,z);
        private static Pose P(Vector3 body=default,Vector3 shift=default,Vector3 torso=default,Vector3 head=default,
            Vector3 l=default,Vector3 r=default,Vector3 ll=default,Vector3 rl=default)
            =>new(body,shift,torso,head,l,r,ll,rl);
        private static Beat K(float at,Pose pose,bool hold=false)=>new(at,pose,hold);

        private static Pose Rest(Performer p)=>p switch
        {
            Performer.Puppet=>P(V(0,-5,-9), torso:V(-4,7,5),head:V(9,-13,15),l:V(-11,0,-12),r:V(2,0,9),ll:V(-6),rl:V(8)),
            Performer.Hollow=>P(V(-9,0,0),torso:V(-8),head:V(-7),l:V(5,0,-8),r:V(5,0,8),ll:V(4),rl:V(4)),
            Performer.Striker=>P(V(15,-9,4),V(-.03f,-.044f,.018f),V(8),V(-11),V(-27,0,-17),V(12,0,9),V(-14),V(7)),
            Performer.Receiver=>P(V(-9,13,-8),head:V(-8,-16),l:V(1,0,-14),r:V(-34,4,16),ll:V(3),rl:V(-8)),
            Performer.Grudge=>P(V(20,0,-2),V(0,-.074f,.048f),V(8),V(-14),V(-28,0,-12),V(-24,0,12),V(-14),V(-14)),
            Performer.Reflection=>P(V(0,0,-3),head:V(-3,4,9),l:V(-6,0,-4),r:V(6,0,7),ll:V(6),rl:V(-6)),
            _=>P(V(3,0,13),V(0,-.016f,0),V(-6),V(7,0,-18),V(-12,0,-24),V(-2,0,29),V(-17),V(-11))
        };

        private static Beat[] Walk(Performer p)
        {
            var idle=Rest(p);
            switch(p)
            {
                case Performer.Puppet:
                    return new[]{K(0,idle,true),K(.15f,P(V(-6,8,15),V(.037f,.031f,0),V(5,-16),V(9,11,-14),
                            V(19,0,-7),V(-37,0,19),V(-43),V(23)),true),
                        K(.42f,P(V(13,0,5),head:V(-8),l:V(-11,0,-15),r:V(-18,0,10),ll:V(14),rl:V(-13))),
                        K(.57f,P(V(-10,-8,-16),V(-.04f,.035f,0),V(-5,17),V(17,-8,14),V(-30,0,-24),V(17,0,13),V(24),V(-44)),true),
                        K(.81f,P(V(10,0,-3),head:V(-10),l:V(-18,0,-12),r:V(-8,0,14),ll:V(-9),rl:V(16))),K(1,idle)};
                case Performer.Hollow:
                    return new[]{K(0,idle),K(.29f,P(V(-10,1,1.4f),V(.017f,.008f,0),V(-7),V(-9,0,-1),
                            V(8,0,-10),V(1,0,11),V(-18),V(12))),
                        K(.70f,P(V(-9,-1,-1.7f),V(-.015f,.008f,0),V(-8),V(-6,0,1),
                            V(1,0,-10),V(8,0,11),V(12),V(-18))),K(1,idle)};
                case Performer.Striker:
                    return new[]{K(0,idle),K(.13f,P(V(23,-15,13),V(-.065f,-.075f,.045f),V(7),V(-17),V(-54,0,-12),V(31,0,10),V(-29),V(19))),
                        K(.48f,P(V(12,8,-9),V(.017f,-.027f,.009f),V(6),V(-7),V(-15,0,-12),V(-43,0,9),V(21),V(-35))),
                        K(.76f,P(V(18,-6,9),V(-.04f,-.063f,.032f),V(13),V(-16),V(-41,0,-15),V(19,0,5),V(-38),V(10))),K(1,idle)};
                case Performer.Receiver:
                    return new[]{K(0,idle),K(.31f,P(V(-9,17,-15),V(.047f,.016f,0),V(-2),V(-8,-18,8),
                            V(-7,0,-20),V(-37,0,22),V(-16,0,7),V(13,0,14))),
                        K(.79f,P(V(-5,12,2),V(-.02f,.009f,0),V(-3),V(-8,-16,-7),
                            V(11,0,-13),V(-31,0,19),V(14,0,-7),V(-18,0,-10))),K(1,idle)};
                case Performer.Grudge:
                    return new[]{K(0,idle),K(.14f,P(V(26,-6,13),V(-.071f,-.117f,.042f),V(17),V(-20),V(-41,0,-17),V(-23,0,11),V(-35),V(6))),
                        K(.38f,P(V(16,0,9),V(-.055f,-.06f,.022f),V(10),V(-13),V(-36,0,-13),V(-25,0,11),V(-20),V(-11)),true),
                        K(.63f,P(V(26,6,-13),V(.072f,-.117f,.043f),V(17),V(-20),V(-23,0,-12),V(-43,0,17),V(4),V(-36))),
                        K(.88f,P(V(17,1,-7),V(.052f,-.061f,.023f),V(10),V(-13),V(-27,0,-12),V(-36,0,15),V(-10),V(-24))),K(1,idle)};
                case Performer.Reflection:
                    return new[]{K(0,idle),K(.22f,P(V(3,-10,-4),head:V(-6,16,10),l:V(19,0,-7),r:V(-23,0,7),ll:V(-27),rl:V(23))),
                        K(.39f,P(V(2,11,3),head:V(-7,-16,11),l:V(20,0,-7),r:V(-25,0,7),ll:V(-17),rl:V(11)),true),
                        K(.58f,P(V(-1,15,-3),head:V(-4,-23,-10),l:V(-29,0,-3),r:V(24,0,7),ll:V(22),rl:V(-28))),
                        K(.82f,P(V(2,-9,-8),head:V(-4,18,14),l:V(-15,0,-4),r:V(14,0,6),ll:V(15),rl:V(-18))),K(1,idle)};
                default:
                    return new[]{K(0,idle),K(.16f,P(V(-11,0,-22),V(-.04f,-.076f,0),V(-6),V(13,0,17),
                            V(-28,0,-38),V(29,0,38),V(-32,0,-8),V(-28,0,8))),
                        K(.34f,P(V(7,0,19),V(.027f,.047f,0),V(-8),V(3,0,-26),V(18,0,-31),V(-20,0,32),V(20),V(31))),
                        K(.62f,P(V(-7,0,26),V(.04f,-.059f,0),V(10),V(8,0,-21),V(21,0,-37),V(-26,0,40),V(-33),V(-30))),
                        K(.83f,P(V(9,0,-17),V(-.03f,.031f,0),V(-7),V(-2,0,24),V(-22,0,-23),V(24,0,29),V(32),V(17))),K(1,idle)};
            }
        }

        private static Beat[] Action(Performer p,string phase)
        {
            Pose idle=Rest(p);
            switch(p)
            {
                case Performer.Puppet:
                {
                    var pulled=P(V(-12,23,-25),V(-.015f,.102f,-.044f),V(-6,19,14),V(14,-31,17),
                        V(19,0,-53),V(-68,0,47),V(-19,0,-9),V(10,0,8));
                    var cut=P(V(17,-37,14),V(.059f,-.017f,.074f),V(5,-16,-7),V(-9,33,-12),
                        V(-91,0,-35),V(37,0,20),V(-16),V(21));
                    var loose=P(V(21,-12,-9),V(0,-.074f,.024f),V(15,9),V(29,-14,20),
                        V(-27,0,-19),V(3,0,6),V(-9),V(7));
                    return phase=="Telegraph"?new[]{K(0,idle,true),K(.23f,P(V(-2,16,-14),head:V(11,14,-20),l:V(0,0,-39),r:V(-49,0,35)),true),
                        K(.54f,pulled,true),K(1,pulled)}:
                        phase=="Attack"?new[]{K(0,pulled,true),K(.13f,cut,true),K(.37f,P(V(3,-21,-19),V(-.055f,.017f,.064f),
                        V(-7,-12),V(-4,15,12),V(-38,0,-46),V(-66,0,41),V(9),V(-15))),K(.71f,loose),K(1,loose)}:
                        new[]{K(0,loose,true),K(.32f,P(V(-10,6,12),V(.022f,.049f,0),V(-6,6),V(5,-7,-13),V(-8,0,-25),V(-11,0,22))),
                            K(.61f,idle,true),K(1,idle)};
                }
                case Performer.Hollow:
                {
                    var aim=P(V(-13,0,0), torso:V(-12),head:V(-26,0,0),l:V(14,0,-17),r:V(14,0,17),ll:V(5),rl:V(5));
                    var expel=P(V(-6,0,0),V(0,.026f,-.047f),V(11),V(-39),V(40,0,-14),V(40,0,14),V(4),V(4));
                    return phase=="Telegraph"?new[]{K(0,idle),K(.32f,aim,true),K(1,aim)}:
                        phase=="Attack"?new[]{K(0,aim,true),K(.16f,expel),K(.34f,P(V(-14,0,0),head:V(-28),l:V(34,0,-17),r:V(34,0,17))),
                            K(.63f,aim,true),K(1,aim)}:new[]{K(0,aim,true),K(.56f,aim),K(1,idle)};
                }
                case Performer.Striker:
                {
                    var load=P(V(21,27,-14),V(-.071f,-.105f,0),V(18,18),V(-22,-29,7),
                        V(36,-10,-21),V(-40,0,31),V(-33,0,-5),V(14,0,8));
                    var hook=P(V(27,-32,23),V(.052f,-.083f,.102f),V(17,-12,7),V(-20,25,-14),
                        V(-110,37,-12),V(25,0,27),V(-29),V(12));
                    var crouch=P(V(32,-10,13),V(.017f,-.114f,.041f),V(15),V(-24),V(-53,12,-16),V(-13,0,9),V(-29),V(-13));
                    return phase=="Telegraph"?new[]{K(0,idle),K(.26f,crouch),K(.83f,load),K(1,load)}:
                        phase=="Attack"?new[]{K(0,load),K(.18f,hook),K(.52f,P(V(29,-16,11),V(.033f,-.103f,.07f),
                            V(19,-12),V(-16),V(-73,20,-13),V(17,0,12),V(-30),V(10))),K(.88f,crouch),K(1,crouch)}:
                        new[]{K(0,crouch,true),K(.40f,crouch),K(1,idle)};
                }
                case Performer.Receiver:
                {
                    var aim=P(V(-11,-17,-11),V(.031f,0,-.02f),V(-7,-15),V(-13,20,7),
                        V(4,0,-26),V(-81,-12,3),V(7),V(-12));
                    var kick=P(V(-29,-9,-18),V(.059f,.033f,-.083f),V(-9,7),V(15,13,9),
                        V(-6,0,-38),V(-110,0,14),V(-12),V(15));
                    return phase=="Telegraph"?new[]{K(0,idle,true),K(.22f,P(V(-9,-7,-9),head:V(-15,8,7),r:V(-62,-4,12))),
                        K(.64f,aim,true),K(1,aim)}:
                        phase=="Attack"?new[]{K(0,aim,true),K(.13f,kick),K(.28f,aim),K(.49f,P(V(-13,8,-12),
                            head:V(3,-7,11),r:V(-61,0,17),l:V(4,0,-27))),K(1,idle)}:
                        new[]{K(0,idle),K(.36f,P(V(-8,21,-4),head:V(-11,-22,13),r:V(-41,5,21))),K(1,idle)};
                }
                case Performer.Grudge:
                {
                    var crouch=P(V(34,0,-2),V(0,-.19f,.032f),V(18),V(-23),V(-25,0,-20),V(-29,0,20),V(-31),V(-31));
                    var heft=P(V(-12,4,0),V(0,-.052f,-.045f),V(-10),V(7),V(-127,0,-24),V(-117,0,24),V(-13),V(-13));
                    var slam=P(V(37,0,3),V(0,-.15f,.085f),V(15),V(-27),V(-45,0,-19),V(-45,0,20),V(-28),V(-27));
                    return phase=="Telegraph"?new[]{K(0,idle),K(.42f,crouch,true),K(.68f,crouch),K(.94f,heft),K(1,heft)}:
                        phase=="Attack"?new[]{K(0,heft),K(.13f,heft),K(.29f,slam,true),K(.62f,slam),K(1,crouch)}:
                        new[]{K(0,crouch,true),K(.48f,crouch),K(.77f,P(V(19,-6,9),V(-.03f,-.097f,.026f),
                            head:V(-22,5),l:V(-39,0,-16),r:V(-17,0,13),ll:V(-21),rl:V(-13))),K(1,idle)};
                }
                case Performer.Reflection:
                {
                    var copied=P(V(-8,-28,3),V(.029f,0,.001f),V(-4,-9),V(-12,34,-8),V(-24,0,-21),V(-19,0,9),V(-11),V(11));
                    var wrong=P(V(4,23,-7),V(-.029f,.021f,0),V(5,13),V(-29,-36,12),V(11,0,-20),V(-26,0,19),V(4),V(-12));
                    var over=P(V(-19,26,10),V(-.028f,.03f,-.041f),V(9,21),V(-37,-31,10),V(-11,0,-27),V(14,0,24),V(-11),V(15));
                    return phase=="Telegraph"?new[]{K(0,idle,true),K(.25f,copied,true),K(.52f,wrong,true),K(1,wrong)}:
                        phase=="Attack"?new[]{K(0,wrong,true),K(.15f,over,true),K(.33f,over),K(.54f,copied,true),K(.83f,wrong),K(1,idle)}:
                        new[]{K(0,idle,true),K(.33f,wrong,true),K(.49f,copied,true),K(.66f,idle),K(1,idle)};
                }
                default:
                {
                    var wind=P(V(17,9,-14),V(0,-.108f,-.031f),V(11,13),V(12,-5,26),V(-48,0,-43),V(-23,0,38),
                        V(-45,0,-7),V(-41,0,9));
                    var spin=P(V(3,-53,18),V(.014f,.056f,.008f),V(-8,-13),V(16,35,-22),V(-21,0,-52),V(29,0,43),
                        V(18,0,-17),V(24,0,16));
                    var landed=P(V(13,2,24),V(.018f,-.079f,.022f),V(7),V(-2,14,-33),V(-49,0,-27),V(-34,0,42),V(-30),V(-43));
                    return phase=="Telegraph"?new[]{K(0,idle),K(.37f,wind,true),K(.72f,wind),K(1,wind)}:
                        phase=="Attack"?new[]{K(0,wind),K(.28f,spin),K(.53f,P(V(2,34,-14),V(-.03f,.043f,0),V(4,21),
                            V(16,-27,22),V(23,0,-50),V(-29,0,46),V(26,0,-12),V(32,0,9))),K(.82f,landed),K(1,landed)}:
                        new[]{K(0,landed),K(.19f,P(V(-4,-9,-21),V(-.012f,.02f,0),V(-9),V(16,9,24),
                            V(-2,0,-33),V(6,0,35),V(10),V(22))),K(.51f,idle),K(1,idle)};
                }
            }
        }

        private static Beat[] Still(Performer p,string state)
        {
            Pose idle=Rest(p);
            Pose tense=p switch
            {
                Performer.Puppet=>P(V(-9,8,7),V(0,.041f,0),V(-8),V(17,-18,-21),V(5,0,-28),V(-26,0,29),V(-6),V(8)),
                Performer.Hollow=>P(V(-9,0,0),torso:V(-10),head:V(-13),l:V(5,0,-8),r:V(5,0,8),ll:V(4),rl:V(4)),
                Performer.Striker=>P(V(22,-12,9),V(-.041f,-.076f,.027f),V(14),V(-19),V(-46,0,-26),V(12,0,12),V(-23),V(9)),
                Performer.Receiver=>P(V(-14,12,-11),head:V(-16,-19,8),l:V(9,0,-18),r:V(-43,-9,24),ll:V(3),rl:V(-8)),
                Performer.Grudge=>P(V(24,0,-4),V(0,-.106f,.05f),V(14),V(-17),V(-37,0,-13),V(-29,0,14),V(-23),V(-22)),
                Performer.Reflection=>P(V(0,7,5),head:V(7,-14,-8),l:V(-10,0,-9),r:V(9,0,8),ll:V(6),rl:V(-6)),
                _=>P(V(8,0,-16),V(0,-.038f,0),V(4),V(13,0,27),V(-23,0,-34),V(-7,0,38),V(-23),V(-21))
            };
            if(state=="Idle")
                return p is Performer.Puppet or Performer.Reflection?
                    new[]{K(0,idle,true),K(.36f,tense,true),K(.60f,idle,true),K(1,idle)}:
                    new[]{K(0,idle),K(p==Performer.Grudge?.67f:.52f,tense),K(1,idle)};
            Pose recoil=p switch
            {
                Performer.Puppet=>P(V(-14,8,-33),V(0,-.03f,0),V(-6),V(26,16,16),V(23,0,-38),V(7,0,19),V(-8),V(20)),
                Performer.Hollow=>P(V(-18,0,3),V(0,-.03f,-.04f),V(5),V(19,0,-17),V(6,0,-14),V(4,0,14),V(4),V(4)),
                Performer.Striker=>P(V(29,-22,13),V(.05f,-.085f,0),V(13),V(-10,5),V(-52,0,-30),V(-19,0,15),V(-23),V(12)),
                Performer.Receiver=>P(V(-25,-14,-19),V(.046f,-.022f,-.07f),V(-8),V(11,14,9),V(-30,0,-32),V(-20,0,27),V(5),V(-15)),
                Performer.Grudge=>P(V(21,8,-8),V(-.021f,-.126f,.029f),V(9),V(-12,13,-8),V(-40,0,-14),V(-19,0,9),V(-24),V(-18)),
                Performer.Reflection=>P(V(-11,-25,-7),V(.023f,-.034f,-.04f),V(-9),V(10,27,19),V(-21,0,-18),V(-23,0,25),V(-13),V(9)),
                _=>P(V(-11,0,31),V(.03f,-.039f,0),V(-9),V(17,0,-39),V(-32,0,-47),V(-17,0,50),V(-24),V(-28))
            };
            if(state=="Hurt")
                return new[]{K(0,idle),K(p==Performer.Grudge?.34f:.16f,recoil),K(.53f,tense),K(1,idle)};
            if(state=="Spawn")
                return new[]{K(0,P(V(17,0,p==Performer.Doll?-22f:9),V(0,-.116f,0),
                    head:V(18),l:V(12,0,-12),r:V(12,0,14),ll:V(-25),rl:V(-26))),
                    K(p==Performer.Puppet?.27f:.49f,tense),K(1,idle)};

            Pose fallen=p switch
            {
                Performer.Puppet=>P(V(47,25,57),V(0,-.38f,-.04f),V(38,17),V(42,0,-39),V(21,0,-48),V(50,0,38),V(-33),V(37)),
                Performer.Hollow=>P(V(-51,4,-21),V(0,-.34f,-.079f),V(-18),V(-13,0,39),V(8,0,-39),V(13,0,35),V(-19),V(-13)),
                Performer.Striker=>P(V(63,-16,26),V(.06f,-.32f,.11f),V(28,-7),V(-12,-27),V(-30,0,-19),V(29,0,33),V(-41),V(16)),
                Performer.Receiver=>P(V(-29,16,-59),V(-.095f,-.32f,-.05f),V(-21,8),V(17,19),V(15,0,-29),V(-12,0,38),V(13),V(-22)),
                Performer.Grudge=>P(V(58,0,-7),V(0,-.39f,.075f),V(26),V(19),V(-29,0,-20),V(-24,0,22),V(-44),V(-37)),
                Performer.Reflection=>P(V(7,-42,-67),V(-.04f,-.29f,-.08f),V(-11,28),V(18,34,-26),V(23,0,-19),V(-50,0,15),V(30),V(-37)),
                _=>P(V(17,31,66),V(.066f,-.28f,0),V(10,26),V(13,-27,-25),V(-31,0,-47),V(14,0,51),V(-49),V(-28))
            };
            return p==Performer.Grudge?
                new[]{K(0,idle,true),K(.21f,tense),K(.73f,fallen,true),K(1,fallen)}:
                new[]{K(0,idle),K(p==Performer.Puppet?.12f:.29f,recoil),K(.75f,fallen),K(1,fallen)};
        }
    }
}
