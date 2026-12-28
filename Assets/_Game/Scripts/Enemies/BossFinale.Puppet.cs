using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    internal sealed partial class BossFinale
    {
        private struct Carving
        {
            public Transform Pivot;
            public Vector3 From, To, Offset, Spin;
            public Quaternion Start, End;
            public float Flight, Rise, Bounce;
            public bool Cord;
        }

        private Transform clockPin;
        private List<Carving> carvings;

        private static Transform FindClockPin(Transform puppet)
        {
            foreach (Transform t in puppet.GetComponentsInChildren<Transform>())
                if (t.name == "Skin_Clock") return t;
            return null;
        }

        // Reuse every actual porcelain, wood and brass piece. Only its hinge is
        // replaced. The mesh retains its imported rotation, handedness and finish.
        private void DetachCarvings()
        {
            carvings = new List<Carving>(28);
            foreach (var filter in body.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.name.StartsWith("Skin_")) continue;
                Transform part = filter.transform;
                Transform hinge = part.parent;
                string key = part.name.Substring(5);
                bool mask = key == "Mask", dial = key == "Clock", wing = key.StartsWith("Wing");
                var pivot = new GameObject("Released " + key).transform;
                pivot.SetParent(root,false);
                pivot.SetPositionAndRotation(hinge.position,hinge.rotation);
                part.SetParent(pivot,false);

                int i = carvings.Count;
                Vector3 seed = spray[i%spray.Length];
                float angle = 2.39996f*i + seed.x*.47f;
                Vector3 ray = root.right*Mathf.Cos(angle)+root.forward*Mathf.Sin(angle);
                if (mask) ray = (root.forward-root.right*.39f).normalized;
                if (dial) ray = (root.right+root.forward*.66f).normalized;
                if (wing) ray = (root.right*(key=="WingL" ? -1 : 1)-root.forward*.57f).normalized;
                float range = mask ? 1.53f : dial ? 1.32f : wing ? 1.75f : .53f+seed.z*1.95f;
                if (key == "Chest") range = .37f;
                var rest = root.rotation*Quaternion.Euler(mask ? -77f : dial ? -90f : wing ? 0f : 90f,
                    mask ? 13f : 360f*seed.y,mask ? -14f : wing ? 0f : 180f*(i%2));
                Bounds bounds = filter.sharedMesh.bounds;
                Vector3 half = Vector3.Scale(bounds.extents,part.localScale);
                Vector3 normal = Quaternion.Inverse(rest*part.localRotation)*Up;
                float depth = Mathf.Abs(normal.x*half.x)+Mathf.Abs(normal.y*half.y)+Mathf.Abs(normal.z*half.z);
                Vector3 start = part.TransformPoint(bounds.center);
                carvings.Add(new Carving {
                    Pivot=pivot, From=start, Start=pivot.rotation, End=rest,
                    Offset=Quaternion.Inverse(pivot.rotation)*(start-pivot.position),
                    To=InRoom(floor+ray*range,room,floor.y+depth*.91f+.009f),
                    Spin=wing ? Vector3.forward : mask ? Vector3.right : ray,
                    Flight=mask ? .73f : dial ? .85f : .51f+seed.x*.34f,
                    Rise=mask ? .86f : .23f+.94f*seed.y,
                    Bounce=mask ? .14f : .07f+.11f*seed.z, Cord=wing
                });
            }
        }

        private void Unwind(AttackSolids f,float time)
        {
            if (time < 0)
            {
                float load = FoeRig.Ease(-.64f,-.04f,time);
                if (load > .001f)
                    Flywheel(f,center+root.forward*(.12f+.21f*load),
                        root.rotation*Quaternion.AngleAxis(440f*load,Vector3.forward),.185f*load);
                return;
            }

            if (carvings != null)
                foreach (Carving piece in carvings)
                {
                    float t = Mathf.Clamp01(time/piece.Flight);
                    float b = Mathf.Clamp01((time-piece.Flight)/.25f);
                    float hop = 4f*b*(1-b);
                    float skid = FoeRig.Ease(piece.Flight,piece.Flight+.5f,time);
                    Vector3 p = Vector3.Lerp(piece.From,piece.To,.92f*t+.08f*skid);
                    p.y = Mathf.Lerp(piece.From.y,piece.To.y,t)+4f*piece.Rise*t*(1-t)+piece.Bounce*hop;
                    Quaternion roll = Quaternion.AngleAxis(360f*t+17f*hop,piece.Spin);
                    Quaternion rotation = Quaternion.Slerp(piece.Start,piece.End,t)*roll;
                    piece.Pivot.SetPositionAndRotation(p-rotation*piece.Offset,rotation);
                    if (piece.Cord)
                    {
                        Vector3 tail = rotation*Vector3.right*.78f;
                        Vector3 end = p+tail-Up*.83f;
                        end.y = Mathf.Max(floor.y+.02f,end.y);
                        Vector3 bend = (p+end)*.5f+root.forward*.4f;
                        bend.y = Mathf.Max(floor.y+.014f,bend.y-.22f);
                        f.Arc(p,bend,end,.017f,accent,baseTone);
                    }
                }

            int count = CombatVisuals.Details(10,3);
            for (int i=0;i<count;i++)
            {
                Vector3 seed = spray[i+13];
                Vector3 ray = Quaternion.AngleAxis(137.5f*i,Up)*root.forward;
                float radius = i==0 ? .185f : .063f+.069f*seed.y;
                float duration = .57f+seed.x*.26f;
                float t = Mathf.Clamp01(time/duration);
                float settle = FoeRig.Ease(duration,duration+.54f,time);
                var target = InRoom(floor+ray*(1.07f+seed.z*1.78f),room,floor.y+.014f);
                Vector3 start = center+root.forward*.33f;
                Vector3 p = Vector3.Lerp(start,target,t*.78f+.22f*settle);
                p.y = Mathf.Lerp(start.y,target.y+radius,t)+3.6f*t*(1-t)*(.53f+seed.y)-radius*.85f*settle;
                var q = Quaternion.LookRotation(ray)*Quaternion.Euler(-90f*settle,0,440f+540f*t+222f*settle);
                Flywheel(f,p,q,radius);
            }
            if (time < .52f && CombatVisuals.Density > .01f)
                f.Debris(center,time/.52f,1.98f,1.29f,.053f,3.8f,19,baseTone,accent,floor.y);
        }

        private void Flywheel(AttackSolids f,Vector3 p,Quaternion q,float radius)
        {
            Vector3 x=q*Vector3.right*radius, y=q*Vector3.up*radius, z=q*Vector3.forward*radius;
            BossCueMesh.Cord(f,p-z*.16f,p+z*.16f,radius*.21f,accent);
            for (int j=0;j<12;j++)
            {
                float a=j*Mathf.PI/6f;
                Vector3 spoke=x*Mathf.Cos(a)+y*Mathf.Sin(a);
                Vector3 across=-x*Mathf.Sin(a)+y*Mathf.Cos(a);
                Vector3 next=x*Mathf.Cos(a+Mathf.PI/6f)+y*Mathf.Sin(a+Mathf.PI/6f);
                BossCueMesh.Cord(f,p+spoke*.76f,p+next*.76f,radius*.086f,accent);
                if (j%2==0) BossCueMesh.Cord(f,p,p+spoke*.76f,radius*.064f,baseTone);
                f.Chip(p+spoke*.87f,across*.13f,z*.12f,spoke*.16f,baseTone,accent);
            }
        }
    }
}
