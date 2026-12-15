using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Cinematics
{
    // Geometry is outside the actual cutout: changes of camera angle reveal
    // side returns, balcony recesses and a farther street, rather than a card.
    internal sealed class BedroomWindowView : System.IDisposable
    {
        private readonly GameObject aperture, exterior, glazing;
        private readonly Renderer wall;
        private readonly Renderer[] opaquePanes;
        private readonly List<Mesh> meshes = new();
        private readonly List<Material> materials = new();

        internal static BedroomWindowView TryCreate(Transform bedroom, Transform opening, Material backdrop)
        {
            if (!opening) return null;
            var model = opening.Cast<Transform>().FirstOrDefault(t => t.name == "Bedroom authored / WindowCasement");
            var wall = bedroom.Find("Wall beside bed");
            if (!model || !wall || !wall.TryGetComponent<Renderer>(out var surface)) return null;
            var panes = model.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.name.StartsWith("Glass__") && r.enabled).ToArray();
            if (panes.Length == 0) return null;
            return new BedroomWindowView(bedroom, opening, surface, panes, backdrop);
        }

        private BedroomWindowView(Transform bedroom, Transform opening, Renderer surface, Renderer[] panes, Material backdrop)
        {
            wall = surface;
            opaquePanes = panes;
            aperture = Group("Bedroom window / masonry and jambs", bedroom);
            aperture.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            exterior = Group("Bedroom window / blue-hour courtyard", bedroom);
            exterior.transform.SetPositionAndRotation(opening.position, Quaternion.identity);
            var masonry = new Batch();
            Bounds b = wall.bounds;
            Vector3 p = opening.position;
            const float hw = .551f, hh = .51f;
            float zl = p.z - hw, zr = p.z + hw, yl = p.y - hh, yr = p.y + hh;
            void Wall(float lowY, float highY, float lowZ, float highZ)
            {
                masonry.Box(new Vector3(b.min.x, lowY, lowZ), new Vector3(b.max.x, highY, highZ));
            }
            Wall(b.min.y,b.max.y,b.min.z,zl);
            Wall(b.min.y,b.max.y,zr,b.max.z);
            Wall(b.min.y,yl,zl,zr);
            Wall(yr,b.max.y,zl,zr);
            // Project the whole prepared wall's UVs onto the cut pieces,
            // not a separate print beginning at every edge of the opening.
            for (int face = 0; face < masonry.points.Count; face += 4)
            {
                Vector3 a = masonry.points[face], c = masonry.points[face + 2];
                if (Mathf.Abs(a.x - c.x) > .001f) continue;
                for (int j = face; j < face + 4; j++)
                {
                    Vector3 v = masonry.points[j];
                    masonry.uv[j] = new Vector2((v.z - b.min.z) / b.size.z, (v.y - b.min.y) / b.size.y);
                }
            }
            Add(aperture, masonry, wall.sharedMaterial);
            wall.enabled = false;
            foreach (var pane in panes) pane.enabled = false;
            BuildCourtyard(backdrop);
            glazing = Group("Bedroom window / glass", bedroom);
            glazing.transform.SetPositionAndRotation(p, Quaternion.identity);
            BuildGlazing();
        }

        private void BuildCourtyard(Material backdrop)
        {
            var forms = new Dictionary<string, Batch>();
            Batch Tone(string hex)
            {
                if (!forms.TryGetValue(hex, out var result)) forms.Add(hex, result = new Batch());
                return result;
            }
            void Box(string rgb, float x, float y, float z, float d, float h, float w) =>
                Tone(rgb).Box(new Vector3(x,y,z),new Vector3(x+d,y+h,z+w));

            // Share the distant street from the dining-room window. The
            // sill, moving viewpoint and foreground branches are still 3D.
            if (backdrop)
            {
                var night = new Material(backdrop) { name = "Night street / bedroom" };
                night.color = new Color(1.05f, 1.08f, 1.15f);
                materials.Add(night);
                var skyline = new Batch();
                skyline.Quad(new Vector3(14,-15,-24), new Vector3(14,-15,24),
                    new Vector3(14,17,24), new Vector3(14,17,-24));
                for (int i = 0; i < skyline.uv.Count; i++)
                    skyline.uv[i] = new Vector2(skyline.uv[i].x / 48, skyline.uv[i].y / 32);
                Add(exterior, skyline, night);
            }
            else
            {
                // Complete 3D fallback for preview scenes without a shared background.
                Box("#435879",24,-11,-64,.10f,40,128);
                Box("#4A6080",23.9f,-2,-60,.08f,1.3f,120);
                for (int i=0; i<10; i++)
                {
                    float z=-35+i*7.1f, h=4.2f+(i*7%5)*.81f;
                    Box(i%2==0?"#364968":"#3B4D6B",16,-5,z,4,h,5.75f);
                    Box("#354562",15.95f,-5+h-.11f,z-.10f,4.2f,.21f,5.95f);
                }

                // Opposite Khrushchev-era apartment block: stucco, exposed brick
                // bands, varied windows and inset balconies. No lights or colliders.
                void Block(float x, float z, int bays, float roof, bool near)
                {
                    float w=bays*1.14f;
                    Box(near?"#4A4D62":"#46536A",x,-4.8f,z,3.8f,roof+4.8f,w);
                    Box("#313A52",x-.13f,roof-.11f,z-.12f,4.06f,.18f,w+.24f);
                    for(int floor=0;floor<5;floor++)
                    for(int bay=0;bay<bays;bay++)
                    {
                        float y=roof-.84f-floor*1.02f, a=z+.25f+bay*1.14f;
                        int pattern=(bay*11+floor*7+(near?0:4))%17;
                        Box("#343B52",x-.035f,y-.07f,a-.04f,.05f,.69f,.70f);
                        Box(pattern is 1 or 5 or 9 ? "#C59864" : pattern==4 ? "#8192A6" : "#374257",
                            x-.045f,y,a,.022f,.55f,.61f);
                        Box("#707487",x-.081f,y-.015f,a+.28f,.035f,.58f,.035f);
                        Box("#565B70",x-.18f,y-.07f,a-.06f,.17f,.051f,.72f);
                        if (bay%3==2 && floor%2==0 && near)
                        {
                            Box("#333B50",x-.50f,y-.11f,a-.08f,.48f,.09f,.78f);
                            Box("#59566B",x-.50f,y-.025f,a-.08f,.06f,.24f,.78f);
                            Box("#515268",x-.47f,y-.025f,a-.08f,.35f,.24f,.05f);
                        }
                    }
                }
                Block(7.5f,-17f,9,1.79f,true);
                Block(9.2f,-5.7f,9,2.38f,true);
                Block(11.9f,5.6f,11,3.11f,false);
                Box("#303A48",2.4f,-4.8f,-26,19,.14f,54);
                Box("#535664",3.9f,-4.62f,-21,1.2f,.035f,46);
                for(int i=0;i<5;i++)
                {
                    float z=i*3.9f-7.3f;
                    Box("#394150",5.2f,-4.65f,z,.055f,2.41f,.06f);
                    Box("#454959",5.0f,-2.27f,z-.02f,.26f,.045f,.095f);
                    Box("#BA9468",5.0f,-2.232f,z-.02f,.15f,.035f,.093f);
                }

            }

            // Dark, asymmetric boughs in the near field make the parallax legible.
            var limbs=Tone("#272F40");
            void Bough(Vector3 a,Vector3 b,float width) => limbs.Girder(a,b,width);
            for(int tree=0;tree<2;tree++)
            {
                float z=tree==0?-3.14f:4.15f;
                var basePoint=new Vector3(3.2f,-4.7f,z);
                var fork=basePoint+new Vector3(.28f,4.31f,-.21f);
                Bough(basePoint,fork,.105f);
                Bough(fork,fork+new Vector3(.33f,2.25f,.31f),.059f);
                for(int i=0;i<6;i++)
                {
                    float side=i%2==0?-1f:1f;
                    Vector3 a=fork+new Vector3(i*.047f, i*.25f-.81f,0);
                    Vector3 b=a+new Vector3((i%3-1)*.52f,.94f+i*.093f,side*(.8f+i*.13f));
                    Bough(a,b,.044f-i*.002f);
                    Bough(Vector3.Lerp(a,b,.60f),b+new Vector3(.41f,.47f,side*.34f),.017f);
                }
            }
            var shader=Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            foreach (var (hex,batch) in forms)
            {
                ColorUtility.TryParseHtmlString(hex,out Color c);
                var mat=new Material(shader){name="Courtyard "+hex};
                mat.SetColor(mat.HasProperty("_BaseColor")?"_BaseColor":"_Color",c);
                materials.Add(mat);
                Add(exterior,batch,mat);
            }
        }

        private void BuildGlazing()
        {
            // Do not put an opaque backing over the new aperture. Cold glass and
            // two faint diagonal reflections stay on the inside of the casement.
            Material Tint(string label, Color color, int queue)
            {
                var shader=Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
                var m=new Material(shader){name=label,renderQueue=queue};
                m.SetOverrideTag("RenderType","Transparent");
                m.SetFloat("_Surface",1);
                m.SetFloat("_Cull",0);
                m.SetFloat("_ZWrite",0);
                m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetColor(m.HasProperty("_BaseColor")?"_BaseColor":"_Color",color);
                materials.Add(m);
                return m;
            }
            var tint = new Batch();
            var sheen = new Batch();
            for (int side=-1;side<=1;side+=2)
            {
                float c=.303f*side;
                tint.Quad(new Vector3(-.013f,-.51f,c-.247f),new Vector3(-.013f,-.51f,c+.247f),
                    new Vector3(-.013f,.51f,c+.247f),new Vector3(-.013f,.51f,c-.247f));
                sheen.Quad(new Vector3(-.015f,-.34f,c-.237f),new Vector3(-.015f,-.39f,c-.237f),
                    new Vector3(-.015f,.18f,c+.237f),new Vector3(-.015f,.23f,c+.237f));
            }
            Add(glazing,tint,Tint("Tinted evening glass",new Color(.49f,.65f,.8f,.08f),3000));
            Add(glazing,sheen,Tint("Soft glass reflection",new Color(.78f,.84f,.92f,.065f),3001));
        }

        internal void Frame(bool above)
        {
            if (exterior.activeSelf == above) exterior.SetActive(!above);
            if (glazing.activeSelf == above) glazing.SetActive(!above);
        }
        private static GameObject Group(string name,Transform parent)
        {
            var go=new GameObject(name); go.transform.SetParent(parent,false); return go;
        }
        private void Add(GameObject root,Batch shape,Material mat)
        {
            var mesh=new Mesh{name="Bedroom window mesh"};
            mesh.SetVertices(shape.points); mesh.SetTriangles(shape.faces,0);
            mesh.SetUVs(0,shape.uv);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            var node=Group(mat.name,root.transform);
            node.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            if (root==exterior || root==glazing)
            {
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
            meshes.Add(mesh);
        }
        public void Dispose()
        {
            if(wall) wall.enabled=true;
            foreach(var pane in opaquePanes) if(pane) pane.enabled=true;
            if(aperture) Object.Destroy(aperture);
            if(exterior) Object.Destroy(exterior);
            if(glazing) Object.Destroy(glazing);
            foreach(var m in meshes) if(m) Object.Destroy(m);
            foreach(var m in materials) if(m) Object.Destroy(m);
        }

        private sealed class Batch
        {
            internal readonly List<Vector3> points=new();
            internal readonly List<int> faces=new();
            internal readonly List<Vector2> uv=new();
            internal void Quad(Vector3 a, Vector3 b,Vector3 c,Vector3 d)
            {
                int i=points.Count;
                points.AddRange(new[]{a,b,c,d});faces.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
                float w=Vector3.Distance(a,b),h=Vector3.Distance(a,d);
                uv.AddRange(new[]{Vector2.zero,new Vector2(w,0),new Vector2(w,h),new Vector2(0,h)});
            }
            internal void Box(Vector3 a,Vector3 b)
            {
                var p0=a; var p1=new Vector3(a.x,a.y,b.z);var p2=new Vector3(a.x,b.y,b.z);var p3=new Vector3(a.x,b.y,a.z);
                var p4=new Vector3(b.x,a.y,a.z);var p5=new Vector3(b.x,a.y,b.z);var p6=b;var p7=new Vector3(b.x,b.y,a.z);
                Quad(p0,p1,p2,p3);Quad(p5,p4,p7,p6);Quad(p4,p5,p1,p0);Quad(p3,p2,p6,p7);Quad(p1,p5,p6,p2);Quad(p4,p0,p3,p7);
            }
            internal void Girder(Vector3 a,Vector3 b,float width)
            {
                Vector3 u=Vector3.Cross((b-a).normalized,Vector3.forward).normalized*width;
                Vector3 v=Vector3.Cross((b-a).normalized,u).normalized*width;
                Quad(a+u,b+u*.44f,b+v*.44f,a+v);
                Quad(a+v,b+v*.44f,b-u*.44f,a-u);
                Quad(a-u,b-u*.44f,b-v*.44f,a-v);
                Quad(a-v,b-v*.44f,b+u*.44f,a+u);
            }
        }
    }
}
