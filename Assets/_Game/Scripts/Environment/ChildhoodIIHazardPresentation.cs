using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    // One room-local volume mesh: no projected tells, extra colliders, damage
    // objects, particle GameObjects, or independent attack clocks.
    [DisallowMultipleComponent]
    internal sealed class ChildhoodIIHazardPresentation : MonoBehaviour
    {
        private static readonly Color Chalk = new(.93f, .86f, .69f);
        private static readonly Color Current = new(.48f, .75f, .93f);
        private static readonly Color Signal = new(.48f, .74f, .64f);
        private static readonly Color Glass = new(.65f, .84f, .91f);
        private static readonly Color Iron = new(.28f, .30f, .30f);
        private static readonly Color Brass = new(.73f, .59f, .34f);
        private static readonly Color Wood = new(.67f, .42f, .24f);
        private static readonly Color DarkWood = new(.28f, .19f, .13f);
        private static readonly Color Dust = new(.52f, .45f, .37f);
        private static readonly Color Heat = new(.93f, .45f, .19f);
        private const float Tau = Mathf.PI * 2f;

        private ChildhoodIIHazardKind kind;
        private AttackEffectMesh inkMesh;
        private AttackSolids solid;
        private ChildhoodIIHazardVolumes volume;
        private FloorShard[] floorShards;
        private Transform canvas, model;
        private MeshFilter face, springPart;
        private Bounds sourceBounds, faceBounds;
        private Matrix4x4 worldToFrame;
        private Quaternion restRotation;
        private bool posed, spent, canPose;
        private bool floorCeramic;
        private Color floorTop = new(.38f,.25f,.16f), floorUnder = new(.16f,.12f,.09f);
        private int sequence;

        internal void Initialize(ChildhoodIIHazardKind value, Transform visual)
        {
            kind = value;
            model = visual;
            canPose = model != null && model != transform;
            if (canPose) restRotation = model.localRotation;
            // Measured from the exact authored visual already fitted by
            // BuildHazardArt. The floor intentionally has no source prop.
            sourceBounds = MeasureSource();
            if (kind == ChildhoodIIHazardKind.Floor) { MatchFloorFinish(); floorShards=BuildFloorShards(); }
            var mark = new GameObject("Room hazard · physical action");
            mark.transform.SetParent(transform, false);
            canvas = mark.transform;
            mark.AddComponent<MeshFilter>();
            mark.AddComponent<MeshRenderer>();
            inkMesh = new AttackEffectMesh(mark.GetComponent<MeshFilter>(), "Childhood II environmental attack", 6200, hazard: true);
            // Keep the original empty planar submesh and closed solid submesh.
            // No other enemy or boss uses this scoped finish.
            inkMesh.Solids(Matrix4x4.identity,1f);
            var finish=ChildhoodIIHazardVolumes.Opaque;
            if(finish)
            {
                var renderer=mark.GetComponent<MeshRenderer>();
                renderer.sharedMaterials=new[]{renderer.sharedMaterials[0],finish};
            }
            volume=new ChildhoodIIHazardVolumes(transform);
            ChildhoodIIHazardVoice.Warm(kind);
        }

        // Match the actual room finish before it begins to buckle. This is a
        // one-time presentation lookup; the hazard footprint/timing are unchanged.
        private void MatchFloorFinish()
        {
            if (transform.parent == null) return;
            foreach (var renderer in transform.parent.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name != "FloorTile Mesh") continue;
                var mats = renderer.sharedMaterials;
                if (mats.Length < 2 || mats[1] == null) continue;
                string material = mats[1].name.ToLowerInvariant();
                bool tile = material.Contains("tile") || material.Contains("mosaic") ||
                    material.Contains("sea glass") || material.Contains("terrazzo");
                bool sheet = material.Contains("linoleum") || material.Contains("concrete") ||
                    material.Contains("cement");
                floorCeramic = tile || sheet;
                if (material.Contains("ivory"))
                    floorTop = new(.48f,.44f,.35f);
                else if (tile) floorTop = new(.19f,.29f,.30f);
                else if (sheet) floorTop = new(.29f,.31f,.29f);
                else if (material.Contains("walnut")) floorTop = new(.27f,.18f,.12f);
                floorUnder = Color.Lerp(floorTop, new Color(.055f,.065f,.065f), .69f);
                return;
            }
        }

        private Bounds MeasureSource()
        {
            var fallback = new Bounds(Vector3.up * .32f, new Vector3(.65f, .64f, .58f));
            if (model == null) return fallback;
            Bounds measured = default;
            bool found = false;
            Matrix4x4 local = model.worldToLocalMatrix;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh || !filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled)
                    continue;
                Bounds bounds = filter.sharedMesh.bounds;
                Matrix4x4 map = local * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 size = bounds.extents;
                    var point = map.MultiplyPoint3x4(bounds.center + new Vector3(
                        (i & 1) == 0 ? -size.x : size.x,
                        (i & 2) == 0 ? -size.y : size.y,
                        (i & 4) == 0 ? -size.z : size.z));
                    if (found) measured.Encapsulate(point);
                    else { measured = new Bounds(point, Vector3.zero); found = true; }
                }
                // Front is local -Z in both authored surfaces; the CRT copy has
                // already been turned in BuildHazardArt.
                if ((kind == ChildhoodIIHazardKind.Television && filter.name == "Convex cold glass") ||
                    (kind == ChildhoodIIHazardKind.Mirror && filter.name == "Mirror sliver"))
                {
                    face = filter;
                    faceBounds = bounds;
                }
                if (kind == ChildhoodIIHazardKind.Toy && (filter.name == "Spiral" || filter.name == "Split seam"))
                    springPart = filter;
            }
            return found ? measured : fallback;
        }

        internal void Cue(bool live, Vector3 origin)
        {
            if (!live) ++sequence;
            ChildhoodIIHazardVoice.Play(kind, live, origin + Vector3.up * .32f);
        }

        internal void Draw(Vector3 origin, Vector3 direction, float reach, float halfWidth, float radius,
            bool live, float progress)
        {
            if (inkMesh == null) return;
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            var rotation = Quaternion.LookRotation(flat.sqrMagnitude > .0001f ? flat : Vector3.forward);
            var world = Matrix4x4.TRS(origin, rotation, Vector3.one);
            worldToFrame = world.inverse;
            float t = Mathf.Clamp01(progress);
            PoseModel(live, t, rotation * Vector3.forward);
            inkMesh.Begin();
            volume?.Begin(transform.worldToLocalMatrix * world);
            // Always retain a visible solid tell, even at zero effects/flash.
            solid = inkMesh.Solids(canvas.worldToLocalMatrix * world,
                Mathf.Lerp(.84f, 1f, CombatVisuals.DangerEdge));
            if (live) DrawLive(reach, halfWidth, radius, t);
            else DrawWarning(halfWidth, radius, t);
            inkMesh.Upload();
            volume?.Upload();
        }

        internal void Clear()
        {
            inkMesh?.Hide();
            volume?.Hide();
            RestorePose();
        }

        internal void SetSpent(bool value)
        {
            spent = value;
            if (!value) return;
            // The mechanic has already committed the fallen/hidden/spent pose.
            posed = false;
            inkMesh?.Hide();
            volume?.Hide();
        }

        private void OnDisable() => Clear();
        private void OnDestroy() { inkMesh?.Release(); volume?.Release(); }

        private void RestorePose()
        {
            if (posed && model != null) model.localRotation = restRotation;
            posed = false;
        }

        private void PoseModel(bool live, float t, Vector3 direction)
        {
            if (!canPose || spent || model == null || !model.gameObject.activeSelf) return;
            // The mechanic owns the real cabinet fall on active frames.
            if (kind == ChildhoodIIHazardKind.Furniture && live)
            {
                posed = false;
                return;
            }
            float load = Mathf.SmoothStep(0f, 1f, t);
            float release = 1f - load;
            float envelope = live ? release : .24f + .76f * load;
            float shake = envelope * Mathf.Sin((live ? 2f : 3.1f) * Tau * t);
            if (kind is ChildhoodIIHazardKind.Furniture or ChildhoodIIHazardKind.MovingObstacle)
            {
                Vector3 worldAxis = Vector3.Cross(Vector3.up, direction);
                Vector3 axis = model.parent != null ? model.parent.InverseTransformDirection(worldAxis) : worldAxis;
                // Cabinet settles to the actual first frame of its authored fall;
                // the mover's translation remains collision-authoritative.
                float lean = kind == ChildhoodIIHazardKind.Furniture
                    ? Mathf.Sin(Mathf.PI * t) * (15f + 1.1f * shake)
                    : live ? 2.2f * Mathf.Sin(Mathf.PI * t) : (3f + 4f * load) * (.8f + .2f * shake);
                model.localRotation = Quaternion.AngleAxis(lean, axis) * restRotation;
            }
            else
            {
                Vector3 euler = kind switch
                {
                    ChildhoodIIHazardKind.Wire => new(1.6f * shake, 1.5f * shake, 4.3f * shake),
                    ChildhoodIIHazardKind.Television => new(live ? -4.5f * release : 4.2f * load, 0f, 1.8f * shake),
                    ChildhoodIIHazardKind.Mirror => new(2.4f * shake, .6f * shake, 3.2f * shake),
                    ChildhoodIIHazardKind.Toy => new(live ? -18f * release : 13f * load, 5f * shake, 6f * shake),
                    _ => new(2.8f * shake, 1.2f * shake, 4.2f * shake)
                };
                model.localRotation = restRotation * Quaternion.Euler(euler);
            }
            posed = true;
        }

        private Vector3 Source(float x, float y, float z)
        {
            var local = new Vector3(sourceBounds.center.x + sourceBounds.extents.x * x,
                Mathf.Lerp(sourceBounds.min.y, sourceBounds.max.y, y),
                sourceBounds.center.z + sourceBounds.extents.z * z);
            return model != null ? worldToFrame.MultiplyPoint3x4(model.TransformPoint(local)) : local;
        }

        private Vector3 Face(float x, float y)
        {
            if (face == null)
                return Source(x, Mathf.Lerp(.32f, .80f, (y + 1f) * .5f),
                    kind == ChildhoodIIHazardKind.Television ? 1f : -1f);
            var local = new Vector3(faceBounds.center.x + faceBounds.extents.x * x,
                faceBounds.center.y + faceBounds.extents.y * y, faceBounds.min.z);
            return worldToFrame.MultiplyPoint3x4(face.transform.TransformPoint(local) -
                face.transform.forward * .014f);
        }

        private Vector3 SpringAnchor()
        {
            if (!springPart || !springPart.sharedMesh) return Source(0f, 1f, 0f);
            Bounds bounds = springPart.sharedMesh.bounds;
            return worldToFrame.MultiplyPoint3x4(springPart.transform.TransformPoint(
                bounds.center + Vector3.up * bounds.extents.y));
        }

        private static Color Readable(Color color) => CombatVisuals.Hazard(color);
        private static Vector3 Ray(float angle) => new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

        // Deterministic encounter-local variation. No Random state or frame clock.
        private float Hash(int id, int channel)
        {
            uint x=unchecked((uint)(id*374761393+channel*668265263+sequence*1442695041));
            x=unchecked((x^(x>>13))*1274126177u);
            return ((x^(x>>16))&0x00ffffffu)/16777215f;
        }
        private float Range(int id,int ch,float lo,float hi)=>Mathf.Lerp(lo,hi,Hash(id,ch));
        private static Color Opacity(Color c,float a){c.a=Mathf.Clamp01(a);return c;}
        private static Vector3 RadialClamp(Vector3 p,float limit)
        {
            Vector2 xz=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Mathf.Max(.015f,limit));
            return new Vector3(xz.x,p.y,xz.y);
        }
        private static float Pulse(float t)=>Mathf.Sin(Mathf.PI*Mathf.Clamp01(t));
        private float Detail=>CombatVisuals.Density;
        private float GlowPower=>.50f+.50f*CombatVisuals.Flash();

        private void Rod(Vector3 from, Vector3 to, float radius, Color root, Color tip, float glow = 0f)
        {
            Vector3 axis=to-from;
            if(axis.sqrMagnitude<.000004f||radius<=.001f)return;
            solid.Ring(from,axis,radius*.73f,Readable(root),true,false,1f,glow);
            solid.Ring(to,axis,radius,Readable(tip),false,true,1f,glow);
        }

        // Two separate 3D surfaces: a tiny bright core and a smooth low-alpha
        // glowing cylinder. Not a thick white opaque strip or a planar mark.
        private void FilamentSegment(Vector3 a,Vector3 b,float radius,Color hue,float energy,float phase)
        {
            Vector3 axis=b-a;if(axis.sqrMagnitude<.000003f)return;
            var inner=Color.Lerp(hue,new Color(.83f,.92f,1f),.34f);
            solid.Ring(a,axis,radius*.68f,Readable(inner),true,false,1f,.40f+.74f*energy*GlowPower);
            solid.Ring(b,axis,radius*.32f,Readable(hue),false,true,1f,.26f+.64f*energy*GlowPower);
            Color glow=Opacity(Readable(hue),energy*(.12f+.27f*Detail)*GlowPower);
            volume?.TubeRing(a,axis,radius*3.1f,glow,true,false,phase);
            volume?.TubeRing(b,axis,radius*2.2f,Opacity(glow,glow.a*.23f),false,true,phase);
        }

        private readonly Vector3[] filamentPoints=new Vector3[14];

        private void Branch(Vector3 from,Vector3 end,float width,float energy,int seed,float t,
            float radiusLimit,Color hue,bool forks)
        {
            const int segments=9;
            Vector3 direction=end-from;
            if(direction.sqrMagnitude<.006f)return;
            Vector3 axis=direction.normalized;
            Vector3 across=Vector3.Cross(Vector3.up,axis);
            if(across.sqrMagnitude<.02f)across=Vector3.right;
            across.Normalize();
            Vector3 up=Vector3.Cross(axis,across).normalized;
            // Uneven height, branching angles and bent segment lengths.
            float drift=CombatVisuals.Flash()*.38f;
            for(int j=0;j<=segments;j++)
            {
                float u=j/(float)segments;
                float arch=Pulse(u);
                float kink=(Hash(seed*17+j,13)-.5f)*2f;
                float side=(Hash(seed*29+j,21)-.5f)*2f;
                float jitter=(.08f+.16f*direction.magnitude)*arch;
                Vector3 p=Vector3.Lerp(from,end,u)+across*side*jitter+
                    up*(kink*jitter*.62f+arch*.055f);
                p+=across*(Mathf.Sin(j*2.8f+t*5f+seed)*.022f*drift*arch);
                filamentPoints[j]=RadialClamp(p,radiusLimit-.075f);
            }
            Color core=Readable(Color.Lerp(hue,new Color(.84f,.92f,1f),.36f));
            Color corona=Opacity(Readable(hue),energy*(.18f+.36f*Detail)*GlowPower);
            for(int j=0;j<=segments;j++)
            {
                float u=j/(float)segments;
                float taper=Mathf.Lerp(1f,.24f,u)*(.73f+.27f*Pulse(u));
                Vector3 tangent=j==0?filamentPoints[1]-filamentPoints[0]:j==segments?
                    filamentPoints[j]-filamentPoints[j-1]:filamentPoints[j+1]-filamentPoints[j-1];
                Color c=Color.Lerp(core,Readable(hue),u*.5f);
                solid.Ring(filamentPoints[j],tangent,Mathf.Max(.0035f,width*taper),c,
                    j==0,j==segments,1f,.38f+energy*.73f*GlowPower);
                volume?.TubeRing(filamentPoints[j],tangent,width*3.75f*Mathf.Lerp(1f,.32f,u),
                    Opacity(corona,corona.a*Mathf.Lerp(.92f,.12f,u)),j==0,j==segments,t);
            }
            if(!forks)return;
            int count=CombatVisuals.Details(3,1);
            for(int f=0;f<count;f++)
            {
                int j=2+((seed+f*3)%5);
                Vector3 a=filamentPoints[j];
                float sign=(f+seed)%2==0?1f:-1f;
                Vector3 b=RadialClamp(a+axis*Range(seed+f,31,.13f,.32f)+across*sign*Range(seed+f,32,.16f,.34f)+
                    up*Range(seed+f,33,-.10f,.24f),radiusLimit-.075f);
                Vector3 m=RadialClamp(Vector3.Lerp(a,b,.52f)+up*sign*.048f,radiusLimit-.075f);
                FilamentSegment(a,m,width*.57f,hue,energy*.56f,t);
                FilamentSegment(m,b,width*.39f,hue,energy*.45f,t);
            }
        }

        private void DrawWarning(float width,float radius,float t)
        {
            float load=Mathf.SmoothStep(0f,1f,t);
            switch(kind)
            {
                case ChildhoodIIHazardKind.Wire:FaultArcs(radius,t,false);break;
                case ChildhoodIIHazardKind.Television:ChargeScreen(t);break;
                case ChildhoodIIHazardKind.Furniture:CabinetStress(load);break;
                case ChildhoodIIHazardKind.Mirror:CrackGlass(t);break;
                case ChildhoodIIHazardKind.Floor:BuckledBoards(radius,t,false);break;
                case ChildhoodIIHazardKind.Toy:
                    SpringCoil(SpringAnchor(),.16f,Mathf.Lerp(.26f,.075f,load),t,false);
                    break;
                case ChildhoodIIHazardKind.MovingObstacle:FootFriction(width,0f,t,false);break;
                case ChildhoodIIHazardKind.Explosive:ReceiverSparks(t);break;
            }
        }

        private void DrawLive(float reach,float width,float radius,float t)
        {
            switch(kind)
            {
                case ChildhoodIIHazardKind.Wire:FaultArcs(radius,t,true);break;
                case ChildhoodIIHazardKind.Television:PressureFront(reach,width,t);break;
                case ChildhoodIIHazardKind.Furniture:
                    if(t<ChildhoodIIHazard.FurnitureContact)CabinetStress(t);
                    else FallSplinters(reach,width,Mathf.InverseLerp(ChildhoodIIHazard.FurnitureContact,1f,t));
                    break;
                case ChildhoodIIHazardKind.Mirror:
                    Shatter(radius,t,true,34,.132f,.76f);
                    DustBloom(radius*.64f,t,new Color(.30f,.39f,.39f),.24f,.52f,.25f,13);
                    break;
                case ChildhoodIIHazardKind.Floor:
                    BuckledBoards(radius,t,true);
                    Shatter(radius*.86f,t,false,18,.052f,.37f);
                    DustBloom(radius*.78f,t,Dust*.78f,.14f,.38f,.27f,12);
                    break;
                case ChildhoodIIHazardKind.Toy:
                    float spring=.10f+.36f*Mathf.Exp(-2.2f*t)*(.68f+.32f*Mathf.Cos(Tau*1.35f*t));
                    SpringCoil(SpringAnchor(),.16f*Mathf.Lerp(1f,.78f,t),spring,t,true);
                    Shatter(radius,t,false,20,.06f,.49f);
                    DustBloom(radius*.65f,t,Dust,.13f,.27f,.20f,9);
                    break;
                case ChildhoodIIHazardKind.MovingObstacle:FootFriction(width,reach*t,t,true);break;
                case ChildhoodIIHazardKind.Explosive:
                    Shatter(radius,t,false,38,.10f,.80f);
                    ReceiverBurst(radius,t);
                    break;
            }
        }

        private void FaultArcs(float radius,float t,bool live)
        {
            if(radius<.10f)return;
            float load=Mathf.SmoothStep(0f,1f,t);
            float strength=live?Mathf.Lerp(1f,.22f,load):Mathf.Lerp(.38f,.84f,load);
            var blue=new Color(.14f,.59f,1f);
            var cyan=new Color(.22f,.91f,1f);
            int count=CombatVisuals.Details(live?8:6,live?4:3);
            // Roots depart from the actual damaged cable. Most branches fork;
            // only some reach the radial edge; positions are visibly uneven.
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f+Range(i,2,-.55f,.52f)+sequence*.31f;
                Vector3 d=Ray(a);
                Vector3 from=Source(d.x*.48f,.64f+d.z*.13f,d.z*.48f);
                float reach=radius*(live?Mathf.Lerp(1f,.70f,load):Mathf.Lerp(.30f,.72f,load));
                float spread=Range(i,3,.47f,.92f);
                if(live&&i%3==0)spread=.93f;
                Vector3 end=d*reach*spread+Vector3.up*Range(i,4,.075f,.38f)*(live?.81f:1f);
                Color hue=i%3==0?cyan:blue;
                Branch(from,end,Range(i,5,.010f,.018f)*Mathf.Lerp(.69f,1f,strength),
                    strength,i+1,t,radius,hue,true);
            }
            Vector3 center=RadialClamp(Source(0f,.69f,0f),radius-.22f);
            volume?.Puff(center,new Vector3(.10f,.14f,.10f)*(1f+.45f*strength),
                Quaternion.identity,Opacity(Readable(cyan),(.21f+.24f*Detail)*strength*GlowPower),
                ChildhoodIIHazardVolumes.Filament,t);
            int sparks=CombatVisuals.Details(live?16:9,3);
            for(int i=0;i<sparks;i++)
            {
                Vector3 d=Ray(Range(i+80,2,0,Tau));
                float dist=radius*Range(i+80,3,.16f,live?.90f:.50f);
                Vector3 c=RadialClamp(d*dist+Vector3.up*Range(i+80,4,.08f,.52f)*(1f-.42f*t),radius-.075f);
                Vector3 a=RadialClamp(c-d*Range(i+80,5,.025f,.075f)+Vector3.up*.015f,radius-.07f);
                FilamentSegment(a,c,.0055f,i%3==0?new Color(.72f,.88f,1f):cyan,strength*.56f,t);
            }
        }

        private void ChargeScreen(float t)
        {
            float load=Mathf.SmoothStep(0f,1f,t);
            Color aqua=new(.13f,.74f,.79f), purple=new(.56f,.29f,.92f);
            Vector3 left=Face(-.75f,0),right=Face(.75f,0),top=Face(0,.66f),bottom=Face(0,-.66f);
            Vector3 center=Face(0,0);
            Vector3 across=right-left,vert=top-bottom;
            Quaternion look=Quaternion.LookRotation(Vector3.Cross(across,vert).normalized,vert.normalized);
            volume?.Puff(center,new Vector3(Mathf.Max(.04f,across.magnitude*.52f),
                Mathf.Max(.04f,vert.magnitude*.52f),.056f+.025f*load),look,
                Opacity(Readable(aqua),.18f+.26f*load),ChildhoodIIHazardVolumes.Wave,t);
            for(int i=0;i<CombatVisuals.Details(7,3);i++)
            {
                float y=Range(i+29,4,-.69f,.69f);
                float lo=Range(i+29,5,-.81f,-.35f),hi=Range(i+29,6,.16f,.84f);
                Vector3 a=Face(lo,y),c=Face(hi,y+.055f*Mathf.Sin(t*4f+i));
                Vector3 m=Face((lo+hi)*.48f,y+Range(i+29,7,-.14f,.14f));
                Color hue=i%3==1?purple:aqua;
                FilamentSegment(a,m,.009f+.004f*load,hue,.43f+.41f*load,t);
                if(i%2==0)FilamentSegment(m,c,.008f,hue,.48f+.28f*load,t);
            }
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 a=Source(i*.58f,.96f,.55f),b=a+Vector3.up*(.08f+.08f*load)+Vector3.forward*.052f;
                FilamentSegment(a,Vector3.Lerp(a,b,.53f)+Vector3.right*i*.041f,.012f,aqua,.68f,t);
                FilamentSegment(Vector3.Lerp(a,b,.53f)+Vector3.right*i*.041f,b,.008f,purple,.55f,t);
            }
        }

        private void PressureFront(float reach,float width,float t)
        {
            if(reach<=.15f||width<=.05f)return;
            float front=reach*t;
            float rear=Mathf.Max(0f,front-ChildhoodIIHazard.TelevisionHalfDepth);
            float tip=Mathf.Min(reach,front+ChildhoodIIHazard.TelevisionHalfDepth);
            float fade=Mathf.Lerp(1f,.57f,Mathf.InverseLerp(.80f,1f,t));
            float depth=tip-rear;
            if(depth<.006f)return;
            Color cyan=new(.20f,.83f,.91f), purple=new(.53f,.31f,.90f);
            // Broad translucent warped capsule inside authoritative contact
            // depth, with chromatic interference on the curved membrane.
            volume?.PressureMembrane(width-.011f,.79f,rear+.002f,tip-.002f,t,
                Opacity(Readable(cyan),fade*(.51f+.20f*Detail)),.31f);
            if(Detail>.35f)
                volume?.PressureMembrane((width-.012f)*.96f,.67f,rear+.015f,tip-.015f,t+.13f,
                    Opacity(Readable(purple),fade*.22f*GlowPower),1.25f);

            int lines=CombatVisuals.Details(15,9);
            for(int j=0;j<lines;j++)
            {
                float u=Range(j+91,2,-.92f,.92f);
                float x=(width-.046f)*u;
                float y=.17f+.54f*Mathf.Sqrt(1f-u*u)*Range(j+91,3,.46f,1f);
                float z=Mathf.Lerp(rear+.050f,tip-.050f,Range(j+91,4,.23f,.84f));
                float length=Mathf.Min(.027f,depth*.11f);
                float r=Mathf.Min(.012f,depth*.055f);
                Vector3 a=new(x,y,z),b=new(Mathf.Clamp(x+Range(j+91,5,-.04f,.04f),-width+.046f,width-.046f),
                    y+Range(j+91,6,.05f,.12f),Mathf.Clamp(z+length,rear+.046f,tip-.046f));
                if(r>.002f)FilamentSegment(a,b,r,j%4==0?purple:cyan,fade*.66f,t);
            }
        }

        private void CabinetStress(float t)
        {
            // Imminent mass and strain come from the real tilting cabinet.
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 at=Source(i*.82f,.12f+.05f*t,.80f);
                Vector3 end=at+new Vector3(i*.07f,.06f+.033f*t,.035f);
                solid.Chip(at,Vector3.right*.025f,Vector3.up*.019f,end-at,Readable(DarkWood),Readable(Wood));
                volume?.Puff(at+Vector3.up*.038f,new Vector3(.085f,.046f,.075f)*(1f+.35f*t),
                    Quaternion.identity,Opacity(Readable(Dust*.73f),.22f+.12f*t),
                    ChildhoodIIHazardVolumes.Cloud,t);
            }
        }

        private void FallSplinters(float reach,float width,float t)
        {
            float age=Mathf.Clamp01(t);
            float decay=Mathf.Lerp(1f,.24f,Mathf.SmoothStep(0f,1f,t));
            int count=CombatVisuals.Details(25,9);
            for(int i=0;i<count;i++)
            {
                float sign=Hash(i,4)>.5f?1f:-1f;
                float r=Range(i,5,.032f,.070f)*decay;
                float x=sign*(width-.19f)*Range(i,6,.17f,.91f);
                float z=Mathf.Lerp(reach*.62f,reach-.16f,Hash(i,7));
                Vector3 p=new(x*(.62f+.36f*age),r+Range(i,8,.27f,.47f)*Pulse(age+.19f),z);
                Quaternion q=Quaternion.Euler(Range(i,11,0,180)+age*260f,Range(i,12,0,360)+age*240f,age*210f);
                solid.Chip(p,q*Vector3.right*r,q*Vector3.up*r*.51f,q*Vector3.forward*r*1.7f,
                    Readable(DarkWood*.82f),Readable(Wood));
            }
            for(int i=0;i<CombatVisuals.Details(12,5);i++)
            {
                float x=Range(i+37,3,-width*.67f,width*.67f);
                float z=Mathf.Lerp(reach*.53f,reach-.24f,Hash(i+37,4));
                float spread=.085f+.09f*age;
                Vector3 p=new(x,.08f+.21f*Pulse(age+.12f),z);
                volume?.Puff(p,new Vector3(spread,.075f+.085f*age,spread*.8f),Quaternion.identity,
                    Opacity(Readable(Dust*.77f),(.35f+.16f*Detail)*(1f-age*.83f)),
                    ChildhoodIIHazardVolumes.Cloud,t);
            }
        }

        private void CrackGlass(float t)
        {
            float load=Mathf.SmoothStep(0f,1f,t);
            Vector3 center=Face(-.17f,.12f);
            for(int i=0;i<6;i++)
            {
                float a=i*1.0472f+Range(i+19,3,-.25f,.31f);
                float x=Mathf.Cos(a),y=Mathf.Sin(a),open=Mathf.Lerp(.24f,1f,load);
                Vector3 p=Face(x*.25f*open-.11f,y*.24f*open+.10f);
                Vector3 q=Face(x*.51f*open+.09f*y,y*.47f*open-.10f*x);
                Vector3 tip=Face(x*.79f*open,y*.79f*open);
                Color dark=new(.13f,.24f,.29f);
                Rod(center,p,.007f,dark,Glass,.16f);Rod(p,q,.006f,Glass,dark,.24f);Rod(q,tip,.0045f,dark,Glass,.16f);
                if(load>.3f)
                {
                    Vector3 fork=Face((x*.57f+y*.19f)*open,(y*.57f-x*.19f)*open);
                    Rod(q,fork,.0045f,dark,Glass,.12f);
                }
            }
            // Upper edge slivers lift in place and shake. The front fissure
            // remains source-grounded, not a symbol on the surrounding floor.
            for(int i=0;i<5;i++)
            {
                Vector3 p=Source(Range(i+36,3,-.68f,.68f),.98f,-.03f)+Vector3.up*(.015f+.043f*load*Hash(i,4));
                GlassShard(p,Quaternion.Euler(i*27f,17f*i,12f*t),.025f+.016f*load,i,1f);
            }
            volume?.Puff(center,new Vector3(.08f,.09f,.055f),Quaternion.identity,
                Opacity(Readable(Glass),.16f+.15f*load),ChildhoodIIHazardVolumes.Filament,t);
        }

        private struct FloorShard
        {
            internal Vector2 center;
            internal Vector2[] rim;
        }

        // Fractured, nonuniform tessellation is baked once for a mechanism.
        // Ceramic uses irregular stone/tile regions; the wood metric creates
        // elongated splinters. The closed jagged boundary stays inside radius.
        private FloorShard[] BuildFloorShards()
        {
            const int count=17;
            var seeds=new Vector2[count];
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f+Range(i+60,2,-.20f,.20f);
                float r=.81f*Mathf.Sqrt((i+.4f)/count);
                seeds[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
            }
            var boundary=new System.Collections.Generic.List<Vector2>(14);
            for(int i=0;i<14;i++)
            {
                float a=i*Tau/14f;
                float r=.78f+Range(i+11,8,.025f,.11f);
                boundary.Add(new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r);
            }
            var shards=new FloorShard[count];
            float wy=floorCeramic?1f:.38f;
            for(int i=0;i<count;i++)
            {
                var poly=new System.Collections.Generic.List<Vector2>(boundary);
                for(int j=0;j<count;j++)
                {
                    if(i==j)continue;
                    Vector2 delta=seeds[j]-seeds[i],normal=new(delta.x,delta.y*wy);
                    Vector2 mid=(seeds[j]+seeds[i])*.5f;
                    var clipped=new System.Collections.Generic.List<Vector2>(poly.Count+1);
                    for(int k=0;k<poly.Count;k++)
                    {
                        Vector2 a=poly[k],b=poly[(k+1)%poly.Count];
                        float da=Vector2.Dot(a-mid,normal),db=Vector2.Dot(b-mid,normal);
                        if(da<=0)clipped.Add(a);
                        if((da<0&&db>0)||(da>0&&db<0))clipped.Add(Vector2.Lerp(a,b,da/(da-db)));
                    }
                    poly=clipped;
                }
                Vector2 center=Vector2.zero;
                foreach(var p in poly)center+=p;
                center/=Mathf.Max(1,poly.Count);
                shards[i]=new FloorShard{center=center,rim=poly.ToArray()};
            }
            return shards;
        }

        private void BuckledBoards(float radius,float t,bool live)
        {
            if(radius<.10f||floorShards==null)return;
            float load=Mathf.SmoothStep(0f,1f,t);
            for(int i=0;i<floorShards.Length;i++)
            {
                var part=floorShards[i];if(part.rim.Length<3)continue;
                float phase=Hash(i,3)*.65f;
                float wave=live?.38f+.62f*Pulse(Mathf.Repeat(t*.66f+phase,.96f)):
                    Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-phase*.58f)*1.6f));
                float lift=live?.039f+.13f*wave:.009f+.06f*load*wave;
                float tilt=(live?10f+19f*wave:1f+12f*load*wave)*(Hash(i,4)>.5f?1f:-1f);
                Quaternion q=Quaternion.Euler(tilt,Range(i,5,-8f,8f),tilt*.35f*Range(i,6,-1f,1f));
                float gap=live?.91f:.972f-.04f*load;
                // Find true local lowest vertex after pitch; no floating or
                // ground intersection from uniform pivot approximations.
                float minY=0f;
                for(int j=0;j<part.rim.Length;j++)
                {
                    Vector2 xy=(part.rim[j]-part.center)*radius*gap;
                    minY=Mathf.Min(minY,(q*new Vector3(xy.x,0f,xy.y)).y);
                }
                float halfThickness=floorCeramic?.016f:.025f;
                Vector3 center=new(part.center.x*radius,lift-minY+halfThickness,part.center.y*radius);
                FishboneFragment(part,center,q,radius*gap,halfThickness,i,wave,radius);
            }
        }

        private readonly int[] bottomRing=new int[32],topRing=new int[32];
        private void FishboneFragment(FloorShard part,Vector3 p,Quaternion q,float scale,float thickness,int id,float load,float limit)
        {
            int n=part.rim.Length;if(n<3||n>bottomRing.Length)return;
            Vector3 axis=q*Vector3.up*thickness;
            Color top=Readable(floorTop*Range(id,8,.80f,1.22f));
            Color under=Readable(floorUnder*.82f);
            var finish=floorCeramic?AttackSolids.FinishType.Glass:AttackSolids.FinishType.Veneer;
            for(int j=0;j<n;j++)
            {
                Vector2 d=(part.rim[j]-part.center)*scale;
                Vector3 v=p+q*new Vector3(d.x,0,d.y);
                topRing[j]=solid.Sample(RadialClamp(v+axis,limit-.025f),top,finish,part.rim[j].x*.5f+.5f,part.rim[j].y*.5f+.5f);
            }
            for(int j=0;j<n;j++)
            {
                Vector2 d=(part.rim[j]-part.center)*scale;
                Vector3 v=p+q*new Vector3(d.x,0,d.y);
                bottomRing[j]=solid.Sample(RadialClamp(v-axis,limit-.025f),under,finish,part.rim[j].x*.5f+.5f,part.rim[j].y*.5f+.5f);
            }
            int topCenter=solid.Sample(p+axis*(1f+.10f*load),top,finish,part.center.x*.5f+.5f,part.center.y*.5f+.5f);
            int bottomCenter=solid.Sample(p-axis,under,finish,part.center.x*.5f+.5f,part.center.y*.5f+.5f);
            solid.Fan(topCenter,topRing[0],n,true);
            solid.Fan(bottomCenter,bottomRing[0],n,false);
            for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;
                solid.Join(bottomRing[j],topRing[j],bottomRing[k],topRing[k]);
            }
        }

        private void SpringCoil(Vector3 anchor,float radius,float height,float t,bool live)
        {
            const int turns=3;
            int steps=CombatVisuals.Details(52,37);
            Vector3 last=anchor+Vector3.right*radius;
            for(int i=0;i<=steps;i++)
            {
                float u=i/(float)steps,a=u*Tau*turns+.18f*Mathf.Sin(t*5f);
                float flex=1f-.12f*u+.04f*Mathf.Sin(a*.50f);
                float sway=live?Mathf.Sin(t*Tau*1.6f)*Mathf.Exp(-2f*t)*u*.064f:0f;
                Vector3 p=anchor+Ray(a)*radius*flex+Vector3.up*(.012f+height*u)+Vector3.right*sway;
                Vector3 tangent=i==0?new Vector3(-Mathf.Sin(a),.15f,Mathf.Cos(a)):p-last;
                Color metal=Color.Lerp(Iron,Brass,.27f+.25f*Mathf.Abs(Mathf.Sin(a)));
                solid.Ring(p,tangent,.017f,Readable(metal),i==0,i==steps,1f,.05f);
                last=p;
            }
        }

        private void FootFriction(float width,float travelled,float t,bool live)
        {
            float amount=live?Mathf.Min(.38f,travelled):0f;
            int count=CombatVisuals.Details(12,5);
            for(int i=0;i<count;i++)
            {
                float x=Range(i,2,-Mathf.Max(.04f,width-.13f),Mathf.Max(.04f,width-.13f));
                float z=live?Mathf.Max(0f,travelled-amount*Hash(i,3)):0f;
                Vector3 at=live?new Vector3(x,.044f,z):Source(Range(i,4,-.84f,.84f),.055f,.48f);
                float r=Range(i,5,.018f,.035f);
                solid.Chip(at,Vector3.right*r,Vector3.up*(r+.012f),Vector3.forward*r*.85f,Readable(DarkWood),Readable(Dust));
                volume?.Puff(at+Vector3.up*.035f,new Vector3(.061f,.050f,.050f),Quaternion.identity,
                    Opacity(Readable(Dust*.75f),(.17f+.08f*Detail)*(1f-.36f*t)),
                    ChildhoodIIHazardVolumes.Cloud,t);
            }
        }

        private void ReceiverSparks(float t)
        {
            float load=Mathf.SmoothStep(0f,1f,t);
            Color ember=new(.99f,.38f,.075f),gold=new(1f,.68f,.20f);
            int count=CombatVisuals.Details(13,5);
            for(int i=0;i<count;i++)
            {
                Vector3 d=Ray(Range(i+27,2,0,Tau));
                Vector3 at=Source(d.x*.58f,.77f,d.z*.58f);
                Vector3 end=at+d*Range(i+27,3,.07f,.19f)*(1f+.30f*load)+Vector3.up*Range(i+27,4,.10f,.24f);
                Vector3 m=Vector3.Lerp(at,end,.48f)+Vector3.Cross(Vector3.up,d)*Range(i+27,5,-.052f,.055f);
                Color hue=i%4==0?gold:ember;
                FilamentSegment(at,m,.011f,hue,.37f+.5f*load,t);
                FilamentSegment(m,end,.006f,hue,.45f+.35f*load,t);
            }
            Vector3 p=Source(0,.92f,0f);
            volume?.Puff(p,new Vector3(.10f,.095f,.095f)*(1f+.40f*load),Quaternion.identity,
                Opacity(Readable(ember),.35f+.28f*load),ChildhoodIIHazardVolumes.Filament,t);
            volume?.Puff(p+Vector3.up*.12f,new Vector3(.10f,.15f,.12f),Quaternion.identity,
                Opacity(Readable(new Color(.27f,.24f,.20f)),.25f+.18f*load),ChildhoodIIHazardVolumes.Cloud,t);
        }

        private void ReceiverBurst(float radius,float t)
        {
            Color ember=new(1f,.34f,.056f),gold=new(1f,.73f,.22f);
            float heat=Mathf.Exp(-3.9f*t);
            float halo=.23f+.45f*Pulse(Mathf.Min(1f,t+.12f));
            // Compact layered ignition and dust volume. This is the actual
            // receiver location; not a projected orange radial circle.
            volume?.Puff(Vector3.up*(.25f+.13f*t),new Vector3(halo,halo*.70f,halo),Quaternion.identity,
                Opacity(Readable(ember),(.58f+.23f*Detail)*heat*GlowPower),
                ChildhoodIIHazardVolumes.Filament,t);
            volume?.Puff(Vector3.up*(.27f+.15f*t),new Vector3(halo*.52f,halo*.48f,halo*.54f),Quaternion.identity,
                Opacity(Readable(gold),.67f*heat*GlowPower),ChildhoodIIHazardVolumes.Filament,t);
            DustBloom(radius*.83f,t,new Color(.28f,.22f,.18f),.28f,.60f,.42f,18);
            int count=CombatVisuals.Details(36,9);
            for(int i=0;i<count;i++)
            {
                float a=Range(i+103,2,0,Tau);
                Vector3 d=Ray(a);
                float distance=radius*Range(i+103,3,.24f,.84f)*Mathf.Lerp(.77f,1f,t);
                Vector3 b=RadialClamp(d*distance+Vector3.up*(.06f+Range(i+103,4,.15f,.71f)*Pulse(t+.16f)),radius-.07f);
                Vector3 trailing=RadialClamp(b-d*Range(i+103,5,.045f,.22f)*heat-Vector3.up*.027f,radius-.07f);
                FilamentSegment(trailing,b,.006f+heat*.003f,i%4==0?gold:ember,Mathf.Lerp(.5f,.95f,heat),t);
            }
        }

        private void DustBloom(float radius,float t,Color hue,float baseY,float rise,float alpha,int maximum)
        {
            int count=CombatVisuals.Details(maximum,Mathf.Min(4,maximum));
            for(int i=0;i<count;i++)
            {
                float a=Range(i+140,2,0,Tau);
                float size=Range(i+140,3,.11f,.19f)*Mathf.Lerp(.80f,1.50f,t);
                float distance=radius*Range(i+140,4,.15f,.85f)*Mathf.Lerp(.44f,1f,t);
                Vector3 p=RadialClamp(Ray(a)*distance+Vector3.up*(baseY+rise*t*Range(i+140,5,.4f,1f)),radius-size);
                Quaternion q=Quaternion.Euler(i*13f,i*48f,i*19f);
                volume?.Puff(p,new Vector3(size,size*Range(i+140,6,.48f,.85f),size*.86f),q,
                    Opacity(Readable(hue),alpha*(1f-.83f*t)*Range(i+140,7,.55f,1f)),
                    ChildhoodIIHazardVolumes.Cloud,t);
            }
        }

        // Real finite thickness, individual cold highlights on glass.
        private void GlassShard(Vector3 p,Quaternion q,float r,int id,float strength)
        {
            Vector3 x=q*Vector3.right*r,y=q*Vector3.up*r*Range(id+301,4,.84f,1.65f);
            Vector3 thick=q*Vector3.forward*(r*.095f+.004f);
            Vector3 a=p-x*.83f-y*.58f,b=p+x*.67f-y*Range(id+301,8,.42f,.83f);
            Vector3 c=p+x*Range(id+301,9,.10f,.55f)+y*.88f,d=p-x*.42f+y*.38f;
            Color glass=Readable(Color.Lerp(new Color(.21f,.43f,.50f),new Color(.62f,.78f,.83f),Hash(id+301,2))*strength);
            Color backing=Readable(new Color(.12f,.25f,.29f)*strength);
            Color lip=Readable(Color.Lerp(Glass,Chalk,.26f)*strength);
            var f=AttackSolids.FinishType.Glass;
            int s0=solid.Sample(a-thick,backing,f,0,0),s1=solid.Sample(b-thick,backing,f,1,0),
                s2=solid.Sample(c-thick,backing,f,1,1),s3=solid.Sample(d-thick,backing,f,0,1);
            int t0=solid.Sample(a+thick,glass,f,0,0),t1=solid.Sample(b+thick,glass,f,1,0),
                t2=solid.Sample(c+thick,glass,f,1,1),t3=solid.Sample(d+thick,lip,f,0,1);
            solid.Join(s0,s1,s3,s2);solid.Join(t0,t3,t1,t2);
            solid.Join(s0,t0,s1,t1);solid.Join(s1,t1,s2,t2);
            solid.Join(s2,t2,s3,t3);solid.Join(s3,t3,s0,t0);
        }

        private void Shatter(float radius,float t,bool glass,int maximum,float size,float rise)
        {
            if(radius<=.05f)return;
            int count=CombatVisuals.Details(maximum,Mathf.Min(11,maximum));
            float decay=Mathf.Lerp(1f,.24f,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.53f,1f,t)));
            for(int i=0;i<count;i++)
            {
                float a=Range(i+200,2,0,Tau);
                float r=size*Range(i+200,3,.42f,1.18f)*decay;
                float margin=Mathf.Max(.065f,r*2.35f);
                // Instantaneous radial hit already occurred at frame zero.
                // Pieces start dispersed and follow ballistic trajectories.
                float startFraction=Range(i+200,4,.13f,.78f);
                if(i%7==0)startFraction=.90f;
                float lastFraction=Mathf.Min(.96f,startFraction+Range(i+200,5,.10f,.38f));
                float dist=Mathf.Max(.015f,radius-margin)*Mathf.Lerp(startFraction,lastFraction,t*(2f-t));
                float startY=rise*Range(i+200,6,.25f,.90f);
                float y=Mathf.Lerp(startY,r*.95f,t)+rise*Range(i+200,7,.18f,.61f)*4f*t*(1f-t);
                Vector3 p=RadialClamp(Ray(a)*dist+Vector3.up*(y+r*.24f),radius-margin);
                Quaternion spin=Quaternion.Euler(Range(i+200,9,0,360)+Range(i+200,10,170,490)*t,
                    Range(i+200,11,0,360)+Range(i+200,12,180,360)*t,Range(i+200,13,0,360)+t*284f);
                if(glass&&i%6!=0)
                {
                    GlassShard(p,spin,r,i,1f);
                    if(i%4==0&&t<.81f)
                        volume?.Puff(p,new Vector3(r*.73f,r*.38f,r*.55f),spin,
                            Opacity(Readable(Glass),.17f*(1f-t*.75f)*GlowPower),
                            ChildhoodIIHazardVolumes.Filament,t);
                }
                else
                {
                    Color dark,light;
                    if(glass){dark=DarkWood*.85f;light=Wood;}
                    else if(kind==ChildhoodIIHazardKind.Floor){dark=floorUnder;light=floorTop*.93f;}
                    else if(kind==ChildhoodIIHazardKind.Explosive){dark=Iron*.49f;light=i%5==1?Heat:Brass*.67f;}
                    else{dark=Iron;light=Brass;}
                    solid.Chip(p,spin*Vector3.right*r,spin*Vector3.up*r*Range(i+200,14,.32f,.67f),
                        spin*Vector3.forward*r*Range(i+200,15,1.18f,1.62f),Readable(dark),Readable(light));
                }
            }
        }
    }
}
