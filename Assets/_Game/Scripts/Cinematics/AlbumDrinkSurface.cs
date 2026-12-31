using System.Linq;
using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    // The tea in Tumbler.fbx has a separate meniscus. Only the upper rings
    // move. The existing fill transform still controls the amount poured.
    internal sealed class AlbumDrinkSurface
    {
        internal readonly Transform Glass;
        readonly Mesh mesh;
        readonly Vector3[] source,vertices;
        readonly Matrix4x4 toMesh;
        Vector3 lastNormal=Vector3.up;
        float lastDrop;

        internal AlbumDrinkSurface(Transform glass)
        {
            Glass=glass;
            var tea=glass.GetComponentsInChildren<MeshFilter>(true).First(f=>f.name.StartsWith("Tea__"));
            mesh=tea.mesh;
            mesh.MarkDynamic();
            vertices=mesh.vertices;
            var frame=Matrix4x4.TRS(glass.position,glass.rotation,Vector3.one);
            var toGlass=frame.inverse*tea.transform.localToWorldMatrix;
            toMesh=toGlass.inverse;
            source=new Vector3[vertices.Length];
            for(int i=0;i<source.Length;i++)source[i]=toGlass.MultiplyPoint3x4(vertices[i]);
        }

        internal void Sample(Vector3 worldNormal,float drop=0)
        {
            var normal=Glass.InverseTransformDirection(worldNormal);
            if((normal-lastNormal).sqrMagnitude<1e-10f && Mathf.Abs(drop-lastDrop)<.000001f)return;
            lastNormal=normal;
            lastDrop=drop;
            for(int i=0;i<source.Length;i++)
            {
                var p=source[i];
                if(p.y<.04f)continue;
                // Intersect the surface plane with the tapered inside wall.
                // Preserve the raised edge of the meniscus and the original UVs.
                float radius=Mathf.Sqrt(p.x*p.x+p.z*p.z);
                float slope=(p.x*normal.x+p.z*normal.z)/normal.y+drop;
                float taper=.005f/.084f;
                float scale=radius>.001f ? radius/(radius+slope*taper) : 1f;
                vertices[i]=toMesh.MultiplyPoint3x4(new Vector3(p.x*scale,Mathf.Clamp(p.y-slope*scale,.011f,.095f),p.z*scale));
            }
            mesh.vertices=vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        internal void Dispose()=>Object.Destroy(mesh);
    }
}
