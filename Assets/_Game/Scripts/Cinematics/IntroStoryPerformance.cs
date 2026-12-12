using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace FamilyPortrait.Cinematics
{
    [DefaultExecutionOrder(95)]
    [DisallowMultipleComponent]
    public sealed class IntroStoryPerformance : MonoBehaviour
    {
        public PlayableDirector director;
        public Transform phone, adamChest, adamHead;
        public Transform adamShoulder, adamElbow, adamHand;
        public Transform elenaShoulder, elenaElbow, elenaHand;
        public Transform targetCollar;
        public Transform[] adultLips = Array.Empty<Transform>();
        public Transform[] adultJaws = Array.Empty<Transform>();
        public SkinnedMeshRenderer adamFace;

        private SimpleArm adam, elena;
        private Transform mirror;
        private Renderer glass;
        private bool glassOriginal;
        private Material shardSurface;
        private Transform[] pieces = Array.Empty<Transform>();

        private void Awake()
        {
            adam = new SimpleArm(adamShoulder, adamElbow, adamHand);
            elena = new SimpleArm(elenaShoulder, elenaElbow, elenaHand);
        }

        public void WithPhotographSmile(Action capture)
        {
            int smile = adamFace && adamFace.sharedMesh ? adamFace.sharedMesh.GetBlendShapeIndex("Photo Smile") : -1;
            float prior = smile >= 0 ? adamFace.GetBlendShapeWeight(smile) : 0f;
            var lips = new Vector3[adultLips.Length];
            var jaws = new Quaternion[adultJaws.Length];
            try
            {
                if (smile >= 0) adamFace.SetBlendShapeWeight(smile, 100);
                for (int i=0;i<adultLips.Length;i++)
                {
                    if (!adultLips[i]) continue;
                    lips[i]=adultLips[i].localScale;
                    adultLips[i].localScale=Vector3.Scale(lips[i],new Vector3(1.28f,1.18f,1f));
                }
                for (int i=0;i<adultJaws.Length;i++)
                {
                    if (!adultJaws[i]) continue;
                    jaws[i]=adultJaws[i].localRotation;
                    adultJaws[i].localRotation=jaws[i]*Quaternion.Euler(-3.2f,0f,0f);
                }
                if(adamFace && GetComponent<IntroAlbumFilm>()) CapturePrint(capture);
                else capture();
            }
            finally
            {
                if (smile >= 0) adamFace.SetBlendShapeWeight(smile,prior);
                for (int i=0;i<adultLips.Length;i++) if (adultLips[i]) adultLips[i].localScale=lips[i];
                for (int i=0;i<adultJaws.Length;i++) if (adultJaws[i]) adultJaws[i].localRotation=jaws[i];
            }
        }

        // The sensor renders inside LateUpdate, before Unity's usual skinning pass.
        // Freeze one posed copy for that exposure and shape the corners in mouth space.
        private void CapturePrint(Action capture)
        {
            var surface=new Mesh {name="Album exposure"};
            adamFace.BakeMesh(surface);
            var print=new GameObject("Album exposure",typeof(MeshFilter),typeof(MeshRenderer));
            print.transform.SetParent(adamFace.transform,false);
            var mouth=adamHead.Find("Socket_Mouth/Mouth Mount");
            if(mouth)
            {
                var toMouth=mouth.worldToLocalMatrix*print.transform.localToWorldMatrix;
                var toBody=toMouth.inverse;
                Vector3[] points=surface.vertices;
                for(int i=0;i<points.Length;i++)
                {
                    Vector3 p=toMouth.MultiplyPoint3x4(points[i]);
                    if(Mathf.Abs(p.x)>.061f || Mathf.Abs(p.y)>.044f || Mathf.Abs(p.z)>.051f)continue;
                    float wing=Mathf.Abs(p.x);
                    float influence=Mathf.Exp(-Mathf.Pow((wing-.029f)/.019f,2)-Mathf.Pow(p.y/.025f,2));
                    points[i]+=toBody.MultiplyVector(new Vector3(p.x*.14f,.0095f,.001f)*influence);
                }
                surface.vertices=points;
            }
            print.GetComponent<MeshFilter>().sharedMesh=surface;
            print.GetComponent<Renderer>().sharedMaterials=adamFace.sharedMaterials;
            bool live=adamFace.enabled;
            try
            {
                adamFace.enabled=false;
                capture();
            }
            finally
            {
                adamFace.enabled=live;
                print.SetActive(false);
                Destroy(surface);
                Destroy(print);
            }
        }

        private void LateUpdate()
        {
            if (!director || !director.playableGraph.IsValid()) return;
            float t=(float)director.time;
            adam?.Restore(); elena?.Restore();
            if (phone && adamChest && adamHand && adamHead)
            {
                bool holding=t>=12.45f && t<47.97f && adamHand.gameObject.activeInHierarchy;
                phone.gameObject.SetActive(holding);
                if (holding)
                {
                    float lift=Beat(t,12.45f,13.2f,45.55f,47.97f);
                    Vector3 grip=adamChest.position+ adamHead.forward*.23f - Vector3.up*.29f + adamChest.right*.08f;
                    adam?.Reach(grip,lift*.76f);
                    Vector3 heading=Vector3.ProjectOnPlane(adamHead.forward,Vector3.up).normalized;
                    if (heading.sqrMagnitude<.01f) heading=adamChest.forward;
                    phone.SetPositionAndRotation(adamHand.position+Vector3.up*.029f+heading*.038f,
                        Quaternion.LookRotation(-Vector3.up,heading));
                }
            }

            float collar=Beat(t,63.58f,64.12f,65.02f,65.86f);
            if (collar>0 && targetCollar && targetCollar.gameObject.activeInHierarchy)
                elena?.Reach(targetCollar.position+Vector3.up*.045f + targetCollar.forward*.050f,collar*.86f);

            float broken=(float)(t-IntroStoryTime.Break);
            if (broken>=0 && broken<3f && !mirror)
                LocateMirror();
            if (!mirror) return;
            bool falling=broken>=0 && broken<1.38f;
            if (glass) glass.enabled=broken<0 && glassOriginal;
            for (int i=0;i<pieces.Length;i++)
            {
                if (pieces[i].gameObject.activeSelf!=falling) pieces[i].gameObject.SetActive(falling);
                if (!falling) continue;
                float age=Mathf.Max(0,broken-.028f*(i%3));
                Vector3 v=new((i%3-1)*.52f,.25f-(i/3)*.10f,-.34f-(i%4)*.06f);
                if(shardSurface)v=new Vector3(Mathf.Sin(i*2.71f)*.96f,.55f-Mathf.Repeat(i*.181f,1.21f),-.44f-(i%6)*.115f);
                pieces[i].localPosition=v*age+Vector3.down*(2.45f*age*age);
                pieces[i].localRotation=Quaternion.Euler(age*(65+i*20),age*(19+i*11),age*(28-i*13));
            }
        }

        private void LocateMirror()
        {
            var childhood=SceneManager.GetSceneByName("Childhood");
            if (!childhood.isLoaded) return;
            foreach (var root in childhood.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name!="Bedroom mirror") continue;
                mirror=t;
                break;
            }
            if (!mirror) return;
            glass=mirror.Find("Silvered glass")?.GetComponent<Renderer>();
            if (!glass) return;
            glassOriginal=glass.enabled;
            var piecesList=new System.Collections.Generic.List<Transform>();
            if(GetComponent<IntroAlbumFilm>())
            {
                shardSurface=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                shardSurface.color=new Color(.59f,.69f,.72f);
                shardSurface.SetFloat("_Metallic",.61f);
                shardSurface.SetFloat("_Smoothness",.89f);
                shardSurface.EnableKeyword("_EMISSION");
                shardSurface.SetColor("_EmissionColor",new Color(.045f,.058f,.074f));
                // Uneven radial cracks. Every adjacent pair uses a common edge.
                Vector3 impact=new(.067f,.053f,-.027f);
                Vector3[] corner={new(-.294f,-.375f,-.027f),new(-.294f,.375f,-.027f),
                    new(.294f,.375f,-.027f),new(.294f,-.375f,-.027f)};
                var rand=new System.Random(812);
                var edge=new System.Collections.Generic.List<Vector3>();
                for(int k=0;k<4;k++)
                    for(int j=0;j<5;j++)edge.Add(Vector3.Lerp(corner[k],corner[(k+1)%4],
                        (j+(j==0?0:(float)rand.NextDouble()*.44f))/5));
                var inner=edge.ConvertAll(v=>Vector3.Lerp(impact,v,.23f+(float)rand.NextDouble()*.32f));
                for(int k=0;k<edge.Count;k++)
                {
                    int next=(k+1)%edge.Count;
                    Make(impact,inner[k],inner[next]);
                    Make(inner[k],edge[k],edge[next]);
                    Make(inner[k],edge[next],inner[next]);
                }
                pieces=piecesList.ToArray();
                return;
            }
            for(int y=0;y<3;y++)
            for(int x=0;x<3;x++)
            {
                float l=-.294f+x*.196f,r=l+.196f,b=-.375f+y*.25f,u=b+.25f;
                Vector3 a=new(l,b,-.024f),c=new(r,u,-.024f);
                Make(a,new Vector3(l,u,-.024f),c);
                Make(a,c,new Vector3(r,b,-.024f));
            }
            pieces=piecesList.ToArray();
            void Make(Vector3 a,Vector3 b,Vector3 c)
            {
                var obj=new GameObject("Cinematic mirror fragment",typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(mirror,false);
                var mesh=new Mesh{name="Cinematic silver fragment"};
                mesh.vertices=new[]{a,b,c};
                mesh.triangles=new[]{0,1,2,2,1,0};
                mesh.RecalculateNormals();
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                obj.GetComponent<Renderer>().sharedMaterial=shardSurface?shardSurface:glass.sharedMaterial;
                obj.SetActive(false);
                piecesList.Add(obj.transform);
            }
        }

        private void OnDisable()
        {
            adam?.Restore(); elena?.Restore();
            if (phone) phone.gameObject.SetActive(false);
            if (glass) glass.enabled=glassOriginal;
            foreach (var piece in pieces)
            {
                if (!piece) continue;
                Destroy(piece.GetComponent<MeshFilter>().sharedMesh);
                Destroy(piece.gameObject);
            }
            if(shardSurface)Destroy(shardSurface);
            mirror=null; glass=null; pieces=Array.Empty<Transform>();
        }

        private static float Beat(float t,float a,float b,float c,float d)=>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t))*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(c,d,t)));

        private sealed class SimpleArm
        {
            private readonly Transform up,elbow,hand;
            private Quaternion upBase,elbowBase,upApplied,elbowApplied;
            private bool applied;
            public SimpleArm(Transform upper,Transform joint,Transform end)
            { up=upper; elbow=joint; hand=end; }
            public void Restore()
            {
                if(!applied) return;
                if(up && Mathf.Abs(Quaternion.Dot(up.localRotation,upApplied))>.99999f) up.localRotation=upBase;
                if(elbow && Mathf.Abs(Quaternion.Dot(elbow.localRotation,elbowApplied))>.99999f) elbow.localRotation=elbowBase;
                applied=false;
            }
            public void Reach(Vector3 target,float weight)
            {
                if(!up || !elbow || !hand || weight<=.0001f) return;
                Vector3 a=up.position,b=elbow.position,c=hand.position;
                float l=Vector3.Distance(a,b),r=Vector3.Distance(c,b);
                if(l<.025f || r<.025f) return;
                Vector3 axis=Vector3.Lerp(c,target,weight)-a;
                float distance=Mathf.Clamp(axis.magnitude,Mathf.Abs(l-r)+.012f,l+r-.009f);
                if(axis.sqrMagnitude<.0001f) return;
                axis.Normalize();
                Vector3 pole=Vector3.ProjectOnPlane(b-a,axis).normalized;
                if(pole.sqrMagnitude<.01f) pole=Vector3.ProjectOnPlane(Vector3.down,axis).normalized;
                float along=(l*l-r*r+distance*distance)/(2*distance);
                Vector3 b2=a+axis*along+pole*Mathf.Sqrt(Mathf.Max(0,l*l-along*along));
                Vector3 c2=a+axis*distance;
                upBase=up.localRotation; elbowBase=elbow.localRotation;
                up.rotation=Quaternion.FromToRotation(b-a,b2-a)*up.rotation;
                elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,c2-elbow.position)*elbow.rotation;
                upApplied=up.localRotation; elbowApplied=elbow.localRotation; applied=true;
            }
        }
    }
}
