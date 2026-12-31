using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    // Only the film's distant room moves. The existing jamb, door, floor,
    // gameplay colliders and their shadows stay anchored in the bedroom.
    internal sealed class AlbumPassage
    {
        const int Steps=24;
        const float End=5.96f;
        readonly Transform room;
        readonly Mesh tunnel;
        readonly Vector3[] vertices=new Vector3[(Steps+1)*8];
        static readonly Vector3 Pivot=new(End,1.10f,0);
        float sampledDepth=-1;

        internal AlbumPassage(Transform room,Material wall,Material floor)
        {
            this.room=room;
            var shell=new GameObject("Receding passage",typeof(MeshFilter),typeof(MeshRenderer));
            shell.transform.SetParent(room,false);
            tunnel=new Mesh{name="Twisting hallway"};
            shell.GetComponent<MeshFilter>().sharedMesh=tunnel;
            shell.GetComponent<MeshRenderer>().sharedMaterials=new[]{floor,wall};
            var uv=new Vector2[vertices.Length];
            var sides=new int[Steps*18];
            var boards=new int[Steps*6];
            for(int j=0;j<=Steps;j++)
            for(int side=0;side<4;side++)
            {
                int i=j*8+side*2;
                uv[i]=new Vector2(0,3f*j/Steps);
                uv[i+1]=new Vector2(1,3f*j/Steps);
                if(j==Steps)continue;
                int[] tri=side==0?boards:sides;
                int k=side==0?6*j:18*j+6*(side-1);
                tri[k++]=i;tri[k++]=i+8;tri[k++]=i+1;
                tri[k++]=i+1;tri[k++]=i+8;tri[k]=i+9;
            }
            tunnel.MarkDynamic();
            tunnel.vertices=vertices;
            tunnel.uv=uv;
            tunnel.subMeshCount=2;
            tunnel.SetTriangles(boards,0);
            tunnel.SetTriangles(sides,1);
        }

        public void Sample(float depth)
        {
            if(Mathf.Approximately(depth,sampledDepth))return;
            sampledDepth=depth;
            float distance=depth*3.22f;
            float twist=depth*8.6f;
            var rotation=Quaternion.AngleAxis(twist,Vector3.right);
            var offset=new Vector3(-distance,.04f*depth,.24f*depth);
            room.SetLocalPositionAndRotation(Pivot+offset-rotation*Pivot,rotation);
            var inverse=Quaternion.Inverse(rotation);
            for(int j=0;j<=Steps;j++)
            {
                float t=(float)j/Steps;
                float arch=Mathf.Sin(Mathf.PI*t)*depth;
                var centre=Pivot+offset*t+new Vector3(.065f-.074f*t,.105f*arch,-.24f*arch);
                var turn=Quaternion.AngleAxis(twist*t-arch*6,Vector3.right);
                var lateral=turn*Vector3.forward*(.742f-.095f*arch);
                var vertical=turn*Vector3.up*(1.106f-.081f*arch);
                int i=j*8;
                Vector3 Local(Vector3 p)=>inverse*(p-room.localPosition);
                vertices[i]=vertices[i+7]=Local(centre-vertical-lateral);
                vertices[i+1]=vertices[i+2]=Local(centre-vertical+lateral);
                vertices[i+3]=vertices[i+4]=Local(centre+vertical+lateral);
                vertices[i+5]=vertices[i+6]=Local(centre+vertical-lateral);
            }
            tunnel.vertices=vertices;
            tunnel.RecalculateNormals();
            tunnel.RecalculateTangents();
            tunnel.RecalculateBounds();
        }

        public void Dispose()=>Object.Destroy(tunnel);
    }
}
