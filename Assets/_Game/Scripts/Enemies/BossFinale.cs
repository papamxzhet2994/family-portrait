using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    internal enum Breakup { Plush, Receiver, Puppet, Mirror, Guest }

    // Driven by the encounter clock. Once the last fragments settle we leave
    // inert scenery in the room. No world colliders, damage callbacks or particle timers.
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
            if (kind==Breakup.Plush) SetSeam(center,owner.rotation,center,owner.rotation);
            root = new GameObject("Boss remains / "+kind, typeof(MeshFilter), typeof(MeshRenderer)).transform;
            root.SetParent(owner, false);
            root.SetPositionAndRotation(feet, body ? body.rotation : owner.rotation);
            if (kind==Breakup.Guest)
            {
                FollowGuest(center+Up*.44f,center+Up*1.35f-root.forward*.38f);
                hangingKey=collar;
                keyRotation=root.rotation;
            }
            var finish = kind is Breakup.Guest or Breakup.Plush or Breakup.Receiver or Breakup.Puppet ? Resources.Load<Material>("BossRemains") : null;
            mesh = new AttackEffectMesh(root, "Scattered keepsakes", finish ? 11000 : 4200, solidFinish:finish);
            if (kind is Breakup.Guest or Breakup.Plush or Breakup.Receiver or Breakup.Puppet)
            {
                var surface=root.GetComponent<MeshRenderer>();
                surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
                PrepareBurst();
            }
            (baseTone, accent, splitAt, lift, force) = kind switch
            {
                Breakup.Plush => (new Color(.44f,.19f,.095f), new Color(.97f,.83f,.62f), .94f, 1.24f, .9f),
                Breakup.Receiver => (new Color(.11f,.18f,.21f), new Color(.46f,.94f,.99f), TubeBreakAt, 1.46f, .74f),
                Breakup.Puppet => (new Color(.43f,.21f,.09f), new Color(.98f,.7f,.34f), 1.04f, 1.18f, .96f),
                Breakup.Mirror => (new Color(.23f,.16f,.32f), new Color(.82f,.81f,1f), .59f, 1.1f, 1.16f),
                _ => (new Color(.4f,.022f,.032f), new Color(.99f,.79f,.54f), .91f, .95f, 1.04f)
            };
            if (kind == Breakup.Puppet && body)
                clockPin = FindClockPin(body);
            if (Stage02Audio.Active) sound = BossBreakSound.Get(kind);
        }

        internal static Vector3 InRoom(Vector3 p, Bounds bounds, float y) =>
            new(Mathf.Clamp(p.x, bounds.min.x+.34f, bounds.max.x-.34f), y,
                Mathf.Clamp(p.z, bounds.min.z+.34f, bounds.max.z-.34f));

        // Returns true only on the frame that releases the silhouette.
        internal bool Draw(float elapsed)
        {
            float t = elapsed - splitAt;
            if (!broken && clockPin) center = clockPin.position;
            bool pop = t >= 0 && !broken;
            if (pop)
            {
                broken = true;
                if (body)
                {
                    if (kind == Breakup.Puppet) DetachCarvings();
                    else if (CombatVisuals.Density > .01f)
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
            if (kind==Breakup.Plush)
            {
                if (t<0) Unravel(form,elapsed/splitAt);
                else Stuffing(form,t);
            }
            else if (kind==Breakup.Guest)
            {
                if (t<0) BindGuest(form,Mathf.Clamp01(elapsed/splitAt));
                else
                {
                    Spatter(form,t);
                    BrokenRibs(form,t);
                    BreakLatch(form,t);
                }
            }
            else if (kind==Breakup.Receiver)
            {
                if (t<0) ShortCircuit(form,elapsed/splitAt);
                else Wreck(form,t);
            }
            else if (kind==Breakup.Puppet) Unwind(form,t);
            else if (t < 0) Tension(form, Mathf.Clamp01(elapsed/splitAt));
            else Scatter(form, t);
            if (kind is Breakup.Guest or Breakup.Plush or Breakup.Receiver or Breakup.Puppet) BurstLight(t);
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
                form.Chip(edge,Vector3.Cross(Up,ray)*(.05f*pull),Up*(.071f*pull),
                    (edge-start)*.42f,baseTone,accent);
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
                if (t>=1 && i<18)
                {
                    float scale = radius*.91f*Mathf.SmoothStep(.49f,1,rebound);
                    var p = InRoom(at,room,floor.y+.006f);
                    form.Bead(p,outwards*scale,Vector3.Cross(Up,outwards)*(scale*.59f),.015f,a,Char*.46f,Char,10);
                }
                form.Chip(at,x*.83f,y*height*.4f,z*2.1f,baseTone,i%4==0 ? Char : accent);

                if (progress < 1 && i<CombatVisuals.Details(22))
                {
                    var tail = Vector3.Lerp(start,at,progress);
                    var rim = accent;
                    form.Arc(tail,(tail+at)*.5f+Up*.27f,at,radius*.4f*(1-progress),baseTone,rim,.68f,5);
                }
            }
        }

        private static readonly Color Clot = new(.107f,.005f,.017f);

        internal void Release()
        {
            pieces?.Release();
            mesh.Release();
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
