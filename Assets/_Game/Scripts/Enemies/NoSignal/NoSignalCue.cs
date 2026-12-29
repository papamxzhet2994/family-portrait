using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    internal enum CableCueStage { Single, BothWarn, EchoWarn, EchoStrike, FirstStrike }

    [DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class NoSignalCue : MonoBehaviour
    {
        private AttackEffectMesh mesh;
        private static readonly Color Rubber=new(.105f,.084f,.075f);
        private static readonly Color Copper=new(.78f,.42f,.19f);
        private static Color Live => CombatVisuals.Hazard(new Color(.66f,.94f,.87f));

        private void OnEnable()
        {
            if (mesh!=null) return;
            mesh=new AttackEffectMesh(this,"Receiver / floor wiring",8200,hazard:true);
            GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.On;
        }

        public void Clear() => mesh?.Hide();
        private void OnDestroy() => mesh?.Release();

        private AttackSolids Begin()
        {
            mesh.Begin();
            return mesh.Solids(transform.worldToLocalMatrix,CombatVisuals.Flash(.54f));
        }

        // A bank of leads strains against the floor, then the insulation splits.
        // Leave the middle of the room entirely clear, even during the inverse echo.
        internal void Draw(NoSignalAttack mode,Rect area,Vector2 origin,Vector2 cableEnd,
            float floor,float progress,bool conducting,bool flipped,float cableWidth,int channel,
            Vector2 echoEnd=default,CableCueStage echoStage=CableCueStage.Single)
        {
            if (mode!=NoSignalAttack.Static) { Clear(); return; }
            var f=Begin();
            float t=Mathf.Clamp01(progress);
            var live=Live;
            int leads=CombatVisuals.Details(9,6);
            float front=NoSignalPattern.SurgeCenter(t);
            const float pulse=NoSignalPattern.SurgeHalfWidth;
            for (int i=0;i<4;i++)
            {
                if (channel==1 && i is 0 or 3) continue;
                var tile=NoSignalPattern.Tile(area,i,flipped);
                bool far=tile.center.y>area.center.y;
                float from=far ? tile.yMax-.085f : tile.yMin+.085f;
                float to=far ? tile.yMin+.085f : tile.yMax-.085f;
                for (int j=0;j<leads;j++)
                {
                    float seed=i*7.7f+j*2.39f;
                    float lane=j/(leads-1f);
                    // Reserve the outer insulation, live bend and terminal arc inside
                    // the actual damaging tile. The damage geometry itself stays untouched.
                    const float edgeInset=.22f, tubeClearance=.09f;
                    float x=Mathf.Lerp(tile.xMin+edgeInset,tile.xMax-edgeInset,lane);
                    float peak=(.79f+.37f*Mathf.Cos(seed))*CombatVisuals.Density;
                    float appear=conducting ? 1 : FoeRig.Ease(.08f*(j%3),.79f,t);
                    if (appear<=.001f) continue;
                    float clock=conducting ? 1+t*.68f : t;
                    float wander=.091f+.34f*Mathf.Sin(lane*Mathf.PI);
                    Vector3 last=default;
                    const int steps=23;
                    for (int k=0;k<=steps;k++)
                    {
                        float u=k/(float)steps;
                        float bend=Mathf.Sin(Mathf.PI*u);
                        float twist=Mathf.Sin(u*11+seed+2*clock);
                        float wave=.5f+.5f*Mathf.Sin(16*u-9*clock+seed);
                        float z=Mathf.Lerp(from,to,u*appear);
                        float delta=Mathf.Abs(NoSignalPattern.WireDepth(area,tile,z)-front);
                        float strain=conducting ? 1-FoeRig.Ease(pulse*.49f,pulse,delta) : 0;
                        float height=peak*strain*(.52f+.48f*bend)*(.76f+.24f*wave);
                        float dx=bend*twist*wander+.026f*Mathf.Sin(seed);
                        // Radius is at most .081m, even with full intensity. Limit the
                        // centreline as it flexes; the closed tube therefore cannot leak
                        // into the clear aisle or the neighbouring safe column.
                        float bentX=Mathf.Clamp(x+dx,tile.xMin+tubeClearance,tile.xMax-tubeClearance);
                        var p=new Vector3(bentX,floor+.035f+height,z);
                        float charge=conducting ? .13f+.87f*strain : .21f+.49f*FoeRig.Ease(u-.35f,u,t);
                        var dye=Color.Lerp(j%3==0 ? Copper : Rubber,live,charge);
                        var tangent=k==0 ? (far ? Vector3.back : Vector3.forward) : p-last;
                        f.Ring(p,tangent,(.055f+.026f*wave)*appear,dye,k==0,k==steps,
                            .43f+.54f*strain*CombatVisuals.Density,glow:charge*(conducting ? .61f : .26f));
                        last=p;
                    }
                    if (!conducting || CombatVisuals.Density<.01f) continue;
                    float surge=FoeRig.Beat(front,.64f,1f,1f+pulse);
                    var inward=far ? Vector3.forward : Vector3.back;
                    var head=last+Vector3.up*(surge*(.22f+peak*(.72f+.21f*Mathf.Sin(10*t+seed))));
                    var neck=head+inward*(.19f*surge);
                    if (surge>.005f)
                        f.Arc(last,head+Vector3.right*(.063f*Mathf.Sin(seed)),neck,.064f,Rubber,Copper,1,7);
                    BossCueMesh.Cord(f,neck,neck+inward*.16f,.079f,ReceiverParts.Ceramic);
                    if (surge>.05f)
                        ReceiverParts.Spark(f,neck+inward*.16f,new Vector3(x,floor+.05f,to)+inward*.39f,
                            seed+t*19,.042f*surge,live);
                }
            }
            mesh.Upload();
        }

        // Each half has separate spools. Their cables physically end at the gap.
        internal void DrawRaster(Rect area,Rect safe,float floor,float progress,bool active,bool reverse,int pass)
        {
            var f=Begin();
            float t=active ? NoSignalPattern.RasterProgress(pass,progress) : Mathf.Clamp01(progress);
            float z=active ? NoSignalPattern.RasterCenter(area,reverse,t) :
                Mathf.Lerp(reverse ? area.yMax-.26f : area.yMin+.26f,
                    NoSignalPattern.RasterCenter(area,reverse,0),FoeRig.Ease(.77f,1,t));
            float lift=active ? 1f : .23f+.71f*FoeRig.Ease(0,1,t);
            var live=Live;
            for (int i=0;i<2;i++)
            {
                float left=(i==0 ? area.xMin : safe.xMax)+.15f;
                float right=(i==0 ? safe.xMin : area.xMax)-.15f;
                if (right<=left) continue;
                int posts=Mathf.Max(2,Mathf.CeilToInt((right-left)/.83f));
                var axis=Vector3.forward*(reverse ? -1 : 1);
                var a=new Vector3(left,floor+.13f,z);
                var b=new Vector3(right,floor+.13f,z);
                float span=active ? NoSignalPattern.RasterHalfBand-.07f :
                    Mathf.Lerp(.11f,NoSignalPattern.RasterHalfBand-.07f,FoeRig.Ease(.65f,1,t));
                BossCueMesh.Cord(f,a,b,.103f,Rubber);
                for (int j=0;j<=posts;j++)
                {
                    var foot=Vector3.Lerp(a,b,j/(float)posts);
                    float sway=.17f*Mathf.Sin(9*t+2.6f*j+pass);
                    var top=foot+Vector3.up*(lift*(.77f+sway))-axis*(span*.65f*lift);
                    var pole=(top-foot).normalized;
                    BossCueMesh.Cord(f,foot,top,.062f,Copper);
                    BossCueMesh.Cord(f,top,top+pole*.13f,.106f,live,.62f);
                    for (int k=1;k<=3;k++)
                    {
                        var skirt=Vector3.Lerp(foot,top,.24f+k*.17f);
                        BossCueMesh.Cord(f,skirt,skirt+pole*.054f,.123f,ReceiverParts.Ceramic);
                    }
                    if (j==posts) continue;
                    var next=Vector3.Lerp(a,b,(j+1f)/posts);
                    var end=next+Vector3.up*(lift*(.77f+.17f*Mathf.Sin(9*t+2.6f*(j+1)+pass)))-axis*(span*.65f*lift);
                    f.Arc(top,(top+end)*.5f-Vector3.up*(.43f*lift),end,.057f,live,live,1,7);
                    // Loop the exposed conductors through the feet of adjacent
                    // insulators, leaving an actual hole between the two banks.
                    var mid=(foot+next)*.5f;
                    f.Arc(foot,mid+axis*(span*2)+Vector3.up*.31f,next,.068f,Copper,live,1,9);
                    f.Arc(foot,mid-axis*(span*2)+Vector3.up*.24f,next,.068f,Rubber,Copper,1,9);
                    if (active && CombatVisuals.Density>.05f)
                        ReceiverParts.Spark(f,top,mid+axis*span,t*21+j,.036f,live);
                }
            }
            mesh.Upload();
        }

        internal void DrawRecovery(Vector2 center,float floor,float progress)
        {
            if (progress>.38f || CombatVisuals.Density<=.01f) { Clear(); return; }
            var f=Begin();
            f.Debris(new Vector3(center.x,floor+.29f,center.y),progress/.38f,1.14f,.39f,.033f,
                2.45f,CombatVisuals.Details(8),Rubber,Copper,floor);
            mesh.Upload();
        }
    }
}
