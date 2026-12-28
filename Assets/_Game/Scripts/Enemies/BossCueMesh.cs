using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    // One reusable mesh per encounter. Mandatory cues keep their outline at zero effects.
    internal sealed class BossCueMesh
    {
        private readonly Transform root;
        private readonly AttackEffectMesh mesh;

        internal BossCueMesh(Transform parent, string name, bool castShadows = false)
        {
            root = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
            root.SetParent(parent,false);
            mesh = new AttackEffectMesh(root,name,2304,hazard:true);
            if (castShadows)
                root.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        internal AttackSolids Begin()
        {
            mesh.Begin();
            return mesh.Solids(root.worldToLocalMatrix,CombatVisuals.Flash(.5f));
        }

        internal void Upload() => mesh.Upload();
        internal void Clear() => mesh.Hide();
        internal void Release() => mesh.Release();

        internal static void Cord(AttackSolids shape, Vector3 start, Vector3 end, float radius, Color tint,
            float glow=0)
        {
            if ((end-start).sqrMagnitude < .00001f) return;
            shape.Ring(start,end-start,radius,tint,true,false,glow:glow);
            shape.Ring(end,end-start,radius,tint,false,true,glow:glow);
        }
    }
}
