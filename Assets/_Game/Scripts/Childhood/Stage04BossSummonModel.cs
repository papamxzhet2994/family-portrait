using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Childhood
{
    // Five joint-local art parts. All physics, attack timing, posing and pooling remain in the encounter.
    internal static class Stage04BossSummonModel
    {
        internal const string Resource = "ChildhoodIIBossSummons/";
        internal sealed class Part
        {
            internal Mesh Mesh;
            internal Material[] Solid, Fade;
        }
        private static readonly string[][] Names =
        {
            new[] { "New_Doll_SpoolCoat", "New_Doll_WoodenMask", "New_Doll_ShoulderL", "New_Doll_ShoulderR", "New_Doll_HipHinge" },
            new[] { "New_Hand_PalmCuff", "New_Hand_Digit0", "New_Hand_Digit1", "New_Hand_Digit2", "New_Hand_Digit3" }
        };
        private static readonly int[][] Triangles = { new[] { 2444, 4816, 1544, 1544, 2824 }, new[] { 1936, 768, 768, 768, 768 } };
        private static readonly string[][][] Slots =
        {
            new[] {
                new[] { "Coat", "ClothTrim", "Wood", "Brass", "Void", "Twine" },
                new[] { "Mask", "Void", "Wood" },
                new[] { "Wood", "Coat", "ClothTrim", "Mask" },
                new[] { "Wood", "Coat", "ClothTrim", "Mask" },
                new[] { "Cuff", "Wood", "Shoes", "ClothTrim" }
            },
            new[] {
                new[] { "Skin", "Cuff", "ClothTrim" },
                new[] { "Skin", "SkinFold", "Nail" },
                new[] { "Skin", "SkinFold", "Nail" },
                new[] { "Skin", "SkinFold", "Nail" },
                new[] { "Skin", "SkinFold", "Nail" }
            }
        };
        internal static bool TryLoad(int variant, out Part[] parts) => TryLoadAt(Resource, variant, out parts);

        // Validate the entire variant before adding even one renderer. Missing resource => original art.
        private static bool TryLoadAt(string prefix, int variant, out Part[] parts)
        {
            parts = null;
            if (variant < 0 || variant > 1) return false;
            var result = new Part[5];
            for (int i=0; i<result.Length; ++i)
            {
                Mesh mesh = Resources.Load<Mesh>(prefix + Names[variant][i]);
                var names = Slots[variant][i];
                if (!mesh || mesh.subMeshCount != names.Length || !mesh.HasVertexAttribute(VertexAttribute.Normal) ||
                    !mesh.HasVertexAttribute(VertexAttribute.Tangent) || !mesh.HasVertexAttribute(VertexAttribute.TexCoord0)) return false;
                long triangles=0;
                for(int s=0;s<mesh.subMeshCount;s++) triangles+=mesh.GetIndexCount(s)/3;
                if(triangles!=Triangles[variant][i] || mesh.bounds.size.sqrMagnitude>4f || mesh.bounds.size.sqrMagnitude<.0001f) return false;
                var solid = new Material[names.Length];
                var fade = new Material[names.Length];
                for(int k=0;k<names.Length;k++)
                {
                    solid[k]=Resources.Load<Material>(prefix+"FP_Summon_"+names[k]);
                    fade[k]=Resources.Load<Material>(prefix+"FP_Summon_"+names[k]+"_Fade");
                    if(!Valid(solid[k],false) || !Valid(fade[k],true) ||
                       solid[k].GetTexture("_BaseMap")!=fade[k].GetTexture("_BaseMap") ||
                       solid[k].GetTexture("_BumpMap")!=fade[k].GetTexture("_BumpMap")) return false;
                }
                result[i]=new Part { Mesh=mesh, Solid=solid, Fade=fade };
            }
            parts=result;return true;
        }

        private static bool Valid(Material m, bool fade) => m && m.shader &&
            m.shader.name=="Universal Render Pipeline/Lit" &&
            m.GetTexture("_BaseMap") && m.GetTexture("_BumpMap") &&
            Mathf.Approximately(m.GetFloat("_Surface"),fade?1f:0f) &&
            Mathf.Approximately(m.GetFloat("_ZWrite"),fade?0f:1f);
    }
}
