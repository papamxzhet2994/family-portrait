using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    internal enum Breakup { Plush, Receiver, Puppet, Mirror, Guest }

    // Driven by the encounter clock. Once the last fragments settle we leave one
    // static mesh in the room. No world colliders, damage callbacks or particle timers.
    internal sealed partial class BossFinale
    {
        private readonly Breakup kind;
        private readonly Transform root, body;
        private readonly Vector3 floor;
        private readonly Bounds room;
        private readonly AttackEffectMesh mesh;
        private readonly Color baseTone, accent;
        private readonly float splitAt, lift, force;
        private readonly Vector3[] spray = new Vector3[54];
        private BossFragments pieces;
        private Vector3 center;
        private readonly AudioClip sound;
        private bool broken;
        private static readonly Vector3 Up = Vector3.up;
        private static readonly Color Red = new(.52f,.045f,.055f);
        private static readonly Color Char = new(.11f,.083f,.074f);

        internal BossFinale(Breakup kind, Transform owner, Transform body, Vector3 feet, Bounds room)
        {
            this.kind = kind;
            this.body = body;
            this.room = room;
            floor = feet;
            var random = new System.Random(179 + 53*(int)kind);
            for (int i=0;i<spray.Length;i++)
                spray[i] = new Vector3((float)random.NextDouble(),(float)random.NextDouble(),(float)random.NextDouble());
            center = feet + Up*(kind==Breakup.Receiver ? 1.48f : 1.12f);
            root = new GameObject("Boss remains / "+kind, typeof(MeshFilter), typeof(MeshRenderer)).transform;
            root.SetParent(owner, false);
            root.SetPositionAndRotation(feet, body ? body.rotation : owner.rotation);
            mesh = new AttackEffectMesh(root, "Scattered keepsakes", 4200);
            (baseTone, accent, splitAt, lift, force) = kind switch
            {
                Breakup.Plush => (new Color(.44f,.19f,.095f), new Color(.97f,.83f,.62f), .82f, 1.24f, .9f),
                Breakup.Receiver => (new Color(.11f,.18f,.21f), new Color(.46f,.94f,.99f), .68f, 1.46f, 1.12f),
                Breakup.Puppet => (new Color(.43f,.21f,.09f), new Color(.98f,.7f,.34f), .65f, 1.18f, .96f),
                Breakup.Mirror => (new Color(.23f,.16f,.32f), new Color(.82f,.81f,1f), .59f, 1.1f, 1.16f),
                _ => (new Color(.4f,.022f,.032f), new Color(.99f,.79f,.54f), .74f, .95f, 1.04f)
            };
            if (Stage02Audio.Active) sound = BossBreakSound.Get(kind);
        }

        internal static Vector3 InRoom(Vector3 p, Bounds bounds, float y) =>
            new(Mathf.Clamp(p.x, bounds.min.x+.34f, bounds.max.x-.34f), y,
                Mathf.Clamp(p.z, bounds.min.z+.34f, bounds.max.z-.34f));

        // Returns true only on the frame that releases the silhouette.
        internal bool Draw(float elapsed)
        {
            float t = elapsed - splitAt;
            bool pop = t >= 0 && !broken;
            if (pop)
            {
                broken = true;
                if (body)
                {
                    if (CombatVisuals.Density > .01f)
                        pieces = new BossFragments(root, body, floor, room, force);
                    if (pieces != null && pieces.Center.HasValue) center = pieces.Center.Value;
                    body.gameObject.SetActive(false);
                }
                if (sound) Stage02Audio.Active?.PlayEnemyCue(sound, floor+Up*lift, .94f, .99f, 1.01f);
            }
            if (t >= .83f) { pieces?.Release(); pieces = null; }
            else if (t >= 0) pieces?.Draw(t);
            mesh.Begin();
            var form = mesh.Solids(root.worldToLocalMatrix, CombatVisuals.Flash(.38f));
            if (t < 0) Tension(form, Mathf.Clamp01(elapsed/splitAt));
            else Scatter(form, t);
            mesh.Upload();
            return pop;
        }

        private void Tension(AttackSolids form, float t)
        {
            float pull = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.92f,t));
            if (pull < .01f || CombatVisuals.Density < .01f) return;
            Vector3 center = floor + Up * (lift + .27f*(1-pull));
            for (int i=0; i<CombatVisuals.Details(12,4); i++)
            {
                Vector3 ray = Quaternion.Euler(0,i*137.51f,0)*Vector3.forward;
                var start = center + ray*(.35f+.5f*pull);
                var edge = start + ray*(.54f*pull) + Up*((i%4-.95f)*.49f*pull);
                var mid = (start+edge)*.5f + Vector3.Cross(Up,ray)*(.28f*pull);
                if (kind == Breakup.Receiver || kind == Breakup.Mirror)
                {
                    form.Chip(edge,Vector3.Cross(Up,ray)*(.05f*pull),Up*(.071f*pull),
                        (edge-start)*.42f,baseTone,accent);
                    if (kind == Breakup.Receiver)
                    {
                        form.Arc(start, start, mid, .033f*pull, baseTone,accent,1,3);
                        form.Arc(mid, mid, edge, .035f*pull, accent,accent,1,3);
                    }
                }
                else if (kind == Breakup.Puppet)
                {
                    var top = floor + ray*.98f + Up*3.55f;
                    form.Arc(start,mid+Up*(1-pull),top,.027f*pull,baseTone,accent);
                }
                else form.Arc(center,mid+Up*.44f,edge,(kind==Breakup.Guest?.10f:.048f)*pull,
                    Red,kind==Breakup.Plush ? accent : Red);
            }
        }

        private void Scatter(AttackSolids form, float time)
        {
            float progress = Mathf.Clamp01(time/.38f);
            int count = CombatVisuals.Details(spray.Length, 9);
            form.Strength *= Mathf.Lerp(1f,.49f,Mathf.SmoothStep(0,1,(time-.31f)/.66f));
            Keepsake(form,time);
            for (int i=0; i<count; i++)
            {
                float a = i*2.399963f + (int)kind*.6f + spray[i].x*.98f;
                Vector3 outwards = new(Mathf.Cos(a),0,Mathf.Sin(a));
                float seed = spray[i].y;
                float age = Mathf.Max(0,time-.014f*(i%5));
                float duration = .42f + .29f*seed;
                float t = Mathf.Clamp01(age/duration);
                float rebound = Mathf.Clamp01((age-duration)/.23f);
                float hop = 4*rebound*(1-rebound);
                float radius = (.084f + .065f*seed)*(i<16 ? 1.12f : .58f);
                float spread = force*(.31f + 3.04f*spray[i].z);
                Vector3 start = center + outwards*(.13f + seed*.4f) + Up*(.32f*Mathf.Sin(a*4));
                Vector3 destination = InRoom(Vector3.Lerp(floor,center,.58f) + outwards*spread,room,floor.y);
                Vector3 at = Vector3.Lerp(start,destination,.91f*t*(1.55f-.55f*t)+.09f*rebound);
                at.y = Mathf.Lerp(start.y, floor.y + .023f, t) + 4*t*(1-t)*(.26f+1.24f*seed) + .21f*hop;
                var spin = Quaternion.Euler((320*t+40*rebound)*(i%2==0?1:-1),a*57f+129*t,180*t);
                Vector3 x = spin*Vector3.right*radius, y = spin*Up*radius, z = spin*Vector3.forward*radius;
                float height = Mathf.Lerp(1f, .36f, t);
                bool drop = kind==Breakup.Guest && i%3!=0;
                if (t>=1 && (drop || i<18))
                {
                    float scale = radius*(drop ? 2.35f : .91f)*Mathf.SmoothStep(.49f,1,rebound);
                    var p = InRoom(at,room,floor.y+.006f);
                    form.Bead(p,outwards*scale,Vector3.Cross(Up,outwards)*(scale*.59f),.015f,a,
                        drop ? Clot : Char*.46f,drop ? Red : Char,10);
                }
                if (kind == Breakup.Plush && i%4 == 0)
                    Button(form,at + Up*.025f, x,y,z, i%8==0 ? Red : Char,accent);
                else if (kind == Breakup.Plush)
                {
                    Color wool = i%3==0 ? baseTone : accent;
                    var p = at + Up*radius*.52f;
                    form.Ring(p-x*.96f,x,radius*.46f,wool*.73f,true,false,height);
                    form.Ring(p,x,radius,wool,false,false,height);
                    form.Ring(p+x*.91f,x,radius*.66f,wool*.87f,false,true,height);
                    if (i<15) form.Arc(p,at+z*2+Up*.28f*(1-t),at+x*3+z,.022f,Red,baseTone);
                }
                else if (kind == Breakup.Puppet)
                {
                    // Brass pins through wooden bobbins. Their strings go slack on impact.
                    form.Ring(at-z,z,radius*.62f,Char,true,false);
                    form.Ring(at+.66f*z,z,radius*.72f,baseTone,false,false);
                    form.Ring(at+z,z,radius*.6f,accent,false,true);
                    if (i<19) form.Arc(at+z,at+z*2+x*2+Up*(1-t),at+x*3-z,.022f,accent,baseTone);
                }
                else if (kind == Breakup.Guest && i%3==0)
                {
                    form.Arc(at-z*1.6f, at+y*1.76f, at+z*1.45f, radius*.66f, Red,accent,.91f,7);
                }
                else
                {
                    if (drop)
                    {
                        if (rebound>=1) continue;
                        var jet = (destination-start)+Up*((1-2*t)*4*(.26f+1.24f*seed));
                        var tail = jet.normalized*radius*(2.5f-t);
                        form.Arc(at-tail,at,at+tail*.53f,radius*(1-rebound),baseTone,Red,.96f,6);
                    }
                    else form.Chip(at,x*.83f,y*height*.4f,z*2.1f,baseTone,i%4==0 ? Char : accent);
                    if (kind == Breakup.Receiver && i<6)
                        form.Arc(at+z,at+z*4+x*2+Up*.67f*(1-t),at+x*5-z,.052f,Char,baseTone);
                }

                if (progress < 1 && i<CombatVisuals.Details(22))
                {
                    var tail = Vector3.Lerp(start,at,progress);
                    var rim = kind == Breakup.Guest ? Red : accent;
                    form.Arc(tail,(tail+at)*.5f+Up*.27f,at,radius*.4f*(1-progress),baseTone,rim,.68f,5);
                }
            }
            if (kind == Breakup.Guest) Pool(form, Mathf.SmoothStep(0,1,time/.85f));
        }

        private static readonly Color Clot = new(.107f,.005f,.017f);

        private void Pool(AttackSolids form, float t)
        {
            if (t < .01f) return;
            Vector3 p = InRoom(Vector3.Lerp(floor,center,.5f),room,floor.y+.009f);
            form.Bead(p,Vector3.forward*t*.96f,Vector3.right*t*1.1f,.025f,1.71f,Clot,Red*.62f,44);
            for (int i=0; i<CombatVisuals.Details(14,3); i++)
            {
                Vector3 ray = Quaternion.Euler(0,137.51f*i,0)*Vector3.forward;
                var tip = InRoom(p+ray*t*(.69f+1.88f*spray[i].y),room,p.y);
                var along = (tip-p)*.51f;
                form.Bead(p+along+Up*(.001f*i),along,Vector3.Cross(Up,ray)*((.036f+.15f*spray[i].x)*t),
                    .014f,i*.43f,Clot,Red*.76f);
            }
        }

        internal static void Button(AttackSolids form, Vector3 p, Vector3 x, Vector3 y, Vector3 z, Color shell, Color yarn)
        {
            float r = x.magnitude;
            form.Ring(p-y*.26f,y,r,shell,true,false);
            form.Ring(p+y*.16f,y,r,shell*1.6f,false,false);
            form.Ring(p+y*.24f,y,r*.79f,shell,false,true);
            for (int s=-1;s<=1;s+=2)
            {
                var thread = (x+z*s)*.43f;
                var face = p+y*.23f;
                form.Arc(face-thread,face+y*.42f,face+thread,r*.11f,yarn,yarn,1,5);
                form.Arc(p-y*.28f-thread,p-y*.62f,p-y*.28f+thread,r*.11f,yarn,yarn,1,5);
            }
        }

        internal void Release()
        {
            pieces?.Release();
            mesh.Release();
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
