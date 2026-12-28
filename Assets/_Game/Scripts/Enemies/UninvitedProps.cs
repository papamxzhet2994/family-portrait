using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    // All parts share a single dynamic mesh. Axes are expressed in the caller's frame.
    internal static class UninvitedProps
    {
        internal static readonly Color Sleeve = new(.23f,.112f,.103f);
        internal static readonly Color Skin = new(.62f,.35f,.254f);
        internal static readonly Color Nail = new(.96f,.80f,.58f);
        internal static readonly Color Brass = new(.84f,.52f,.18f);
        private static readonly Color Tarnish = new(.32f,.15f,.065f);

        internal static void Hand(AttackSolids f,Vector3 palm,Vector3 reach,Vector3 side,
            float radius,float curl,float handedness)
        {
            if (radius<.005f) return;
            Vector3 x=side*radius, z=reach*radius, y=Vector3.Cross(reach,side)*radius;
            Color bone=CombatVisuals.Hazard(Nail);
            f.Ring(palm-z*1.35f,z,radius*.58f,Sleeve,true,false,.77f);
            f.Ring(palm-z*.75f,z,radius*.69f,Sleeve,false,false,.77f);
            f.Ring(palm-z*.68f,z,radius*.68f,Brass,false,false,.77f);
            f.Ring(palm-z*.55f,z,radius*.48f,Skin,false,false,.68f);
            f.Ring(palm+z*.14f,z,radius*.86f,Skin,false,false,.63f);
            f.Ring(palm+z*.40f,z,radius*.82f,Color.Lerp(Skin,bone,.38f),false,true,.56f);
            for (int j=0;j<4;j++)
            {
                float joint = (j-1.5f)*.41f;
                float length = j==1 ? 1f : j==3 ? .68f : .89f;
                var start = palm+x*joint+z*.22f;
                var knuckle = start+z*(length*(.62f-.33f*curl))+x*(.21f*joint)+y*(.19f+.28f*curl);
                var tip = knuckle+z*(length*(.46f-.81f*curl))-y*(.22f+.59f*curl);
                f.Ring(start,knuckle-start,radius*.22f,Skin,true,false);
                f.Ring(knuckle,knuckle-start,radius*.19f,bone,false,false);
                f.Ring(tip,tip-knuckle,radius*.14f,Skin,false,true);
                f.Chip(tip,x*.13f,y*.085f,(tip-knuckle)*.38f,Skin,bone);
            }
            var thumb = palm-x*(.61f*handedness)-z*.22f;
            f.Arc(thumb,thumb-x*(handedness*.86f)+z*.41f,
                thumb+z*.93f+x*(handedness*curl*.66f)-y*(.2f+.25f*curl),radius*.32f,Skin,bone);
        }

        internal static void Loop(AttackSolids f,Vector3 p,Vector3 x,Vector3 y,float r,int segments)
        {
            for (int j=0;j<=segments;j++)
            {
                float t=j*(Mathf.PI*2/segments);
                float c=Mathf.Cos(t),s=Mathf.Sin(t);
                f.Ring(p+x*c+y*s,y*c-x*s,r,Color.Lerp(Tarnish,Brass,.6f+.35f*s),j==0,j==segments);
            }
        }

        internal static void Chain(AttackSolids f,Vector3 a,Vector3 bend,Vector3 b,float weight)
        {
            if (weight<.02f) return;
            int links = Mathf.Clamp(Mathf.CeilToInt(((bend-a).magnitude+(b-bend).magnitude)*5.5f),4,24);
            for (int i=0;i<links;i++)
            {
                float t=(i+.5f)/links;
                var u=Vector3.Lerp(a,bend,t);
                var v=Vector3.Lerp(bend,b,t);
                var axis=(v-u).normalized;
                var cross=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f ? Vector3.forward : Vector3.up).normalized;
                if ((i&1)!=0) cross=Vector3.Cross(axis,cross);
                Loop(f,Vector3.Lerp(u,v,t),(v-u)*(1.36f/links),cross*(.072f*weight),.025f*weight,10);
            }
        }

        // Bow, rolled collar, shaft and two teeth of an old mortise key.
        internal static void Key(AttackSolids f,Vector3 p,Vector3 forward,Vector3 side,float scale)
        {
            if (scale<=.005f) return;
            var z=forward*scale;
            var x=side*scale;
            var bow=p-z*.28f;
            Loop(f,bow,z*.25f,x*.207f,.059f*scale,20);
            BossCueMesh.Cord(f,p-z*.07f,p+z*.55f,.071f*scale,Brass);
            BossCueMesh.Cord(f,p+z*.025f,p+z*.117f,.106f*scale,Tarnish);
            BossCueMesh.Cord(f,p+z*.04f,p+z*.082f,.112f*scale,Nail);
            for (int j=0;j<2;j++)
            {
                var bit=p+z*(.33f+.152f*j);
                BossCueMesh.Cord(f,bit,bit+x*(.19f+.103f*j),.076f*scale,Brass);
            }
        }
    }
}
