using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    // Only the second-floor authored scenery participates. Interactive sites, doors,
    // pickup levitation, boss arenas and optical projector assemblies are not furniture.
    // Run after room scaling/cutouts and native visual fitting, while the room is dormant.
    internal static class ChildhoodIIPlacement
    {
        private enum Mode { Floor, Wall, WallFloor }
        private readonly struct Edge
        {
            internal readonly int Axis, Sign;
            internal readonly float Coordinate, Low, High, Surface;
            internal Edge(int axis, int sign, float coordinate, float low, float high, float surface=float.NaN)
            { Axis=axis; Sign=sign; Coordinate=coordinate; Low=low; High=high; Surface=surface; }
            internal float Yaw => Axis==2 ? (Sign>0?0:180) : (Sign>0?90:270);
        }
        private sealed class Article
        {
            internal Transform[] Parts;
            internal Mode Mode;
            internal string Name => Parts[0].name;
        }

        // Real authored model names, not generic guesses based on arbitrary child meshes.
        private static readonly HashSet<string> Wall = new(StringComparer.Ordinal)
        {
            "Clock with no numbers", "Splintered triple frame", "Swollen photograph frame",
            "Wall mirror splinter", "Pinboard of erasures", "Hall sequence meter",
            "Torn family photograph", "Stopped wall clock", "Print with its middle torn out",
            "Frame half a metre under the watermark", "Print from the same sitting",
            "Last frame on the shelf", "Looped water pipe", "Painted supply pipe",
            "Wet contact sheets (west)", "Unlabelled contact sheets (east)", "Lower print wire",
            "Photographs reflected backwards", "Claims without owners", "Waterline on the wall"
        };
        private static readonly HashSet<string> WallFloor = new(StringComparer.Ordinal)
        {
            "Accordion radiator", "Dry radiator", "Door frame that stretches", "Crooked basin",
            "Hollow enamel bath", "Glass medicine shelf", "Scuffed marble shelf", "Wonky armoire",
            "Narrow sprung cot", "Hollow nightstand", "Collapsed sideboard", "Tall pendulum cabinet",
            "Chair without back", "Inverted armchair", "Inverted table", "Rounded CRT with mute dial",
            "Long tuning receiver", "Small toy chest lid", "Over-tall side chair", "Hooped hall table",
            "Chair turned away", "Narrow and too long", "Upright toy trunk", "Swollen wardrobe",
            "Chair with the wrong proportions", "Chair at the far end of the ceiling", "Table like a high shelf",
            "Shelf under a swollen television", "Split level shelf", "Waiting chair", "Child chair alone",
            "Closed swollen chest", "Desk with crooked legs", "Pulled-off wardrobe door",
            "Service shutters", "Rail and keys", "Laundry frame", "Repair cart", "Supply workshop",
            "Clockmaker bench", "Mirror repair stall", "Reel shelves", "Pressing boards", "Collapsed puppet booth",
            "School wall pieces", "Open plumbing", "Drying negatives", "Ribbon crate",
            "Tarnished bargain mirror", "Buckled curtain", "IronChildBed", "HardshellSuitcase",
            "Unsteady telephone stand", "Split wardrobe panel", "Stripped backboard", "Loose cabinet fronts"
        };
        private static readonly HashSet<string> Floor = new(StringComparer.Ordinal)
        {
            "One toy left on the landing", "Rag rabbit fallen over", "Face to the wall", "Left behind at the rug",
            "Crushed storage boxes", "Soft toy loop", "Stack of school notebooks", "Railway ramp segments",
            "Toy wind-up snail", "Heavy rug with turned edge", "Drain plate", "Picture fallen onto floor",
            "Frame below the handrail", "Reverse print", "Small frame under the bed", "Crumpled print next to the chair",
            "Split toy block", "Gift wrapping folded inward", "Oil cloth remnant", "Scrap of floor lifted by damp"
        };
        private static bool IsGroup(Transform t) =>
            t.name=="Furnishings" || t.name=="Atmosphere authoring" || t.name=="Authored set" ||
            (t.name.StartsWith("Childhood II ",StringComparison.Ordinal)&&t.name.EndsWith("traces of use",StringComparison.Ordinal)) || t.name.StartsWith("Authoring",StringComparison.Ordinal) &&
            (t.name.Contains("Distorted furnishings")||t.name.Contains("Scars and floor traces")) || t.name=="Silver nitrate darkroom" ||
            t.name=="Loose silvering on the wall" || t.name=="Stall with weighted drawers";

        internal static int Apply(Transform room, string id, Vector2 size, Vector4[] cuts, Vector3[] protectedPoints,
            Func<bool> routesClear)
        {
            if (!room || !id.StartsWith("ch2-",StringComparison.Ordinal)) return 0;
            var articles=new List<Article>();
            var all=new List<Transform>();
            foreach (Transform group in room)
            {
                if (!IsGroup(group) || !ActiveBelow(group,room)) continue;
                var parts=group.Cast<Transform>().Where(p=>ActiveBelow(p,room)&&GetBounds(room,new[]{p},out _)).ToArray();
                all.AddRange(parts);
                var claimed=new HashSet<Transform>();
                void Add(Mode mode, params Transform[] set)
                {
                    if(set.Length==0 || set.Any(p=>!p || claimed.Contains(p))) return;
                    foreach(var p in set)claimed.Add(p);
                    articles.Add(new Article{Parts=set,Mode=mode});
                }
                Transform Find(string n)=>parts.FirstOrDefault(p=>p.name==n&&!claimed.Contains(p));
                void Bundle(string anchor, params string[] children)
                {
                    var primary=Find(anchor);
                    if(!primary)return;
                    Add(Mode.WallFloor,new[]{primary}.Concat(children.Select(Find).Where(p=>p)).ToArray());
                }
                // Supports and accessories are rigid semantic arrangements, never independent props.
                Bundle("Narrow sprung cot","Misshapen headboard","Soft toy loop","Hollow nightstand");
                Bundle("Hollow enamel bath","Buckled curtain","Looped water pipe");
                Bundle("Narrow and too long","Truck whose wheels don't touch","Small frame under the bed");
                Bundle("Table like a high shelf","Toy on the high table");
                Bundle("Desk with crooked legs","Birthday toy under the frame");
                // The live telephone interaction follows the actual phone transform. Move the
                // telephone and its supporting table as a single unit, not independently.
                Bundle("Unsteady telephone stand","RotaryTelephone");
                Bundle("Shelf under a swollen television","Tall CRT");
                Bundle("Split level shelf","Smaller set facing the wall");
                if(group.name=="Atmosphere authoring")
                    Bundle("Collapsed sideboard","Rounded CRT with mute dial");
                var nightstand=Find("Hollow nightstand");
                if(nightstand && id=="ch2-drawing-wall")
                {
                    var book=parts.Where(p=>p.name=="Stack of school notebooks"&&!claimed.Contains(p))
                        .OrderBy(p=>(p.position-nightstand.position).sqrMagnitude).FirstOrDefault();
                    if(book)Add(Mode.WallFloor,nightstand,book);
                }
                var cabinet=parts.Where(p=>p.name is "Warped cabinet carcass" or "Loose enamel door" or "Pull handle" or "Magnet holding a scratched photo").ToArray();
                Add(Mode.WallFloor,cabinet);
                var benches=parts.Where(p=>p.name=="Collapsed row of benches").ToArray();
                Add(Mode.WallFloor,benches);
                var stairs=parts.Where(p=>p.name is "Compressed landing tread" or "Bent stair baluster" or "Handrail out of line").ToArray();
                Add(Mode.WallFloor,stairs);
                var pipe=parts.Where(p=>p.name is "Painted supply pipe" or "Old pipe collar" or "Low pipe return").ToArray();
                Add(Mode.WallFloor,pipe);
                foreach(var p in parts)
                {
                    if(claimed.Contains(p))continue;
                    // The previously cleared beam and screen must remain aligned and unobstructed.
                    if(id=="ch2-faded-projection" && p.name is "Reel shelves" or "Scuffed marble shelf")continue;
                    if(Wall.Contains(p.name))Add(Mode.Wall,p);
                    else if(WallFloor.Contains(p.name))Add(Mode.WallFloor,p);
                    else if(Floor.Contains(p.name))Add(Mode.Floor,p);
                }
            }

            var edges=Edges(room,size,cuts);
            var wallArtKeepouts=FamilyPortrait.Environment.RoomRelief.SecondFloorWallArtKeepouts(id,size,cuts);
            // Use the physical visible footprint, including actual imported fitted meshes.
            // Non-candidate props are obstacles; reset only the candidate's own old footprint.
            var occupied=new Dictionary<Transform,Bounds>();
            foreach(var p in all)
                if(GetBounds(room,new[]{p},out var b)&&b.max.y>.12f)occupied[p]=b;
            // Direct inherited shell decorative assemblies: reserve their substantial volumes
            // without treating the floor, actual wall modules, door triggers or lights as props.
            var shell=room.Find("Cold apartment shell");
            if(shell)
                foreach(Transform p in shell)
                    if(!p.name.StartsWith("Floor",StringComparison.Ordinal)&&p.name!="Walls and openings"&&
                        ActiveBelow(p,room)&&GetBounds(room,new[]{p},out var b)&&b.max.y>.12f&&
                        b.size.x<size.x*.6f&&b.size.z<size.y*.6f)occupied[p]=b;

            foreach(Transform fixedRoot in room)
                if(fixedRoot!=shell&&!IsGroup(fixedRoot)&&ActiveBelow(fixedRoot,room)&&
                    GetBounds(room,new[]{fixedRoot},out var fixedBounds)&&fixedBounds.max.y>.12f&&
                    fixedBounds.size.x<size.x*.6f&&fixedBounds.size.z<size.y*.6f)
                    occupied[fixedRoot]=fixedBounds;

            int moved=0;
            // Primary furniture before small wall ornaments; leave floor scraps for last.
            foreach(var a in articles.OrderBy(a=>a.Mode==Mode.WallFloor?0:a.Mode==Mode.Wall?1:2))
            {
                var old=a.Parts.Select(p=>(p.position,p.rotation,p.localScale)).ToArray();
                foreach(var p in a.Parts)occupied.Remove(p);
                if(!GetBounds(room,a.Parts,out Bounds original))continue;
                if(a.Name=="Chair at the far end of the ceiling")
                {
                    var p=a.Parts[0];p.rotation=room.rotation*Quaternion.Euler(0,138,0);
                }
                float? mountedYaw=null;
                if(a.Mode==Mode.Floor)
                {
                    // Keep the artists' floor composition; remove genuine suspension or burial,
                    // not the millimetres of recess/curled cloth deliberately sculpted into it.
                    if(GetBounds(room,a.Parts,out Bounds floor) && (floor.min.y>.055f||floor.min.y<-.12f))
                        Shift(room,a.Parts,new Vector3(0,.006f-floor.min.y,0));
                    if(!GetBounds(room,a.Parts,out var grounded)||!Inside(grounded,size,cuts)||
                        Vector3.Distance(old[0].position,a.Parts[0].position)>.001f&&!routesClear())
                        Restore();
                }
                else
                {
                    var p=a.Parts[0];
                    if(a.Name=="Door frame that stretches" && GetBounds(room,a.Parts,out var tallDoor) && tallDoor.size.y>2.95f)
                        p.localScale*=2.95f/tallDoor.size.y;
                    if(a.Mode==Mode.Wall && GetBounds(room,a.Parts,out var tallFrame) && tallFrame.size.y>2.65f)
                        p.localScale*=2.60f/tallFrame.size.y;
                    // Authoring tilts are not wall orientation. In particular old spindle chairs
                    // must sit on their legs; keep the modeled distortion, remove root lean.
                    if(a.Parts.Length==1 && IsChair(a.Name))
                    {
                        Vector3 heading=room.InverseTransformDirection(p.forward);
                        if(heading.x*heading.x+heading.z*heading.z>.1f)
                            p.rotation=room.rotation*Quaternion.Euler(0,Yaw(heading),0);
                    }
                    var pose=a.Parts.Select(t=>(t.position,t.rotation)).ToArray();
                    float backYaw=BackYaw(room,a);
                    bool reversible=AxisOnly(a.Name);
                    var candidates=new List<(float score,Vector3 delta,Edge edge)>();

                    void Mount(Edge edge)
                    {
                        // Reset every part on every candidate. A group is rigid: rotating only
                        // its first root would separate phone/table, handles/doors or TV/stand.
                        for(int i=0;i<a.Parts.Length;i++)
                        {
                            a.Parts[i].position=pose[i].position;
                            a.Parts[i].rotation=pose[i].rotation;
                        }
                        float delta=Mathf.DeltaAngle(backYaw,edge.Yaw);
                        if(reversible && Mathf.Abs(delta)>90f)
                            delta=Mathf.DeltaAngle(backYaw,edge.Yaw+180f);
                        if(a.Mode==Mode.Wall)
                        {
                            float front=a.Name=="Stopped wall clock"?180f:0f;
                            float originalRoll=(Quaternion.Inverse(room.rotation)*pose[0].rotation).eulerAngles.z;
                            float roll=Mathf.Clamp(Mathf.DeltaAngle(0,originalRoll),-6f,6f);
                            p.rotation=room.rotation*Quaternion.Euler(0,edge.Yaw+front,roll);
                            return;
                        }
                        Quaternion turn=Quaternion.AngleAxis(delta,room.up);
                        Vector3 pivot=pose[0].position;
                        for(int i=0;i<a.Parts.Length;i++)
                        {
                            a.Parts[i].position=pivot+turn*(pose[i].position-pivot);
                            a.Parts[i].rotation=turn*pose[i].rotation;
                        }
                        // A TV itself may have been deliberately twisted in its authored slot.
                        // Point the actual glass toward the room, not toward the plaster.
                        foreach(var screen in a.Parts.Where(t=>IsTelevision(t.name)))
                        {
                            float tvBack=TelevisionBackYaw(room,screen);
                            float tvTurn=Mathf.DeltaAngle(tvBack,edge.Yaw);
                            if(Mathf.Abs(tvTurn)>.2f && GetBounds(room,new[]{screen},out var box))
                            {
                                Vector3 center=room.TransformPoint(box.center);
                                Quaternion q=Quaternion.AngleAxis(tvTurn,room.up);
                                screen.position=center+q*(screen.position-center);
                                screen.rotation=q*screen.rotation;
                            }
                        }
                    }
                    // Search only wall-adjacent slots; take nearest appropriate point. Leave
                    // small clearance at mouldings and use recessed returns in shaped rooms.
                    foreach(var e in edges)
                    {
                        if(id=="ch2-faded-projection"&&a.Name=="Drying negatives"&&(e.Axis!=0||e.Sign<0))continue;
                        Mount(e);
                        if(!GetBounds(room,a.Parts,out Bounds b))continue;
                        int axis=e.Axis,tangent=axis==0?2:0;
                        float wallInset=a.Mode==Mode.Wall?.153f:.21f;
                        // The room floor reaches the inner side of the actual .22m wall; the
                        // plaster face sits a little inside the edge. Leave <3cm at back.
                        float back=e.Sign>0?b.max[axis]:b.min[axis];
                        float contact=float.IsNaN(e.Surface) ? e.Coordinate-e.Sign*wallInset :
                            e.Surface-e.Sign*(a.Mode==Mode.Wall?.012f:.065f);
                        contact=e.Sign>0?Mathf.Min(contact,e.Coordinate-.012f):Mathf.Max(contact,e.Coordinate+.012f);
                        float normal=contact-back;
                        float halfWidth=b.extents[tangent];
                        float lo=e.Low+halfWidth+.16f, hi=e.High-halfWidth-.16f;
                        if(hi<lo)continue;
                        float mountTop=e.Axis==2&&e.Sign>0&&b.size.y<=1.8f?2.16f:2.88f;
                        float height=a.Mode==Mode.Wall?
                            Mathf.Clamp(b.min.y,Mathf.Min(.70f,Mathf.Max(.12f,mountTop-b.size.y)),Mathf.Max(.12f,mountTop-b.size.y)) - b.min.y:
                            .006f-b.min.y;
                        if(a.Mode==Mode.Wall && b.size.y>2.65f)height=.10f-b.min.y;
                        int steps=Mathf.Max(1,Mathf.CeilToInt((hi-lo)/.23f));
                        for(int i=-1;i<=steps;i++)
                        {
                            float center=i<0?Mathf.Clamp(original.center[tangent],lo,hi):Mathf.Lerp(lo,hi,i/(float)steps);
                            int levels=a.Mode==Mode.Wall?3:1;
                            for(int level=0;level<levels;level++)
                            {
                                Vector3 d=Vector3.zero;d[axis]=normal;d[tangent]=center-b.center[tangent];
                                d.y=level==0?height:level==1?Mathf.Max(.35f,mountTop-b.size.y)-b.min.y:.35f-b.min.y;
                                Bounds target=b;target.center+=d;
                                if(id=="ch2-faded-projection"&&a.Name=="Drying negatives"&&target.min.x<5.6f)continue;
                                if(!Inside(target,size,cuts)||!Clear(target,occupied,protectedPoints,size)||
                                    wallArtKeepouts.Any(b=>(a.Mode==Mode.Wall || b.size.y>2.5f)&&b.Intersects(target)))continue;
                                float score=(target.center-original.center).sqrMagnitude;
                                // A small preference for the authored wall, never for a diagonal
                                // or backwards-facing model. All accepted poses are wall-aligned.
                                float turn=Mathf.Abs(Mathf.DeltaAngle(backYaw,e.Yaw));
                                if(reversible)turn=Mathf.Min(turn,180f-turn);
                                if(a.Mode==Mode.WallFloor)score+=.4f*turn/90f;
                                candidates.Add((score,d,e));
                            }
                        }
                    }
                    bool found=false;
                    foreach(var candidate in candidates.Distinct().OrderBy(c=>c.score).Take(24))
                    {
                        Mount(candidate.edge);
                        Shift(room,a.Parts,candidate.delta);
                        if(routesClear()){found=true;mountedYaw=candidate.edge.Yaw;break;}
                    }
                    if(!found)
                    {
                        Restore();
                        if(a.Name=="Chair at the far end of the ceiling")
                            p.rotation=room.rotation*Quaternion.Euler(0,138,0);
                        // A heavily furnished narrow corridor may have no legal edge
                        // large enough. Keep the existing horizontal footprint and
                        // correct floor support if that does not compromise routes.
                        if(a.Mode==Mode.WallFloor && GetBounds(room,a.Parts,out var floor)&&
                            (floor.min.y>.055f||floor.min.y<-.12f))
                        {
                            Shift(room,a.Parts,new Vector3(0,.006f-floor.min.y,0));
                            if(!routesClear())Restore();
                        }
                    }
                }
                #if UNITY_EDITOR
                if(System.Environment.GetEnvironmentVariable("FP_CH2_LAYOUT_AUDIT_DIR") is {Length:>0}&&GetBounds(room,a.Parts,out var audit))
                {
                    float gap=float.PositiveInfinity,contactGap=float.PositiveInfinity;
                    foreach(var edge in edges)
                    {
                        int axis=edge.Axis,tangent=axis==0?2:0;
                        if(audit.min[tangent]<edge.Low-.02f||audit.max[tangent]>edge.High+.02f)continue;
                        float back=edge.Sign>0?audit.max[axis]:audit.min[axis];
                        gap=Mathf.Min(gap,Mathf.Abs(edge.Coordinate-back));
                        float surface=float.IsNaN(edge.Surface)?edge.Coordinate-edge.Sign*.14f:edge.Surface;
                        contactGap=Mathf.Min(contactGap,Mathf.Abs(surface-back));
                    }
                    if(mountedYaw.HasValue && a.Mode==Mode.WallFloor)
                        Debug.Log($"FP_CH2_FACING {id}|{a.Name}|target={mountedYaw.Value:F1}|back={BackYaw(room,a):F1}|axisOnly={AxisOnly(a.Name)}");
                    Debug.Log($"FP_CH2_CONTACT {id}|{a.Name}|{a.Mode}|bottom={audit.min.y:F3}|edge={gap:F3}|contact={contactGap:F3}|parts={a.Parts.Length}|center={audit.center:F3}");
                }
                #endif
                for(int i=0;i<a.Parts.Length;i++)
                {
                    var q=a.Parts[i];
                    if(GetBounds(room,new[]{q},out var final)&&final.max.y>.12f)occupied[q]=final;
                    if(Vector3.Distance(old[i].position,q.position)>.025f||Quaternion.Angle(old[i].rotation,q.rotation)>1f)moved++;
                }
                void Restore()
                {
                    for(int i=0;i<a.Parts.Length;i++)
                    { a.Parts[i].position=old[i].position;a.Parts[i].rotation=old[i].rotation;a.Parts[i].localScale=old[i].localScale; }
                }
            }
            return moved;
        }

        private static float Yaw(Vector3 back)
        {
            back.y=0f;
            return back.sqrMagnitude>.0001f?Mathf.Atan2(back.x,back.z)*Mathf.Rad2Deg:0f;
        }

        private static bool IsChair(string name) => name is
            "Chair without back" or "Inverted armchair" or "Over-tall side chair" or
            "Chair turned away" or "Chair with the wrong proportions" or "Chair at the far end of the ceiling" or
            "Waiting chair" or "Child chair alone";
        private static bool IsTelevision(string name) => name is
            "Tall CRT" or "Smaller set facing the wall" or "Rounded CRT with mute dial";

        // These are symmetric floor arrangements: either direction along the wall is valid,
        // but the long axis must be parallel rather than sticking into the playing area.
        private static bool AxisOnly(string name) => name is
            "Compressed landing tread" or "Collapsed row of benches" or "Painted supply pipe" or
            "Loose cabinet fronts" or "Ribbon crate" or "HardshellSuitcase" or
            "Dry radiator" or "Accordion radiator" or "Laundry frame" or "Pressing boards";

        private static float BackYaw(Transform room, Article a)
        {
            Transform p=a.Parts[0];
            Vector3 local=room.InverseTransformDirection(p.forward);
            // Stage04 roots use Z-up geometry; the installed native furniture is Y-up
            // under the explicit 90-degree import basis. The headboard is the back.
            if(a.Name is "IronChildBed" or "HardshellSuitcase" && Mathf.Abs(local.y)>.7f)
                local=room.InverseTransformDirection(p.rotation*Quaternion.Euler(90,0,0)*Vector3.forward);
            if(a.Name=="Dry radiator")local=-local;
            if(a.Name=="Narrow sprung cot")
            {
                var head=a.Parts.FirstOrDefault(t=>t.name=="Misshapen headboard");
                if(head) local=room.InverseTransformVector(head.position-p.position);
            }
            if(a.Name=="Warped cabinet carcass")
            {
                // Use the physical door side, not the first skewed individual cabinet.
                var cabinets=a.Parts.Where(t=>t.name=="Warped cabinet carcass").ToArray();
                var doors=a.Parts.Where(t=>t.name=="Loose enamel door").ToArray();
                if(cabinets.Length>0&&doors.Length>0)
                {
                    Vector3 cc=Vector3.zero,dc=Vector3.zero;
                    foreach(var t in cabinets)cc+=room.InverseTransformPoint(t.position);
                    foreach(var t in doors)dc+=room.InverseTransformPoint(t.position);
                    Vector3 physicalBack=cc/cabinets.Length-dc/doors.Length;
                    if(Vector2.SqrMagnitude(new Vector2(physicalBack.x,physicalBack.z))>.02f)
                        local=Mathf.Abs(physicalBack.x)>Mathf.Abs(physicalBack.z)?
                            Vector3.right*Mathf.Sign(physicalBack.x):Vector3.forward*Mathf.Sign(physicalBack.z);
                }
            }
            if(AxisOnly(a.Name) && GetBounds(room,a.Parts,out var bounds))
            {
                // Derive tangent from the entire assembled row, not a component's pivot.
                // All these arrangements have a horizontal dominant axis.
                local=bounds.size.x>=bounds.size.z?Vector3.forward:Vector3.right;
            }
            return Yaw(local);
        }

        private static float TelevisionBackYaw(Transform room,Transform tv)
        {
            Transform screen=null,cabinet=null;
            foreach(var renderer in tv.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!renderer.enabled||!ActiveBelow(renderer.transform,room))continue;
                if(renderer.name is "ScreenGlass" or "Convex cold glass")screen=renderer.transform;
                if(renderer.name is "Cabinet" or "Monitor body")cabinet=renderer.transform;
            }
            if(screen&&cabinet&&GetBounds(room,new[]{screen},out var front)&&GetBounds(room,new[]{cabinet},out var body))
            {
                Vector3 back=body.center-front.center;
                if(back.x*back.x+back.z*back.z>.001f)return Yaw(back);
            }
            return Yaw(room.InverseTransformDirection(tv.forward));
        }

        private static List<Edge> Edges(Transform room,Vector2 size,Vector4[] cuts)
        {
            float x=size.x*.5f,z=size.y*.5f;
            var result=new List<Edge>{new(2,1,z,-x,x),new(2,-1,-z,-x,x),new(0,1,x,-z,z),new(0,-1,-x,-z,z)};
            foreach(var c in cuts)
            {
                bool west=c.x<0,north=c.y>0;
                result.Add(new Edge(2,north?1:-1,north?c.y:c.w,c.x,c.z));
                result.Add(new Edge(0,west?-1:1,west?c.z:c.x,c.y,c.w));
            }
            // Read the interior plaster plane from the actual mesh after resizing/cutting.
            Transform shell=room.Find("Cold apartment shell");
            Transform wallRoot=shell?shell.Find("Walls and openings"):null;
            if(wallRoot)
            {
                var walls=new List<Bounds>();
                foreach(var f in wallRoot.GetComponentsInChildren<MeshFilter>(true))
                    if(f.sharedMesh && f.name.StartsWith("WallStraight",StringComparison.Ordinal) &&
                        ActiveBelow(f.transform,room)&&GetBounds(room,new[]{f.transform},out var b)&&b.size.y>1.0f)
                        walls.Add(b);
                for(int i=0;i<result.Count;i++)
                {
                    var e=result[i];int axis=e.Axis,tangent=axis==0?2:0;
                    var surfaces=walls.Where(b=>b.size[tangent]>b.size[axis]*2f&&
                        Mathf.Abs(b.center[axis]-e.Coordinate)<.55f&&
                        Mathf.Min(b.max[tangent],e.High)-Mathf.Max(b.min[tangent],e.Low)>.25f)
                        .Select(b=>e.Sign>0?b.min[axis]:b.max[axis]).OrderBy(x=>x).ToArray();
                    if(surfaces.Length>0)result[i]=new Edge(axis,e.Sign,e.Coordinate,e.Low,e.High,surfaces[surfaces.Length/2]);
                }
            }
            return result;
        }
        private static bool Inside(Bounds b,Vector2 dims,Vector4[] cuts) =>
            b.min.x>=-dims.x*.5f+.010f && b.max.x<=dims.x*.5f-.010f &&
            b.min.z>=-dims.y*.5f+.010f && b.max.z<=dims.y*.5f-.010f &&
            !RoomShapeShell.Outside(b,cuts);

        private static bool Clear(Bounds target,Dictionary<Transform,Bounds> occupied,Vector3[] points,Vector2 dims)
        {
            // Reserve every doorway's full approach, even if a future seed opens it.
            if((
                target.min.x<1.30f && target.max.x>-1.30f &&
                    (target.max.z>dims.y*.5f-2.1f || target.min.z<-dims.y*.5f+2.1f) ||
                target.min.z<1.30f && target.max.z>-1.30f &&
                    (target.max.x>dims.x*.5f-2.1f || target.min.x<-dims.x*.5f+2.1f)))return false;
            if(target.min.y<1.4f)
                foreach(var p in points)
                    if(target.SqrDistance(new Vector3(p.x,target.center.y,p.z))<.70f*.70f)return false;
            foreach(var b in occupied.Values)
            {
                float dx=Mathf.Min(target.max.x,b.max.x)-Mathf.Max(target.min.x,b.min.x);
                float dz=Mathf.Min(target.max.z,b.max.z)-Mathf.Max(target.min.z,b.min.z);
                float dy=Mathf.Min(target.max.y,b.max.y)-Mathf.Max(target.min.y,b.min.y);
                if(dx>.025f&&dz>.025f&&dy>.025f)return false;
            }
            return true;
        }

        private static void Shift(Transform room,Transform[] parts,Vector3 delta)
        {
            Vector3 world=room.TransformVector(delta);
            foreach(var p in parts)p.position+=world;
        }

        internal static bool ActiveBelow(Transform t,Transform room)
        {
            for(;t&&t!=room;t=t.parent)if(!t.gameObject.activeSelf)return false;
            return true;
        }
        internal static bool GetBounds(Transform room,Transform[] parts,out Bounds bounds)
        {
            bounds=default;bool have=false;
            foreach(var part in parts)
            foreach(var f in part.GetComponentsInChildren<MeshFilter>(true))
            {
                var r=f.GetComponent<MeshRenderer>();
                if(!f.sharedMesh||!r||!r.enabled||!ActiveBelow(f.transform,room))continue;
                Bounds b=f.sharedMesh.bounds;
                Matrix4x4 m=room.worldToLocalMatrix*f.transform.localToWorldMatrix;
                for(int i=0;i<8;i++)
                {
                    var v=m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3(
                        (i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                    if(!have){bounds=new Bounds(v,Vector3.zero);have=true;}else bounds.Encapsulate(v);
                }
            }
            return have;
        }
    }
}
