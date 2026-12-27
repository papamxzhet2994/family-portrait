using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    // Closed cross-sections share a ring between consecutive samples. No individual
    // renderer, transform, physics body or per-frame allocation for the fragments.
    internal sealed class AttackSolids
    {
        private const int Sides = 6;
        private static Material material;
        internal static Material Finish => material ? material : material = Resources.Load<Material>("FamilyAttack");
        private readonly List<Vector3> vertices;
        private readonly List<Color> colors;
        private readonly List<Vector4> uv;
        internal readonly List<int> Indices;
        internal Matrix4x4 Frame;
        internal float Strength;
        private int last;
        private Vector3 normal;

        internal AttackSolids(List<Vector3> vertices, List<Color> colors, List<Vector4> uv, List<int> indices)
        {
            this.vertices = vertices;
            this.colors = colors;
            this.uv = uv;
            Indices = indices;
        }

        private void Point(Vector3 p, Color color)
        {
            vertices.Add(Frame.MultiplyPoint3x4(p));
            color.a = Strength;
            colors.Add(color);
            uv.Add(Vector4.zero);
        }

        private void Triangle(int a, int b, int c)
        {
            Indices.Add(a);
            Indices.Add(b);
            Indices.Add(c);
        }

        private void Cap(int start, bool reverse)
        {
            for (int i=1; i<Sides-1; i++)
            {
                if (reverse) Triangle(start,start+i+1,start+i);
                else Triangle(start,start+i,start+i+1);
            }
        }

        internal void Ring(Vector3 center, Vector3 tangent, float radius, Color tint,
            bool first, bool end, float thickness = 1f)
        {
            Vector3 axis = tangent.sqrMagnitude < .000001f ? Vector3.forward : tangent.normalized;
            if (first) normal = Mathf.Abs(axis.y) > .91f ? Vector3.right : Vector3.up;
            Vector3 across = Vector3.Cross(normal,axis).normalized;
            if (across.sqrMagnitude < .5f) across = Vector3.Cross(
                Mathf.Abs(axis.y) > .91f ? Vector3.right : Vector3.up,axis).normalized;
            normal = Vector3.Cross(axis,across);
            int start = vertices.Count;
            for (int i=0; i<Sides; i++)
            {
                float a = i * (2f*Mathf.PI/Sides);
                Point(center + radius*(Mathf.Cos(a)*across + thickness*Mathf.Sin(a)*normal),tint);
            }
            if (first) Cap(start,true);
            else for (int i=0; i<Sides; i++)
            {
                int next = (i+1)%Sides;
                Triangle(last+i,last+next,start+i);
                Triangle(start+i,last+next,start+next);
            }
            if (end) Cap(start,false);
            last = start;
        }

        internal void Arc(Vector3 start, Vector3 middle, Vector3 end, float radius, Color root, Color tip,
            float thickness = 1f, int steps = 10)
        {
            for (int i=0; i<=steps; i++)
            {
                float u = (float)i/steps;
                Vector3 a = Vector3.Lerp(start,middle,u), b = Vector3.Lerp(middle,end,u);
                float taper = .12f + .88f*Mathf.Sin(Mathf.PI*u);
                Ring(Vector3.Lerp(a,b,u), b-a, radius*taper, Color.Lerp(root,tip,u),
                    i==0, i==steps, thickness);
            }
        }

        // Axes are half-extents. Offset the ridge so splinters catch different highlights when tumbling.
        internal void Chip(Vector3 p, Vector3 width, Vector3 height, Vector3 length, Color dark, Color light)
        {
            int k = vertices.Count;
            Point(p-width-length*.14f,dark);
            Point(p-height+width*.11f,dark);
            Point(p+width+length*.18f,light);
            Point(p+height-width*.19f,light);
            Point(p-length,dark);
            Point(p+length+height*.31f,light);
            for (int i=0; i<4; i++)
            {
                int next = k+(i+1)%4;
                Triangle(k+4,next,k+i);
                Triangle(k+5,k+i,next);
            }
        }

        // A low, irregular meniscus with a rolled edge. Give the liquid actual
        // thickness and a closed underside, including when seen across a step.
        internal void Bead(Vector3 center, Vector3 along, Vector3 across, float depth, float seed,
            Color rim, Color core, int steps = 18)
        {
            int k = vertices.Count;
            Point(center, rim);
            Point(center + Vector3.up*depth, core);
            for (int i=0; i<steps; i++)
            {
                float a = i * (2*Mathf.PI/steps);
                float size = .88f+.13f*Mathf.Sin(3*a+seed)+.09f*Mathf.Sin(7*a-seed);
                Vector3 v = (along*Mathf.Cos(a)+across*Mathf.Sin(a))*size;
                Point(center+v,rim);
                Point(center+.81f*v+Vector3.up*(depth*.68f),Color.Lerp(rim,core,size*.8f));
                int j = k+2+i*2, next = k+2+((i+1)%steps)*2;
                Triangle(k,next,j);
                Triangle(j,next,j+1);
                Triangle(j+1,next,next+1);
                Triangle(k+1,j+1,next+1);
            }
        }

        internal void Debris(Vector3 center, float age, float spread, float rise, float size,
            float seed, int count, Color dark, Color light, float floor = 0f)
        {
            for (int i=0; i<count; i++)
            {
                float a = seed+2.39996f*i;
                float t = Mathf.Clamp01((age-.023f*(i%4))*(1f+.076f*(i%3)));
                float r = size*(.66f+.32f*Mathf.Sin(3.21f*a))*(1f-Mathf.SmoothStep(0,1,(t-.48f)*1.93f));
                if (r<.002f) continue;
                float h = rise*(.54f+.44f*Mathf.Cos(5.83f*a));
                float y = Mathf.Lerp(center.y,floor,t) + 4f*h*t*(1f-t);
                var p = center + new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)) *
                    (spread*(.55f+.39f*Mathf.Sin(a*1.72f))*(.2f+t*(2f-t)));
                p.y = y+r*.55f;
                Quaternion spin = Quaternion.Euler(347f*t+a*26f,a*57f+182f*t,100f*a+t*216f);
                Chip(p,spin*Vector3.right*r,spin*Vector3.up*(r*.54f),spin*Vector3.forward*(r*2.35f),dark,light);
            }
        }
    }
}
