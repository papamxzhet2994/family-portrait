using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // One art-only batch per actual room. Its marks are dry, non-interactive,
    // use an ID-local random stream and never consume the run's procedural RNG.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class RoomFloorHistory : MonoBehaviour
    {
        private const string NodeName = "Room floor history";
        private const int StampLimit = 22;
        private Mesh mesh;
        private readonly List<Vector3> vertices = new(StampLimit*4);
        private readonly List<Vector2> uv = new(StampLimit*4);
        private readonly List<Vector4> attributes = new(StampLimit*4);
        private readonly List<int> indices = new(StampLimit*6);

        internal enum Mark { Drag, Shoe, Mop, Radiator, SettledWear }

        internal static void Build(Transform parent,string id,Vector2 size,ReadOnlySpan<Vector4> cutouts)
        {
            if (!parent || string.IsNullOrEmpty(id) || Mathf.Min(size.x,size.y)<5f) return;
            var material = Resources.Load<Material>("RoomFloorHistory");
            if (!material) return;
            var node = parent.Find(NodeName);
            RoomFloorHistory history;
            if (node)
            {
                history = node.GetComponent<RoomFloorHistory>();
                if (!history) return;
            }
            else
            {
                var go = new GameObject(NodeName,typeof(MeshFilter),typeof(MeshRenderer),typeof(RoomFloorHistory));
                go.transform.SetParent(parent,false);
                history = go.GetComponent<RoomFloorHistory>();
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            history.Rebuild(parent,id,size,cutouts);
        }

        // Raised school paint/inlays reach .055m; this plane never intersects
        // their faces. LoosePages uses .055 and .012 on the earlier floors.
        internal static float HeightFor(string id) =>
            id.StartsWith("school1-",StringComparison.Ordinal) ? .066f : .015f;

        internal static bool WetRoom(string id) => id is
            "living-after" or "exchange" or "ch2-missing-water" or "ch2-sideways-kitchen" or
            "ch2-stretched-hall" or "school1-toilets" or "school1-medical" or "school1-chemistry" or
            "school1-canteen" or "school1-counter" or "school1-janitor-annex" or "school1-service-closet" or
            "school1-back-stairs" or "school1-workshop";

        private void Rebuild(Transform parent,string id,Vector2 size,ReadOnlySpan<Vector4> cutouts)
        {
            if (!mesh)
            {
                mesh = new Mesh { name = "Room floor history mesh" };
                mesh.hideFlags = HideFlags.DontSave;
                GetComponent<MeshFilter>().sharedMesh = mesh;
            }
            mesh.Clear();
            vertices.Clear(); uv.Clear(); attributes.Clear(); indices.Clear();
            bool school = id.StartsWith("school1-",StringComparison.Ordinal);
            bool arena = id.EndsWith("-arena",StringComparison.Ordinal) ||
                id is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited" or "school1-assembly-hall";
            bool passage = id.Contains("hall",StringComparison.Ordinal) || id.Contains("corridor",StringComparison.Ordinal) ||
                id is "school1-vestibule" or "school1-cloakroom" or "school1-back-stairs";
            uint seed = 2166136261u;
            unchecked { foreach(char c in id) seed = (seed ^ c)*16777619u; }
            var random = new System.Random(unchecked((int)seed));
            var half = size*.5f;
            float height = HeightFor(id);

            float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
            Vector2 Corner(int v,float x,float z) =>
                new((v&1)==0 ? x : -x,(v&2)==0 ? z : -z);

            // Scrapes are tied to the strips beside the furniture, not a random
            // noise overlay over the centre of every arena.
            int first = random.Next(4);
            for (int i=0;i<(arena ? 1 : passage ? 2 : 3);i++)
            {
                int corner=(first+i)%4;
                Vector2 c=Corner(corner,half.x*Range(.54f,.69f),half.y*Range(.43f,.64f));
                float a=Range(-20,20)+(corner%2==0?90:0);
                Add(c,new Vector2(Range(.46f,.68f),Range(.88f,1.43f)),a,
                    Mark.Drag,school ? .34f : .28f,height,size,cutouts,Range(0,1));
            }

            // Sparse old tread impressions off the central door lanes. The
            // alternate heel/toe stamp and stagger preserve a plausible gait.
            int trails=arena?0:passage?2:1;
            for (int trail=0;trail<trails;trail++)
            {
                int corner=(first+trail*2+1)%4;
                Vector2 c=Corner(corner,half.x*.52f,half.y*.61f);
                float sx=(corner&1)==0?-1f:1f, sz=(corner&2)==0?-1f:1f;
                Vector2 direction = new Vector2(sx*.38f,sz*.92f).normalized;
                Vector2 tangent = new(-direction.y,direction.x);
                float heading=Mathf.Atan2(direction.x,direction.y)*Mathf.Rad2Deg;
                int count=passage?5:4;
                for(int i=0;i<count;i++)
                {
                    Vector2 at=c+direction*((i-(count-1)*.5f)*.38f)+tangent*((i&1)==0?-.115f:.115f);
                    Add(at,new Vector2(Range(.20f,.24f),Range(.37f,.43f)),heading+((i&1)==0?-7:7)+Range(-5,5),
                        Mark.Shoe,Range(.17f,.31f)*(passage?1f:.88f),height,size,cutouts,Range(0,1));
                }
            }

            // Wet/mopped floors are opt-in. The diffuse broken wipe stays away
            // from centre and leaves no crisp puddle boundary to read as hazard.
            if(WetRoom(id))
                for(int i=0;i<2;i++)
                {
                    int corner=(first+i*2)%4;
                    Vector2 c=Corner(corner,half.x*.50f,half.y*.54f);
                    Add(c,new Vector2(Range(.71f,.94f),Range(1.15f,1.65f)),Range(-30,30)+90*i,
                        Mark.Mop,Range(.20f,.29f),height,size,cutouts,Range(0,1));
                }

            if(school) SchoolRadiator(id,size,height,cutouts);
            else if(parent.parent)
                AddRadiators(parent.parent,parent,size,height,cutouts,0);

            // A broad, feathered patch of settled dirt/wear gives the floor
            // metre-scale shape rather than another fine repeating tile/grid.
            // Deliberately keep this outside combat lanes and all corner voids.
            // Sparse two-patch ceiling even in a large room; arenas stay clean.
            if (!arena)
            {
                int placed=0;
                for (int n=0;n<4 && placed<(passage?1:2);n++)
                {
                    int corner=(first+n*3)%4;
                    Vector2 c=Corner(corner,half.x*Range(.66f,.78f),half.y*Range(.64f,.76f));
                    Vector2 scale=new(Range(1.40f,2.25f),Range(.88f,1.35f));
                    if (Add(c,scale,Range(-16,16)+(corner%2==0?90:0),Mark.SettledWear,
                        school?Range(.16f,.24f):Range(.12f,.18f),height,size,cutouts,Range(0,1))) placed++;
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetUVs(1,attributes);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateBounds();
        }

        // Include inert visible radiator objects from the active dressing choice;
        // never use activeInHierarchy here because the room may be prewarmed.
        private int AddRadiators(Transform t,Transform roomRig,Vector2 size,float height,
            ReadOnlySpan<Vector4> cutouts,int count)
        {
            if(count>=2 || t==roomRig) return count;
            if(t.name is "WallRadiator" or "Wall radiator" or "Low pipe return")
            {
                Vector3 p=roomRig.InverseTransformPoint(t.position);
                Radiator(new Vector2(p.x,p.z),size,height,cutouts);
                return count+1;
            }
            for(int i=0;i<t.childCount && count<2;i++)
            {
                Transform child=t.GetChild(i);
                if(child.gameObject.activeSelf)
                    count=AddRadiators(child,roomRig,size,height,cutouts,count);
            }
            return count;
        }

        private void SchoolRadiator(string id,Vector2 size,float height,ReadOnlySpan<Vector4> cutouts)
        {
            // Positions below are the real visible utility radiators in authored
            // SchoolICompositions.py / SchoolIRoomFormats.py, including resized shells.
            // Formats without a radiator deliberately produce no rust stain.
            bool standard=Mathf.Abs(size.x-16)<.1f && Mathf.Abs(size.y-12)<.1f;
            Vector4? p=id switch
            {
                "school1-vestibule" => new Vector4(-6.61f,-4.58f,1,0),
                "school1-long-corridor" when standard => new Vector4(5.60f,-5.52f,0,1),
                "school1-principal" => new Vector4(6.90f,-3.78f,-1,0),
                "school1-toilets" => new Vector4(-6.54f,4.89f,1,0),
                "school1-back-stairs" when !standard => new Vector4(-4.64f,-6.93f,1,0),
                "school1-service-closet" when !standard => new Vector4(5.62f,-1.96f,-1,0),
                "school1-workshop" or "school1-service-closet" or "school1-janitor-annex" or
                    "school1-records-cage" => new Vector4(6.74f,-3.53f,-1,0),
                _ => null
            };
            if(p.HasValue) Radiator(new Vector2(p.Value.x,p.Value.y),size,height,cutouts,
                new Vector2(p.Value.z,p.Value.w));
        }

        private void Radiator(Vector2 source,Vector2 size,float height,ReadOnlySpan<Vector4> cutouts,
            Vector2 inward=default)
        {
            // The broad axis runs along the wall; the catchment tapers inward.
            Vector2 half=size*.5f;
            if(inward==Vector2.zero)
                inward=half.x-Mathf.Abs(source.x)<half.y-Mathf.Abs(source.y)
                    ? new Vector2(-Mathf.Sign(source.x),0) : new Vector2(0,-Mathf.Sign(source.y));
            Vector2 c=source+inward*.48f;
            Add(c,new Vector2(.99f,.87f),Mathf.Atan2(inward.x,inward.y)*Mathf.Rad2Deg,
                Mark.Radiator,.34f,height,size,cutouts,.41f);
        }

        // Full rotated bounding box avoids corner voids, walls and all doorway
        // approach axes, not just the centre point of an oversized rectangle.
        private bool Add(Vector2 c,Vector2 size,float yaw,Mark kind,float opacity,float height,
            Vector2 room,ReadOnlySpan<Vector4> cutouts,float variant)
        {
            if(vertices.Count>=StampLimit*4) return false;
            float radians=yaw*Mathf.Deg2Rad, cs=Mathf.Cos(radians), sn=Mathf.Sin(radians);
            Vector2 xAxis=new(cs,-sn), zAxis=new(sn,cs);
            Vector2 x=xAxis*size.x*.5f,z=zAxis*size.y*.5f;
            Vector2 extent=new(Mathf.Abs(x.x)+Mathf.Abs(z.x),Mathf.Abs(x.y)+Mathf.Abs(z.y));
            if(!Fits(c,extent,room,cutouts)) return false;
            int first=vertices.Count;
            Append(c-x-z,new Vector2(-1,-1));
            Append(c+x-z,new Vector2(1,-1));
            Append(c-x+z,new Vector2(-1,1));
            Append(c+x+z,new Vector2(1,1));
            indices.Add(first);indices.Add(first+2);indices.Add(first+1);
            indices.Add(first+1);indices.Add(first+2);indices.Add(first+3);
            return true;
            void Append(Vector2 v,Vector2 tex)
            {
                vertices.Add(new Vector3(v.x,height,v.y));
                uv.Add(tex);
                attributes.Add(new Vector4((float)kind,variant,opacity,0));
            }
        }

        private static bool Fits(Vector2 c,Vector2 e,Vector2 room,ReadOnlySpan<Vector4> cutouts)
        {
            Vector2 lo=c-e,hi=c+e;
            if(Mathf.Abs(c.x)+e.x>room.x*.5f-.18f || Mathf.Abs(c.y)+e.y>room.y*.5f-.18f)
                return false;
            if(Mathf.Abs(c.x)-e.x<1.38f || Mathf.Abs(c.y)-e.y<1.38f) return false;
            foreach(var hole in cutouts)
                if(hi.x>hole.x-.06f && lo.x<hole.z+.06f && hi.y>hole.y-.06f && lo.y<hole.w+.06f)
                    return false;
            return true;
        }

        private void OnDestroy()
        {
            if(!mesh) return;
            if(Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}
