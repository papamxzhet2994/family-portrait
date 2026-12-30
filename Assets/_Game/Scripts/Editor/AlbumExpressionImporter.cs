using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    // Keep the three portrait FBXs and their skin bindings intact. The neutral
    // eye midpoint gives us a common frame in metres for the face and brow cards.
    internal sealed class AlbumExpressionImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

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
            foreach (var part in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool brows = part.name.StartsWith("Eyebrows");
                if (!brows && !part.name.StartsWith("Anatomical")) continue;
                AddShapes(part, eye, mouth, brows);
            }
        }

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
