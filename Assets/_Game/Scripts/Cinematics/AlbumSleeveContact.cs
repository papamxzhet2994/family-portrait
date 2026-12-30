using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    // Film-only sleeve anchor. Reuse one mesh and the vertex/index buffers for
    // this brief pose; no colliders, allocated raycasters, or gameplay physics.
    internal sealed class AlbumSleeveContact : MonoBehaviour
    {
        Mesh baked;
        int[] triangles;
        readonly List<Vector3> vertices=new(10000);

        internal bool TryHit(SkinnedMeshRenderer body,Vector3 centre,Vector3 outward,
            out Vector3 point,out Vector3 normal)
        {
            point=centre; normal=outward;
            if(!body || outward.sqrMagnitude<.5f)return false;
            if(!baked){baked=new Mesh {name="Photo sleeve contact"};baked.MarkDynamic();}
            // BakeMesh accounts for the portrait's imported scale. Work in the
            // deformed metric mesh space (rotation and translation only).
            body.BakeMesh(baked);
            baked.GetVertices(vertices);
            triangles??=baked.triangles;
            var rotation=body.transform.rotation;
            var inverse=Quaternion.Inverse(rotation);
            Vector3 from=centre+outward*.180f;
            Vector3 local=inverse*(from-body.transform.position),direction=inverse*(-outward);
            float nearest=.162f; // ignore hits at the centre or on the torso behind the sleeve
            bool found=false;
            Vector3 hitNormal=outward;
            for(int i=0;i<triangles.Length;i+=3)
            {
                Vector3 a=vertices[triangles[i]],u=vertices[triangles[i+1]]-a,v=vertices[triangles[i+2]]-a;
                Vector3 cross=Vector3.Cross(direction,v);
                float det=Vector3.Dot(u,cross);
                if(Mathf.Abs(det)<1e-10f)continue;
                Vector3 delta=local-a;
                float s=Vector3.Dot(delta,cross)/det;
                if(s<0||s>1)continue;
                Vector3 q=Vector3.Cross(delta,u);
                float t=Vector3.Dot(direction,q)/det;
                if(t<0||s+t>1)continue;
                float distance=Vector3.Dot(v,q)/det;
                // Radius .018–.110m: the first actual surface in this small
                // shoulder slice, never a distant face or a second actor.
                if(distance<.070f||distance>=nearest)continue;
                nearest=distance;found=true;
                hitNormal=(rotation*Vector3.Cross(u,v)).normalized;
                if(Vector3.Dot(hitNormal,outward)<0)hitNormal=-hitNormal;
            }
            if(!found)return false;
            point=from-outward*nearest;
            normal=hitNormal;
            return true;
        }

        void OnDestroy(){if(baked)Destroy(baked);}
    }
}
