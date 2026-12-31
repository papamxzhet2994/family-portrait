using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    // Keep the three portrait FBXs and their skin bindings intact. The neutral
    // eye midpoint gives us a common frame in metres for the face and brow cards.
    internal sealed class AlbumExpressionImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        void OnPostprocessModel(GameObject root)
        {
            float mouth = assetPath switch
            {
                "Assets/_Game/Resources/FamilyAlbumCut/Portrait/SonyaPortrait.fbx" => .065f,
                "Assets/_Game/Resources/FamilyV42/Elena.fbx" => .070f,
                "Assets/_Game/Resources/FamilyV42/Viktor.fbx" => .079f,
                _ => 0
            };
            if (mouth == 0) return;
            var joints = root.GetComponentsInChildren<Transform>(true);
            Vector3 eye = (joints.First(x => x.name == "LeftEye").position +
                           joints.First(x => x.name == "RightEye").position) * .5f;
            var parts=root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var part in parts)
            {
                if(part.name=="Sonya soft layered hair")
                {
                    // Tuck the long rear strands inside the hood. Preserve the
                    // parting, silhouette at the jaw, skin weights and original UVs.
                    var mesh=part.sharedMesh;
                    var points=mesh.vertices;
                    for(int i=0;i<points.Length;i++)
                    {
                        var p=part.transform.TransformPoint(points[i])-eye;
                        float back=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.11f,-.16f,p.z));
                        float tuck=back*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.126f,-.32f,p.y));
                        points[i]+=part.transform.InverseTransformVector(new Vector3(-p.x*.23f,
                            Mathf.Max(0,-p.y-.22f)*.53f,.053f)*tuck);
                    }
                    mesh.vertices=points;
                    mesh.RecalculateBounds();
                }
                bool brows = part.name.StartsWith("Eyebrows");
                if (!brows && !part.name.StartsWith("Anatomical")) continue;
                AddShapes(part, eye, mouth, brows);
            }
            if(assetPath=="Assets/_Game/Resources/FamilyAlbumCut/Portrait/SonyaPortrait.fbx")
                MatchSonyaOralShapes(parts,joints.FirstOrDefault(x=>x.name=="Jaw"));
        }

        // MPFB's lower teeth and tongue already have Jaw skin weights, but the
        // approved Sonya portrait exports its MouthOpen target on the anatomy
        // only. Reconstruct the lower jaw part of that existing shape on the
        // oral meshes. Do not animate an extra jaw bone (which would move the
        // body twice), alter bind poses, or replace a target authored in FBX.
        static void MatchSonyaOralShapes(SkinnedMeshRenderer[] parts,Transform jaw)
        {
            var skin=parts.FirstOrDefault(p=>p.name.StartsWith("Anatomical"));
            if(!skin || !jaw)return;
            var body=skin.sharedMesh;
            int key=body.GetBlendShapeIndex("MouthOpen");
            int jawBone=System.Array.FindIndex(skin.bones,b=>b==jaw);
            var weights=body.boneWeights;
            var vertices=body.vertices;
            if(key<0 || jawBone<0 || weights.Length!=vertices.Length)return;
            var oralParts=parts.Where(p=>(p.name.StartsWith("Teeth") || p.name.StartsWith("Tongue")) &&
                p.sharedMesh.GetBlendShapeIndex("MouthOpen")<0).ToArray();
            int frames=body.GetBlendShapeFrameCount(key);
            var delta=new Vector3[vertices.Length];
            var normal=new Vector3[vertices.Length];
            var tangent=new Vector3[vertices.Length];
            for(int frame=0;frame<frames;frame++)
            {
                body.GetBlendShapeFrameVertices(key,frame,delta,normal,tangent);
                // Fit a hinge rotation to the actual shape's jaw-weighted
                // lower face, independently of the model's import scale.
                float sine=0,cosine=0;
                for(int i=0;i<vertices.Length;i++)
                {
                    float w=JawInfluence(weights[i],jawBone);
                    if(w<.1f)continue;
                    var a=skin.transform.TransformPoint(vertices[i])-jaw.position;
                    var d=skin.transform.TransformVector(delta[i]);
                    if(a.z<.018f || a.y>.012f || d.sqrMagnitude<.000001f)continue;
                    var b=a+d;
                    float fit=w*w*w*w;
                    sine+=fit*(a.y*b.z-a.z*b.y);
                    cosine+=fit*(a.y*b.y+a.z*b.z);
                }
                if(sine*sine+cosine*cosine<1e-12f)continue;
                var opening=Quaternion.AngleAxis(Mathf.Atan2(sine,cosine)*Mathf.Rad2Deg,Vector3.right);
                foreach(var oral in oralParts)
                {
                    var mesh=oral.sharedMesh;
                    int oralJaw=System.Array.FindIndex(oral.bones,b=>b==jaw);
                    var oralWeights=mesh.boneWeights;
                    var oralVertices=mesh.vertices;
                    if(oralJaw<0 || oralWeights.Length!=oralVertices.Length)continue;
                    var correction=new Vector3[oralVertices.Length];
                    for(int i=0;i<oralVertices.Length;i++)
                    {
                        var r=oral.transform.TransformPoint(oralVertices[i])-jaw.position;
                        correction[i]=oral.transform.InverseTransformVector(
                            (opening*r-r)*JawInfluence(oralWeights[i],oralJaw));
                    }
                    mesh.AddBlendShapeFrame("MouthOpen",body.GetBlendShapeFrameWeight(key,frame),correction,null,null);
                }
            }
        }

        static float JawInfluence(BoneWeight w,int index) =>
            (w.boneIndex0==index?w.weight0:0)+(w.boneIndex1==index?w.weight1:0)+
            (w.boneIndex2==index?w.weight2:0)+(w.boneIndex3==index?w.weight3:0);

        static float Bell(float t) => Mathf.Exp(-t*t);

        static void AddShapes(SkinnedMeshRenderer part, Vector3 eye, float mouth, bool brows)
        {
            var mesh = part.sharedMesh;
            var vertices = mesh.vertices;
            string[] names = { "Album Concern", "Album Knit", "Album Lift",
                "Album Smile", "Album Press", "Album Round", "Album Spread" };
            int count = brows ? 3 : names.Length;
            var delta = new Vector3[count][];
            for (int k = 0; k < count; k++) delta[k] = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = part.transform.TransformPoint(vertices[i])-eye;
                float x = Mathf.Abs(p.x), sign = Mathf.Sign(p.x);
                if (x>.082f || p.y<-.126f || p.y>.055f || p.z<-.016f) continue;
                float front = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.016f,.012f,p.z));
                float brow = brows ? 1 : Bell((p.y-.017f)/.013f)*Bell((x-.033f)/.032f)*front;
                float inner = Bell((x-.017f)/.021f);
                float outer = Bell((x-.044f)/.022f);
                void Set(int k,float side,float up,float outwards)
                {
                    delta[k][i] = part.transform.InverseTransformVector(new Vector3(sign*side,up,outwards)*.001f);
                }
                Set(0,-1.7f*inner*brow,(7.7f*inner-1.6f*outer)*brow,.6f*inner*brow);
                Set(1,-2.9f*inner*brow,(-5.3f*inner+.8f*outer)*brow,1.3f*inner*brow);
                Set(2,.5f*brow,(2.9f+4.4f*outer)*brow*(sign>0 ? .68f : 1),.5f*brow);
                if (brows) continue;
                float y = p.y+mouth;
                float rim = Bell(y/.016f)*front;
                float corner = rim*Bell((x-.024f)/.014f);
                float lip = rim*Bell(x/.027f);
                float cheek = Bell((p.y+.031f)/.022f)*Bell((x-.045f)/.025f)*front;
                float smile = (sign>0 ? .84f : 1)*corner;
                Set(3,4.6f*smile,8.5f*smile+3.1f*cheek,2.4f*cheek-1.7f*smile);
                Set(4,-1.4f*corner,-2.9f*corner-155f*y*lip,-1.5f*lip);
                Set(5,-5.7f*corner,93f*y*lip,4.7f*lip);
                Set(6,4.3f*corner,.65f*corner,-.95f*corner);
            }
            for (int k = 0; k < count; k++)
                mesh.AddBlendShapeFrame(names[k],100,delta[k],null,null);
        }
    }
}
