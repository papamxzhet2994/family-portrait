using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Authoring-only: preserve the old visual pivots, projector target, and room state.
    public static class ChildhoodIIProjectionRemnantsAuthor
    {
        private const string Art="Assets/_Game/Art/Environment/ChildhoodII/ProjectionScreenAndRemnants/";
        private const string Rooms="Assets/_Game/Floors/ChildhoodII/Rooms/";
        private const string Screen="FadedProjectionScreen", Wrap="CrumpledGiftWrap";
        private static readonly Vector3 ScreenSize=new(2.85f,1.62f,.015f);
        private const string Solid="Faded screen fitted solids";
        public static void BakeAndApply()
        {
            AssetDatabase.Refresh();
            Bake(Screen,ScreenSize);Bake(Wrap,new(.52f,.05f,.38f));
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"ScreenRemnants_Albedo.png");
            if(!texture)throw new InvalidOperationException("Screen atlas absent.");
            var material=AssetDatabase.LoadAssetAtPath<Material>(Art+"FP_CH2_ProjectionRemnants.mat");
            if(!material)
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material,Art+"FP_CH2_ProjectionRemnants.mat");
            }
            material.SetTexture("_BaseMap",texture);material.SetColor("_BaseColor",Color.white);
            material.SetFloat("_Metallic",.05f);material.SetFloat("_Smoothness",.23f);
            EditorUtility.SetDirty(material);
            ApplyAll();
            AssetDatabase.SaveAssets();
        }
        private static void Bake(string name,Vector3 originalScale)
        {
            var path=Art+name+".fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            if(importer==null)throw new InvalidOperationException(path);
            importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var source=root.GetComponentsInChildren<MeshFilter>(true).Single();
            var mesh=Object.Instantiate(source.sharedMesh);
            mesh.name=name+"Native";
            // Same fit as the original authoring utilities: native Unity local coordinates
            // (Blender x,z,-y), normalized to the old nonuniform authored cube scale.
            var matrix=Matrix4x4.Scale(new Vector3(1/originalScale.x,1/originalScale.y,1/originalScale.z))
                * Matrix4x4.Scale(new Vector3(-1,1,1))*source.transform.localToWorldMatrix;
            var normalMatrix=matrix.inverse.transpose;
            var v=mesh.vertices;var n=mesh.normals;var t=mesh.tangents;
            for(int i=0;i<v.Length;i++)v[i]=matrix.MultiplyPoint3x4(v[i]);
            for(int i=0;i<n.Length;i++)n[i]=normalMatrix.MultiplyVector(n[i]).normalized;
            for(int i=0;i<t.Length;i++){var dir=matrix.MultiplyVector(new Vector3(t[i].x,t[i].y,t[i].z)).normalized;t[i]=new Vector4(dir.x,dir.y,dir.z,t[i].w*Mathf.Sign(matrix.determinant));}
            if(matrix.determinant<0)
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                {
                    int[] indices=mesh.GetTriangles(sub,true);
                    for(int i=0;i<indices.Length;i+=3)(indices[i+1],indices[i+2])=(indices[i+2],indices[i+1]);
                    mesh.SetTriangles(indices,sub,false);
                }
            mesh.vertices=v;mesh.normals=n;mesh.tangents=t;mesh.RecalculateBounds();
            if(mesh.subMeshCount!=1 || mesh.uv.Length!=mesh.vertexCount || mesh.vertexCount<100)
                throw new InvalidOperationException("Incomplete native geometry: "+name);
            var native=Art+name+"Native.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(native);
            if(!old)AssetDatabase.CreateAsset(mesh,native);else{EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(mesh);}
            Debug.Log($"FP_CH2_REFINED_MODEL {name} triangles={mesh.GetIndexCount(0)/3} bounds={mesh.bounds}");
            importer.isReadable=false;importer.SaveAndReimport();
        }
        internal static void ApplyAll()
        {
            // Generator users may invoke the initial authoring pass before these new assets exist.
            if(!AssetDatabase.LoadAssetAtPath<Material>(Art+"FP_CH2_ProjectionRemnants.mat"))return;
            ApplyRoom("ch2-faded-projection","Blank projection patch",Screen,1,true);
            ApplyRoom("ch2-unclaimed-gifts","Gift wrapping folded inward",Wrap,4,false);
            HideDuplicatePulls();
        }
        private static void HideDuplicatePulls()
        {
            // The approved LooseEnamelDoor native meshes already contain their own
            // handle, escutcheons and hinges. The five original cube placeholders
            // must not remain visible as a second set of handles.
            const string path=Rooms+"ch2-sideways-kitchen.prefab";
            var room=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var old=room.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Pull handle").ToArray();
                if(old.Length!=5)throw new InvalidOperationException("Unexpected legacy handle count.");
                foreach(var t in old)t.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(room,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(room);}
        }
        private static void ApplyRoom(string id,string objectName,string model,int count,bool solid)
        {
            var path=Rooms+id+".prefab";var room=PrefabUtility.LoadPrefabContents(path);
            try
            {
                Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+model+"Native.asset");
                Material material=AssetDatabase.LoadAssetAtPath<Material>(Art+"FP_CH2_ProjectionRemnants.mat");
                if(!mesh||!material)throw new InvalidOperationException("Missing native projection remnants "+model);
                var targets=room.GetComponentsInChildren<Transform>(true).Where(t=>t.name==objectName).ToArray();
                if(targets.Length!=count)throw new InvalidOperationException($"Unexpected {objectName} count {targets.Length}");
                foreach(var target in targets)
                {
                    target.GetComponent<MeshFilter>().sharedMesh=mesh;
                    target.GetComponent<MeshRenderer>().sharedMaterials=new[]{material};
                    if(solid)FitScreenSolid(target);
                }
                PrefabUtility.SaveAsPrefabAsset(room,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(room);}
        }
        private static void FitScreenSolid(Transform screen)
        {
            var holder=screen.Find(Solid);
            if(!holder)
            {
                holder=new GameObject(Solid).transform;holder.SetParent(screen,false);
            }
            int layer=LayerMask.NameToLayer("EnvironmentSolid");
            if(layer<0)throw new InvalidOperationException("Missing EnvironmentSolid layer");
            holder.gameObject.layer=layer;
            Vector3 Local(Vector3 physical)=>new(physical.x/ScreenSize.x,physical.y/ScreenSize.y,physical.z/ScreenSize.z);
            void Body(string label,Vector3 center,Vector3 size)
            {
                var joint=holder.Find(label);
                if(!joint){joint=new GameObject(label).transform;joint.SetParent(holder,false);}
                joint.gameObject.layer=layer;
                var box=joint.GetComponent<BoxCollider>();if(!box)box=joint.gameObject.AddComponent<BoxCollider>();
                box.center=Local(center);box.size=Local(size);box.isTrigger=false;
            }
            // Only screen cloth/rails, the two real uprights and their feet block the player.
            // There is no full invisible volume between the stand and the wall.
            Body("Canvas and rails",new(0,.006f,0),new(2.91f,1.72f,.106f));
            foreach(int side in new[]{-1,1})
            {
                Body("Upright "+side,new(side*1.465f,-.21f,.045f),new(.084f,2.08f,.095f));
                Body("Foot "+side,new(side*1.465f,-1.214f,.075f),new(.09f,.074f,.505f));
            }
        }
    }
}
