using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed partial class IntroCinematicPlayModeTests
    {
#if UNITY_EDITOR
        [UnityTest, Timeout(240000)]
        public IEnumerator SonyaHallwayWalkHasPlantedFeetAndContinuousArrival()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            film.GetType().GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=film.GetType().GetMethod("Seek");
            object Field(object obj,string name)=>obj.GetType().GetField(name,Instance).GetValue(obj);
            Transform Bone(object obj,string name)=>(Transform)Field(obj,name);
            var acting=Field(film,"presentActing");
            var guest=Field(acting,"Guest");
            var pelvis=Bone(guest,"Hips");
            var left=Bone(Field(guest,"LeftLeg"),"End");
            var right=Bone(Field(guest,"RightLeg"),"End");
            var leftKnee=Bone(Field(guest,"LeftLeg"),"B");
            var rightKnee=Bone(Field(guest,"RightLeg"),"B");
            var leftHip=Bone(Field(guest,"LeftLeg"),"A");
            var rightHip=Bone(Field(guest,"RightLeg"),"A");
            var carry=Bone(Field(guest,"Right"),"End");
            var bag=Bone(acting,"Bag");
            var root=Bone(guest,"Root");
            var shoes=root.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .First(r=>r.name.Contains("Ivory sneakers",StringComparison.OrdinalIgnoreCase));
            var weights=shoes.sharedMesh.boneWeights;
            string[] names=shoes.bones.Select(b=>b.name).ToArray();
            Assert.That(weights.Length,Is.EqualTo(shoes.sharedMesh.vertexCount));
            int[] Indices(string role)=>Enumerable.Range(0,weights.Length)
                .Where(i=>names[weights[i].boneIndex0].StartsWith(role,StringComparison.Ordinal)).ToArray();
            int[] lverts=Indices("Left"),rverts=Indices("Right");
            Assert.That(lverts.Length,Is.GreaterThan(10));Assert.That(rverts.Length,Is.GreaterThan(10));
            // Independent, physical world-contact plan. Do not compare the solver
            // against its generated sample table or use a fabricated camera pose.
            var leftSteps=new[]{(.12f,.60f,6.83f,.190f,98f),(1.40f,1.88f,7.77f,.190f,98f),(2.68f,3.16f,8.275f,.237f,100f)};
            var rightSteps=new[]{(.76f,1.24f,7.30f,.036f,102f),(2.04f,2.52f,8.275f,.022f,101f)};
            (int phase,float x,float z,float yaw) ContactPlan(float t,(float start,float end,float x,float z,float yaw)[] steps,float initialZ)
            {
                float x=6.37f,z=initialZ,yaw=100f,last=-10f;
                foreach(var step in steps)
                {
                    float lift=Mathf.Max(0f,step.start-.15f);
                    if(t<lift)return(t-last<.12f?3:0,x,z,yaw);
                    if(t<step.start)return(1,x,z,yaw); // ball of the foot
                    if(t<step.end)return(2,x,z,yaw); // swing
                    x=step.x;z=step.z;yaw=step.yaw;last=step.end;
                }
                return(t-last<.12f?3:0,x,z,yaw);
            }
            var supports=new[]{(.36f,false),(1.00f,true),(1.64f,false),(2.28f,true),(2.92f,false)};
            using var baked=new TemporaryShoeMesh();
            seek.Invoke(film,new object[]{216.5f});
            Quaternion flatL=left.rotation,flatR=right.rotation;
            Vector3 initialFront=Quaternion.Euler(0,100f,0)*Vector3.forward;
            shoes.BakeMesh(baked.Mesh);
            Vector3[] initial=baked.Mesh.vertices.Select(shoes.transform.TransformPoint).ToArray();
            int[] Area(int[] ids,Transform foot,bool toe)=>ids.Where(j=>toe?
                Vector3.Dot(initial[j]-foot.position,initialFront)>.10f:
                Vector3.Dot(initial[j]-foot.position,initialFront)<.015f).ToArray();
            var ltoe=Area(lverts,left,true);var rtoe=Area(rverts,right,true);
            var lheel=Area(lverts,left,false);var rheel=Area(rverts,right,false);
            Assert.That(new[]{ltoe.Length,rtoe.Length,lheel.Length,rheel.Length}.Min(),Is.GreaterThan(3));
            var chest=Bone(guest,"Chest");
            float maxContact=0,maxFloorError=0,maxPlantedDrift=0,maxSwing=0,maxStep=0,maxPivot=0;
            float maxToeRoll=0,maxHeelRoll=0,heelRaised=0,toeRaised=0,maxWeightLateral=0,maxWeightForeAft=0,maxBagSwing=0;
            int midpoints=0;
            var leftMidKnee=new System.Collections.Generic.List<float>();
            var rightMidKnee=new System.Collections.Generic.List<float>();
            var evenHipHeight=new System.Collections.Generic.List<float>();
            Vector3 first=default,previous=default,oldL=default,oldR=default;
            float priorLContact=float.NaN,priorRContact=float.NaN;
            Vector3 leftPlantStart=default,rightPlantStart=default;
            string capture=System.Environment.GetEnvironmentVariable("FP_SONYA_WALK_CAPTURE_DIR");
            for(int i=0;i<=104;i++)
            {
                float local=3.43f*i/104f;
                float clock=216.5f+3.45f*i/104f;
                seek.Invoke(film,new object[]{clock});
                Assert.That(root.gameObject.activeInHierarchy,Is.True);
                if(i==0) first=pelvis.position;
                else
                {
                    maxStep=Mathf.Max(maxStep,Vector3.Distance(pelvis.position,previous));
                    Assert.That(Vector3.Distance(left.position,oldL),Is.LessThan(.125f),"Left ankle has no frame teleport.");
                    Assert.That(Vector3.Distance(right.position,oldR),Is.LessThan(.125f),"Right ankle has no frame teleport.");
                }
                previous=pelvis.position;oldL=left.position;oldR=right.position;
                Assert.That(Vector3.Angle(leftKnee.position-leftHip.position,left.position-leftKnee.position),Is.LessThan(120f));
                Assert.That(Vector3.Angle(rightKnee.position-rightHip.position,right.position-rightKnee.position),Is.LessThan(120f));
                var middle=carry.Find("RightHandMiddle1");var ring=carry.Find("RightHandRing1");
                Vector3 side=(Bone(Field(guest,"Right"),"A").position-Bone(Field(guest,"Left"),"A").position).normalized;
                Vector3 grip=Vector3.Lerp(carry.position,(middle.position+ring.position)*.5f,.84f)-side*.011f;
                var handles=bag.GetComponentsInChildren<MeshRenderer>().Where(x=>x.name.StartsWith("Leather__padded handle")).ToArray();
                Assert.That(handles.Length,Is.EqualTo(2));
                float top=handles.Max(r=>Enumerable.Range(0,8).Max(i=>{
                    var b=r.localBounds;Vector3 v=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    return Vector3.Dot(r.transform.TransformPoint(v)-bag.position,bag.up);
                }));
                Assert.That(Vector3.Distance(grip,bag.position+bag.up*(top-.009f)),Is.LessThan(.02f),"Physical palm stays on the imported padded handle, irrespective of FBX root scale.");
                var camera=Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
                foreach(Vector3 marker in new[]{left.position-Vector3.up*.08f,right.position-Vector3.up*.08f,Bone(guest,"Head").position+Vector3.up*.18f})
                {
                    var v=camera.WorldToViewportPoint(marker);
                    Assert.That(v.z,Is.GreaterThan(.1f));Assert.That(v.x,Is.InRange(.02f,.98f),"Each foot and head remains horizontally visible.");
                    Assert.That(v.y,Is.InRange(.025f,.975f),"Both feet and head remain in the camera throughout the new full-body walk.");
                }
                Vector3 forward=Vector3.ProjectOnPlane(root.forward,Vector3.up).normalized;
                maxBagSwing=Mathf.Max(maxBagSwing,Quaternion.Angle(Quaternion.LookRotation(Vector3.Cross(Vector3.up,forward)),bag.rotation));
                shoes.BakeMesh(baked.Mesh);
                var vertices=baked.Mesh.vertices;
                float Sole(int[] ids)=>ids.Min(id=>shoes.transform.TransformPoint(vertices[id]).y);
                void Contact(Transform foot,int[] all,int[] heel,int[] toe,
                    (float,float,float,float,float)[] steps,float initialZ,Quaternion neutral,
                    ref float oldContact,ref Vector3 anchor)
                {
                    float sole=Sole(all);
                    Assert.That(sole,Is.GreaterThanOrEqualTo(-.025f),"Actual deformed shoe does not penetrate floor.");
                    var state=ContactPlan(local,steps,initialZ);
                    Vector3 direction=Quaternion.Euler(0,state.yaw,0)*Vector3.forward;
                    Vector3 side=Vector3.Cross(Vector3.up,direction);
                    Quaternion flat=Quaternion.AngleAxis(state.yaw-100f,Vector3.up)*neutral;
                    float roll=Vector3.SignedAngle(flat*Vector3.up,foot.rotation*Vector3.up,side);
                    Vector2 footprint=new(state.x,state.z);
                    if(state.phase==0)
                    {
                        maxContact=Mathf.Max(maxContact,Vector2.Distance(new(foot.position.x,foot.position.z),footprint));
                        maxFloorError=Mathf.Max(maxFloorError,Mathf.Abs(sole));
                        if(float.IsNaN(oldContact)||Mathf.Abs(oldContact-state.x)>.01f){oldContact=state.x;anchor=foot.position;}
                        maxPlantedDrift=Mathf.Max(maxPlantedDrift,
                            Vector2.Distance(new(anchor.x,anchor.z),new(foot.position.x,foot.position.z)));
                    }
                    else if(state.phase==1||state.phase==3)
                    {
                        float pivot=state.phase==1?.119814f:-.059070f;
                        Vector3 actual=foot.position+Quaternion.AngleAxis(roll,side)*(direction*pivot-Vector3.up*.083146f);
                        Vector3 expected=new Vector3(state.x,0f,state.z)+direction*pivot;
                        maxPivot=Mathf.Max(maxPivot,Vector2.Distance(new(actual.x,actual.z),new(expected.x,expected.z)));
                        maxFloorError=Mathf.Max(maxFloorError,Mathf.Abs(sole));
                        if(state.phase==1)
                        {
                            maxToeRoll=Mathf.Max(maxToeRoll,roll);
                            heelRaised=Mathf.Max(heelRaised,Sole(heel)-sole);
                        }
                        else
                        {
                            maxHeelRoll=Mathf.Max(maxHeelRoll,-roll);
                            toeRaised=Mathf.Max(toeRaised,Sole(toe)-sole);
                        }
                    }
                    else maxSwing=Mathf.Max(maxSwing,sole);
                }
                Contact(left,lverts,lheel,ltoe,leftSteps,.237f,flatL,ref priorLContact,ref leftPlantStart);
                Contact(right,rverts,rheel,rtoe,rightSteps,.022f,flatR,ref priorRContact,ref rightPlantStart);
                foreach(var (time,leftSupport) in supports)
                {
                    if(Mathf.Abs(local-time)>.018f)continue;
                    Transform stance=leftSupport?left:right;
                    var state=ContactPlan(local,leftSupport?leftSteps:rightSteps,leftSupport?.237f:.022f);
                    Vector3 direction=Quaternion.Euler(0,state.yaw,0)*Vector3.forward;
                    Vector3 body=Vector3.Lerp(pelvis.position,chest.position,.32f);
                    Vector3 displacement=body-stance.position;
                    maxWeightLateral=Mathf.Max(maxWeightLateral,Mathf.Abs(Vector3.Dot(displacement,Vector3.Cross(Vector3.up,direction))));
                    maxWeightForeAft=Mathf.Max(maxWeightForeAft,Mathf.Abs(Vector3.Dot(displacement,direction)));
                    midpoints++;
                    // Omit first/last blend. Identical left/right support phase
                    // must not drop one hip or leave one knee bent more.
                    if(time>.2f&&time<2.7f)
                    {
                        float flex=leftSupport?Vector3.Angle(leftKnee.position-leftHip.position,left.position-leftKnee.position):
                            Vector3.Angle(rightKnee.position-rightHip.position,right.position-rightKnee.position);
                        (leftSupport?leftMidKnee:rightMidKnee).Add(flex);
                        evenHipHeight.Add(pelvis.position.y);
                    }
                }
                if(!string.IsNullOrEmpty(capture) && (i%13==0 || System.Environment.GetEnvironmentVariable("FP_SONYA_WALK_CAPTURE_ALL")=="1"))
                {
                    Directory.CreateDirectory(capture);
                    yield return null; // GPU skinning must finish before the camera capture.
                    var picture=Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
                    SchoolRoomPresentationPlayModeTests.Capture(picture,Path.Combine(capture,$"sonya-walk-{i:D3}.png"));
                }
            }
            Debug.Log($"FP_SONYA_WALK_METRICS contact={maxContact:F4} drift={maxPlantedDrift:F4} pivot={maxPivot:F4} sole={maxFloorError:F4} toeRoll={maxToeRoll:F1} heelRoll={maxHeelRoll:F1} heelRise={heelRaised:F4} toeRise={toeRaised:F4} massLateral={maxWeightLateral:F4} massForeAft={maxWeightForeAft:F4} bag={maxBagSwing:F1}");
            Assert.That(pelvis.position.x-first.x,Is.EqualTo(1.93f).Within(.008f),"Original travel and timing are preserved.");
            Assert.That(maxStep,Is.LessThan(.06f),"Pelvis follows a continuous slowly advancing path.");
            Assert.That(maxContact,Is.LessThan(.027f),"World position of an actual flat planted ankle.");
            Assert.That(maxPlantedDrift,Is.LessThan(.02f),"No long skating in a flat stance.");
            Assert.That(maxPivot,Is.LessThan(.032f),"Heel or ball/toe stays in place while the ankle legitimately rotates.");
            Assert.That(maxFloorError,Is.LessThan(.035f),"Actual deformed sole maintains ground contact.");
            Assert.That(maxToeRoll,Is.GreaterThan(14f),"A real loaded toe-off, not flat-foot translation.");
            Assert.That(maxHeelRoll,Is.GreaterThan(8f),"Heel accepts weight before flattening.");
            Assert.That(heelRaised,Is.GreaterThan(.025f),"Real rear sole visibly lifts.");
            Assert.That(toeRaised,Is.GreaterThan(.008f),"Real forefoot visibly lifts at heel loading.");
            Assert.That(maxSwing,Is.GreaterThan(.020f),"Actual shoe clears ground during free swing.");
            Assert.That(midpoints,Is.GreaterThanOrEqualTo(5));
            Assert.That(maxWeightLateral,Is.LessThan(.075f),"Pelvis/chest mass proxy passes directly over the supporting shoe laterally.");
            Assert.That(maxWeightForeAft,Is.LessThan(.15f),"Mass proxy over the supporting footprint through mid-stance.");
            Assert.That(leftMidKnee.Count,Is.GreaterThanOrEqualTo(2));
            Assert.That(rightMidKnee.Count,Is.GreaterThanOrEqualTo(2));
            Assert.That(Mathf.Abs(leftMidKnee.Average()-rightMidKnee.Average()),Is.LessThan(7f),"Left/right support knee flex is balanced.");
            Assert.That(evenHipHeight.Max()-evenHipHeight.Min(),Is.LessThan(.012f),"No alternating pelvis drop causing a limp.");
            Assert.That(maxBagSwing,Is.GreaterThan(2.5f),"The prop has restrained inertial motion, not rigid transport.");
            Vector3 arrived=pelvis.position;Vector3 arrivedL=left.position,arrivedR=right.position;
            seek.Invoke(film,new object[]{219.98f});
            Assert.That(Vector3.Distance(arrived,pelvis.position),Is.LessThan(.008f));
            Assert.That(Vector3.Distance(arrivedL,left.position),Is.LessThan(.015f));
            Assert.That(Vector3.Distance(arrivedR,right.position),Is.LessThan(.015f));
            seek.Invoke(film,new object[]{217.88f});
            Vector3 deterministic=left.position;
            seek.Invoke(film,new object[]{219.9f});
            seek.Invoke(film,new object[]{217.88f});
            Assert.That(Vector3.Distance(deterministic,left.position),Is.LessThan(.001f),"Seeking backward reproduces the same real foot.");
            Debug.Log($"FP_SONYA_WALK_V3 samples=105 contact={maxContact:F4} drift={maxPlantedDrift:F4} pivot={maxPivot:F4} sole={maxFloorError:F4} toeRoll={maxToeRoll:F1} heelRoll={maxHeelRoll:F1} heelRise={heelRaised:F4} toeRise={toeRaised:F4} massLateral={maxWeightLateral:F4} massForeAft={maxWeightForeAft:F4} bag={maxBagSwing:F1}");
        }
        [UnityTest, Timeout(240000)]
        public IEnumerator CaptureSonyaFullWalkActualCamera()
        {
            string folder=System.Environment.GetEnvironmentVariable("FP_SONYA_WALK_CAPTURE_DIR");
            if(string.IsNullOrEmpty(folder))Assert.Ignore("Opt-in 105-frame actual camera recording.");
            Directory.CreateDirectory(folder);
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING",null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            film.GetType().GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=film.GetType().GetMethod("Seek");
            var view=Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
            for(int i=0;i<105;i++)
            {
                seek.Invoke(film,new object[]{216.5f+3.45f*i/104f});
                // Let Unity update the GPU skinning buffers before requesting the camera image.
                yield return null;
                SchoolRoomPresentationPlayModeTests.Capture(view,Path.Combine(folder,$"sonya-walk-{i:D3}.png"));
            }
        }
        sealed class TemporaryShoeMesh:IDisposable
        {
            internal readonly Mesh Mesh=new Mesh();
            public void Dispose()=>UnityEngine.Object.Destroy(Mesh);
        }
#endif
    }
}