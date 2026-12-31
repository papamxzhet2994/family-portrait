using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Childhood
{
    // Pooled scenery for live attack silhouettes. Collision and damage still belong to the boss.
    internal sealed class Stage04BossMinionArt : MonoBehaviour
    {
        private static readonly int Ink = Shader.PropertyToID("_Ink");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color32[][] Paint =
        {
            new Color32[]{new(50,38,53,255), new(141,84,67,255), new(217,180,136,255), new(116,51,60,255)},
            new Color32[]{new(60,47,63,255), new(147,112,132,255), new(213,176,168,255), new(76,67,89,255)}
        };

        private readonly List<Mesh> ownedMeshes = new(5);
        private readonly List<MeshRenderer> surfaces = new(5);
        private readonly Transform[] joints = new Transform[4];
        private Material[] shared;
        private MaterialPropertyBlock block;
        private int variant, lastTint = -1;
        private bool inkShader;
        private Stage04BossSummonModel.Part[] nativeParts;
        private bool fading;

        internal static Stage04BossMinionArt Build(Transform parent, int variant)
        {
            if (parent == null)
                return null;
            var host = new GameObject(variant == 0 ? "Puppet · abandoned marionette" : "Uninvited · cast-off hand");
            host.transform.SetParent(parent, false);
            var art = host.AddComponent<Stage04BossMinionArt>();
            art.variant = variant == 0 ? 0 : 1;
            if (Stage04BossSummonModel.TryLoad(art.variant, out art.nativeParts))
            {
                art.block = new MaterialPropertyBlock();
                art.BuildNative();
                art.Hide();
                return art;
            }
            var shader = Shader.Find("Family Portrait/Paranoia Silhouette");
            art.inkShader = shader != null;
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null)
            {
                art.block = new MaterialPropertyBlock();
                art.shared = new Material[4];
                for (int i = 0; i < art.shared.Length; i++)
                {
                    var material = new Material(shader) { name = host.name + " · paint " + i };
                    if (!art.inkShader)
                    {
                        material.SetFloat("_Surface", 1f);
                        material.SetFloat("_ZWrite", 0f);
                        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        material.renderQueue = (int)RenderQueue.Transparent;
                    }
                    art.shared[i] = material;
                }
                if (art.variant == 0) art.BuildPuppet();
                else art.BuildHand();
            }
            art.Hide();
            return art;
        }

        internal void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        internal void Pose(Vector3 position, Vector3 heading, float age, float charge, float dissolve)
        {
            if (dissolve >= .999f || (shared == null && nativeParts == null))
            {
                Hide();
                return;
            }

            heading.y = 0f;
            Quaternion look = heading.sqrMagnitude > .0001f ? Quaternion.LookRotation(heading, Vector3.up) :
                Quaternion.identity;
            float reveal = 1f - Mathf.Clamp01(dissolve), winding = Mathf.Clamp01(charge);
            float beat = Mathf.Sin(age * (variant == 0 ? 12.2f : 8.6f));
            float flutter = Mathf.Sin(age * 21f) * winding;
            if (variant == 0)
            {
                transform.SetPositionAndRotation(position + Vector3.up * (.055f + .035f * beat + .10f * winding),
                    look * Quaternion.Euler(4f * beat, 6f * beat, 5f * beat + flutter));
                joints[0].localRotation = Quaternion.Euler(13f * winding - 7f * beat, 10f * beat, -6f * beat);
                joints[1].localRotation = Quaternion.Euler(-28f * winding + 23f * beat, 0f, -12f - flutter * 2f);
                joints[2].localRotation = Quaternion.Euler(-28f * winding - 23f * beat, 0f, 12f + flutter * 2f);
                joints[3].localRotation = Quaternion.Euler(12f * beat, 3f * flutter, 3f * beat);
            }
            else
            {
                transform.SetPositionAndRotation(position + Vector3.up * (.105f + .075f * winding +
                    .024f * beat), look * Quaternion.Euler(-13f * winding + 4f * beat, 0f, 8f * beat));
                for (int i = 0; i < joints.Length; i++)
                {
                    float wave = Mathf.Sin(age * 10f - i * .88f);
                    joints[i].localRotation = Quaternion.Euler(-30f * winding + 13f * wave,
                        (i - 1.5f) * (4f + 5f * winding), wave * 5f);
                }
            }

            transform.localScale = Vector3.one * Mathf.Lerp(.62f, 1f, reveal);
            int tint = Mathf.RoundToInt(reveal * 48f);
            if (lastTint != tint)
            {
                lastTint = tint;
                if(nativeParts != null)
                {
                    bool fade=tint<48;
                    block.SetColor(BaseColor,new Color(1f,1f,1f,tint/48f));
                    for(int i=0;i<surfaces.Count;i++)
                    {
                        if(fade!=fading)surfaces[i].sharedMaterials=fade?nativeParts[i].Fade:nativeParts[i].Solid;
                        surfaces[i].SetPropertyBlock(block);
                    }
                    fading=fade;
                }
                else for (int i = 0; i < shared.Length; i++)
                {
                    Color pigment = Paint[variant][i];
                    pigment.a = (i == 0 ? .85f : .91f) * (tint / 48f);
                    block.SetColor(inkShader ? Ink : BaseColor, pigment);
                    foreach (var face in surfaces)
                        face.SetPropertyBlock(block, i);
                }
            }
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        private void BuildNative()
        {
            // The five rest pivots and joint indices match the original procedural rig.
            AttachNative(transform,0);
            if(variant==0)
            {
                joints[0]=AttachNative(Joint("Loose wooden head",new(0,.77f,.003f)),1);
                for(int i=0;i<2;i++)
                    joints[i+1]=AttachNative(Joint("Threaded shoulder "+i,new((i==0?-1:1)*.13f,.61f,.014f)),i+2);
                joints[3]=AttachNative(Joint("Warped hip hinge",new(0,.30f,0)),4);
            }
            else
            {
                for(int i=0;i<4;i++)
                {
                    bool thumb=i==3;
                    float x=thumb?-.117f:-.068f+i*.065f;
                    float z=thumb?-.017f:.095f+(i==1?.022f:0f);
                    joints[i]=AttachNative(Joint("Curling digit "+i,new(x,.012f,z)),i+1);
                }
            }
        }

        private Transform AttachNative(Transform node,int part)
        {
            var surface=node.gameObject.AddComponent<MeshRenderer>();
            surfaces.Add(surface);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=nativeParts[part].Mesh;
            surface.sharedMaterials=nativeParts[part].Solid;
            // Keep the legacy no-caster contract, but normal PBR surfaces receive room lighting.
            surface.shadowCastingMode=ShadowCastingMode.Off;
            surface.receiveShadows=true;
            return node;
        }

        private void BuildPuppet()
        {
            var torso = new Carving();
            torso.Plate(new[]{V(-.15f,.47f),V(-.098f,.29f),V(.116f,.29f),V(.161f,.47f),
                V(.128f,.67f),V(-.135f,.68f)}, -.064f,.061f,1);
            torso.Plate(new[]{V(-.113f,.50f),V(-.082f,.31f),V(.074f,.34f),V(.131f,.60f),
                V(.045f,.64f)}, .062f,.078f,3);
            torso.Pin(new(0,.64f,.026f), new(0,.76f,.008f), .047f, .039f, 0);
            for (int i = 0; i < 3; i++)
            {
                float y = .37f + i * .072f;
                torso.Pin(new(.009f,y,.074f), new(.024f,y+.014f,.094f),.014f,.010f,2);
            }
            // Two hair-thin twine ends tuck behind the shoulders, never a floor warning.
            torso.Pin(new(-.12f,.65f,-.049f),new(-.091f,1.08f,-.073f),.009f,.004f,2);
            torso.Pin(new(.12f,.64f,-.049f),new(.04f,1.13f,-.073f),.009f,.004f,2);
            Attach(transform, "Spool-backed coat", torso);

            var mask = new Carving();
            mask.Plate(new[]{V(-.095f,-.01f),V(-.076f,-.072f),V(.035f,-.087f),V(.104f,-.029f),
                V(.111f,.092f),V(.046f,.134f),V(-.083f,.115f)}, -.064f,.065f,2);
            mask.Plate(new[]{V(-.074f,.045f),V(-.03f,.027f),V(-.008f,.062f),V(-.032f,.077f)},
                .066f,.077f,0);
            mask.Plate(new[]{V(.025f,.055f),V(.058f,.025f),V(.085f,.046f),V(.067f,.081f)},
                .066f,.077f,0);
            mask.Pin(new(-.055f,-.039f,.070f), new(.039f,-.042f,.077f), .008f,.012f,3);
            joints[0] = Attach(Joint("Loose wooden head", new(0,.77f,.003f)), "Uneven carved mask", mask);

            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                var arm = new Carving();
                Vector3 shoulder = new(side*.025f,-.015f,-.004f);
                Vector3 elbow = new(side*.104f,-.167f,.004f);
                Vector3 wrist = new(side*.139f,-.28f,.083f);
                arm.Pin(shoulder, elbow, .046f, .032f, 3);
                arm.Pin(elbow, wrist, .031f,.024f,1);
                arm.Pin(wrist, wrist + new Vector3(side*.025f,-.069f,.026f),.033f,.017f,2);
                joints[i+1] = Attach(Joint("Threaded shoulder " + i, new(side*.13f,.61f,.014f)),
                    "Tapered jointed arm", arm);
            }
            var lower = new Carving();
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 hip = new(side*.061f,.019f,0);
                Vector3 knee = new(side*.081f,-.136f,.031f);
                Vector3 ankle = new(side*.096f,-.229f,side*.018f);
                lower.Pin(hip,knee,.044f,.031f,0);
                lower.Pin(knee,ankle,.030f,.027f,1);
                lower.Pin(ankle + Vector3.forward * -.014f, ankle + Vector3.forward * .089f,.039f,.029f,0);
            }
            joints[3] = Attach(Joint("Warped hip hinge", new(0,.30f,0)), "Hinged wooden shoes", lower);
        }

        private void BuildHand()
        {
            var palm = new Carving();
            palm.Plate(new[]{V(-.13f,-.20f),V(-.146f,-.048f),V(-.111f,.105f), V(-.052f,.145f),
                V(.095f,.126f),V(.151f,.068f),V(.124f,-.077f),V(.059f,-.198f)},
                -.050f,.050f,1,true);
            palm.Plate(new[]{V(-.091f,-.102f),V(-.10f,.076f),V(-.051f,.135f),V(.087f,.118f),
                V(.108f,.041f),V(.053f,-.104f)}, .050f,.058f,2,true);
            palm.Plate(new[]{V(-.146f,-.211f),V(-.13f,-.097f),V(.119f,-.078f),V(.103f,-.208f),
                V(.053f,-.181f),V(.014f,-.234f),V(-.035f,-.196f),V(-.092f,-.223f)},
                -.070f,.064f,3,true);
            palm.Pin(new(-.115f,.060f,-.119f),new(.10f,.067f,-.103f),.016f,.013f,0);
            Attach(transform, "Torn cuff and bowed palm", palm);

            for (int i = 0; i < 4; i++)
            {
                bool thumb = i == 3;
                float x = thumb ? -.117f : -.068f + i * .065f;
                float z = thumb ? -.017f : .095f + (i == 1 ? .022f : 0f);
                float length = thumb ? .141f : .214f - Mathf.Abs(i-1) * .029f;
                var digit = new Carving();
                Vector3 joint = new(thumb?-.052f:0f,.017f,length*.50f);
                Vector3 next = new(thumb?-.086f:(i-1)*.008f,-.011f,length*.82f);
                Vector3 tip = new(next.x + (thumb?-.021f:0f),-.060f,length);
                digit.Pin(Vector3.zero,joint,.031f,.026f,1);
                digit.Pin(joint,next,.027f,.023f,2);
                digit.Pin(next,tip,.024f,.014f,1);
                digit.Pin(next + new Vector3(0,.015f,.005f),tip + new Vector3(0,.013f,.004f),.014f,.007f,0);
                joints[i] = Attach(Joint("Curling digit " + i,new(x,.012f,z)), "Tapered knuckles and nail", digit);
            }
        }

        private Transform Joint(string name, Vector3 point)
        {
            var node = new GameObject(name).transform;
            node.SetParent(transform, false);
            node.localPosition = point;
            return node;
        }

        private Transform Attach(Transform node, string label, Carving carving)
        {
            var mesh = carving.Make(label);
            ownedMeshes.Add(mesh);
            var surface = node.gameObject.AddComponent<MeshRenderer>();
            surfaces.Add(surface);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface.sharedMaterials = shared;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            return node;
        }

        private static Vector2 V(float x,float y) => new(x,y);

        private void OnDestroy()
        {
            foreach (var mesh in ownedMeshes)
                if (mesh != null) Destroy(mesh);
            if (shared != null)
                foreach (var paint in shared)
                    if (paint != null) Destroy(paint);
        }

        private sealed class Carving
        {
            private readonly List<Vector3> corners = new(128);
            private readonly List<int>[] strokes = { new(), new(), new(), new() };

            internal void Pin(Vector3 a, Vector3 b, float large, float small, int pigment)
            {
                Vector3 axis = (b-a).normalized;
                Vector3 right = Vector3.Cross(Mathf.Abs(axis.y) < .85f ? Vector3.up : Vector3.right, axis).normalized;
                Vector3 up = Vector3.Cross(axis,right);
                for (int i = 0; i < 6; i++)
                {
                    float p = i * (Mathf.PI / 3f), q = (i+1) * (Mathf.PI / 3f);
                    Vector3 early = right*Mathf.Cos(p)+up*Mathf.Sin(p), late = right*Mathf.Cos(q)+up*Mathf.Sin(q);
                    Triangle(a+early*large,a+late*large,b+late*small, i==4 ? 0 : pigment);
                    Triangle(a+early*large,b+late*small,b+early*small, i==4 ? 0 : pigment);
                    Triangle(a,a+late*large,a+early*large,pigment);
                    Triangle(b,b+early*small,b+late*small,pigment);
                }
            }

            internal void Plate(Vector2[] outline, float back, float front, int pigment, bool horizontal = false)
            {
                // Add a small visible edge to each cut-out; front faces retain the main paint.
                float area = 0f;
                Vector2 center = Vector2.zero;
                for (int i = 0; i < outline.Length; i++)
                {
                    Vector2 a = outline[i], b = outline[(i+1)%outline.Length];
                    area += a.x*b.y - b.x*a.y;
                    center += a;
                }
                center /= outline.Length;
                bool flip = (area < 0f) ^ horizontal;
                for (int i = 0; i < outline.Length; i++)
                {
                    Vector2 a = outline[i], b = outline[(i+1)%outline.Length];
                    if (flip) (a,b) = (b,a);
                    Vector3 af = Point(a,front), bf = Point(b,front), ab = Point(a,back), bb = Point(b,back);
                    Triangle(Point(center,front),af,bf,pigment);
                    Triangle(Point(center,back),bb,ab,pigment);
                    Triangle(af,ab,bb,0);
                    Triangle(af,bb,bf,0);
                }

                Vector3 Point(Vector2 p,float depth) => horizontal ? new(p.x,depth,p.y) : new(p.x,p.y,depth);
            }

            private void Triangle(Vector3 a,Vector3 b,Vector3 c,int ink)
            {
                int i = corners.Count;
                corners.Add(a); corners.Add(b); corners.Add(c);
                strokes[ink].Add(i); strokes[ink].Add(i+1); strokes[ink].Add(i+2);
            }

            internal Mesh Make(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(corners);
                mesh.subMeshCount = strokes.Length;
                for (int i = 0; i < strokes.Length; i++) mesh.SetTriangles(strokes[i],i,false);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
