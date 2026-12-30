using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    internal sealed partial class AlbumRig
    {
        readonly List<ExpressionKeys> expressions = new();
        Vector3 viewDirection;
        Vector2 eyeOffset;
        float closure;
        AdamSpeechShapes.Pose articulation;

        // Sample after the body and the current syllable, even on a silent listener.
        // Every channel is rewritten, including zeroes, on a backwards seek.
        internal void React(float smile=0, float concern=0, float knit=0, float lift=0,
            float press=0, float narrow=0, float shut=0, float nod=0, float tilt=0,
            float glanceX=0, float glanceY=0)
        {
            eyeOffset=new Vector2(glanceX,glanceY);
            accent*=Quaternion.Euler(nod,0,tilt);
            closure=Mathf.Clamp01(Mathf.Max(closure,Mathf.Max(shut,(Eyes?.20f:.36f)*narrow)));
            foreach(var f in faces)
                if(f.blink>=0)f.mesh.SetBlendShapeWeight(f.blink,100*closure);
            foreach(var keys in expressions)
                keys.Apply(smile,concern,knit,lift,press,narrow,articulation);
        }

        sealed class ExpressionKeys
        {
            readonly SkinnedMeshRenderer skin;
            readonly int smile,concern,knit,lift,press,round,spread,hurt;
            readonly bool adam;

            internal ExpressionKeys(SkinnedMeshRenderer skin)
            {
                this.skin=skin;
                int Key(string name)=>skin.sharedMesh.GetBlendShapeIndex(name);
                adam=Key("Mouth_Smile")>=0;
                smile=Key(adam?"Mouth_Smile":"Album Smile");
                concern=Key(adam?"Concern":"Album Concern");
                knit=Key(adam?"Anger":"Album Knit");
                lift=Key(adam?"Fear":"Album Lift");
                press=Key(adam?"Viseme_MBP":"Album Press");
                round=Key("Album Round");
                spread=Key("Album Spread");
                hurt=Key("Hurt");
            }

            void Set(int index,float weight)
            {
                if(index>=0)skin.SetBlendShapeWeight(index,100*Mathf.Clamp01(weight));
            }

            internal void Apply(float warmth,float worry,float frown,float surprise,float tension,float narrow,
                AdamSpeechShapes.Pose voice)
            {
                float open=(voice.Weight(0)+voice.Weight(1)+voice.Weight(2)+voice.Weight(3))*.01f;
                float closed=voice.Weight(4)*.01f;
                float quiet=1-Mathf.Clamp01(open*1.5f+closed+voice.Weight(5)*.01f);
                Set(smile,warmth*(1-.5f*closed));
                if(adam)
                {
                    // Adam's authored expressions already include portions of OH, MBP and EE.
                    Set(concern,Mathf.Max(skin.GetBlendShapeWeight(concern)*.01f,worry));
                    Set(knit,frown*(.21f+.42f*quiet));
                    Set(lift,surprise*(.32f+.48f*quiet));
                    Set(hurt,narrow*(.11f+.27f*quiet));
                    Set(press,Mathf.Max(closed,.53f*tension*quiet*(1-frown)));
                    return;
                }
                Set(concern,worry);
                Set(knit,frown);
                Set(lift,surprise);
                Set(press,Mathf.Max(tension*quiet,closed+.005f*voice.Weight(5)));
                Set(round,.008f*voice.Weight(2)+.012f*voice.Weight(3));
                Set(spread,.009f*voice.Weight(1));
            }
        }
    }
}
