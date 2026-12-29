#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    internal sealed class CurtainSillGeometryTests
    {
        [TestCase("Port velvet",4)]
        [TestCase("Teal velvet",5)]
        public void CurtainTrianglesClearTheWindowSill(string name,int tile)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Environment/ChildhoodRooms/"+name+".asset");
            Assert.That(mesh,Is.Not.Null);
            var vertices=mesh.vertices;
            var uv=mesh.uv;
            var indices=mesh.triangles;
            int checkedFaces=0;
            bool IsCloth(int id) => Mathf.FloorToInt(uv[id].x*4)==tile%4 &&
                Mathf.FloorToInt(uv[id].y*4)==tile/4 && vertices[id].z<-.30f;
            for(int i=0;i<indices.Length;i+=3)
            {
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                if(!IsCloth(a)||!IsCloth(b)||!IsCloth(c))continue;
                var points=new[]{vertices[a],vertices[b],vertices[c]};
                if(points.Max(p=>p.x)<-2.02f || points.Min(p=>p.x)>2.02f ||
                    points.Max(p=>p.y)<.856f || points.Min(p=>p.y)>.964f)continue;
                checkedFaces++;
                Assert.That(points.Max(p=>p.z),Is.LessThan(-.505f),
                    "Every cloth triangle alongside the sill must clear its front face at z=-.495.");
            }
            Assert.That(checkedFaces,Is.GreaterThan(20),"The window sill intersects the curtain's vertical span.");
            Assert.That(mesh.bounds.max.x,Is.GreaterThan(3f),"Do not remove the curtain assembly.");
        }
    }
}
#endif
