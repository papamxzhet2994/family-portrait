using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    internal sealed partial class BossFinale
    {
        private Vector3 seam, button;
        private Quaternion chest, fastening;
        private static readonly Color Canvas = new(.53f,.34f,.21f);
        private static readonly Color Lint = new(.91f,.82f,.66f);

        internal void SetSeam(Vector3 anchor,Quaternion seat,Vector3 position,Quaternion rotation)
        {
            seam=anchor;
            chest=seat;
            button=position;
            fastening=rotation;
        }

        // Wind the loose ends around the moving fastener. The seam opens progressively,
        // starting at the bottom of the chest, while the paws are trying to hold it shut.
        private void Unravel(AttackSolids form,float age)
        {
            float open = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.89f,age));
            if (open<.001f || CombatVisuals.Density<=.001f) return;
            Vector3 x=chest*Vector3.right,y=chest*Up,z=chest*Vector3.forward;
            for (int j=0;j<CombatVisuals.Details(9,3);j++)
            {
                float h = (j-4)*.078f;
                float s = (j&1)==0 ? 1 : -1;
                float tear = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.03f*j,.03f*j+.54f,open));
                var cloth = seam+y*h+x*(s*.095f)-z*(h*h);
                var pin = button+fastening*new Vector3(.075f*s,-.067f*s,-.06f);
                var bend = (cloth+pin)*.5f + x*(s*.31f*tear) + y*(h-.17f*(1-tear));
                form.Arc(cloth,bend,pin,.022f*open,Canvas,Lint,1,7);
                if (tear>.01f)
                    Tuft(form,cloth+x*(s*.13f*tear)+z*.059f,chest,(.082f+.05f*spray[j].x)*tear,j);
            }
        }

        private static void Tuft(AttackSolids f,Vector3 p,Quaternion q,float size,int seed)
        {
            if (size<.004f) return;
            Vector3 x=q*Vector3.right,y=q*Up,z=q*Vector3.forward;
            var shade=Color.Lerp(Canvas,Lint,.31f);
            SoftBody(f,p,x*size,y*(size*.75f),z*(size*.84f),shade,Lint,seed,AttackSolids.FinishType.Wadding);
            var tip=p+(x*.68f+y*.19f-z*.27f)*size;
            SoftBody(f,tip,x*size*.73f,y*size*.48f,z*size*.55f,shade,Lint,seed*7,AttackSolids.FinishType.Wadding);
            for (int k=0;k<CombatVisuals.Details(6);k++)
            {
                float a=k*2.4f+seed;
                var dir=x*Mathf.Cos(a)+z*Mathf.Sin(a);
                var edge=p+dir*(.79f*size);
                f.Arc(edge,edge+dir*(size*.67f)+y*(size*.73f),edge+x*(size*.33f)+y*size*.13f,
                    size*.033f,shade,Lint,1,5);
            }
        }

        // Broad torn panels from the bear's textile atlas. The curled edge
        // folds back in flight and keeps a shallow crease when it lands.
        private void Patch(AttackSolids f,Vector3 p,Quaternion turn,float r,float t,int seed)
        {
            const int columns=11, rows=9;
            float flutter=Mathf.Sin(t*Mathf.PI);
            float crease=.21f+.62f*flutter;
            float ridge=.22f*Mathf.Sin(seed);
            var x=turn*Vector3.right;
            var z=turn*Vector3.forward;
            var y=turn*Up;
            int tile=(seed%4) switch { 0=>0, 1=>1, 2=>4, _=>3 };
            var atlas=new Vector2((tile%4)*.25f+.024f,(tile/4)*.25f+.024f);
            for (int row=0;row<rows;row++)
            {
                float v=row/(rows-1f), b=2*v-1;
                float contact=FoeRig.Ease(.76f+.09f*v,1f,t);
                float buckle=contact*(1-contact);
                for (int column=0;column<columns;column++)
                {
                    float u=column/(columns-1f), a=2*u-1;
                    float ragged=.093f*Mathf.Sin(row*12.8f+column*17.24f+seed);
                    float across=a*(1-.22f*b*b)+a*a*ragged;
                    float length=b*(1-.17f*a*a)+b*b*ragged*1.41f;
                    if (row==rows-1 && column==2+seed%6) length-=.48f;
                    float fold=Mathf.Sin(across*4.2f+b*1.78f+seed+t*7f);
                    float roll=(a+.28f*b)*crease;
                    // The leading edge catches first. The fold rises on impact,
                    // then relaxes without ironing the torn panel flat.
                    float pleat=Mathf.Max(0,1-Mathf.Abs(a+.21f*b-ridge)*2.45f);
                    float height=.31f*fold*crease+.56f*roll*roll+.13f*b;
                    height+=pleat*pleat*(.18f*contact+.57f*buckle);
                    var point=p+x*((Mathf.Sin(across*crease)/crease-.10f*contact*a)*r)
                        +z*(length*r*.79f)+y*(r*height);
                    point.y=Mathf.Max(floor.y+.019f,point.y);
                    Color tone=Color.Lerp(new Color(.65f,.56f,.47f),Color.white,.59f+.38f*fold);
                    int n=f.Sample(point,tone,AttackSolids.FinishType.Textile,atlas.x+u*.199f,atlas.y+v*.199f);
                    if (row!=0 && column!=0) f.Join(n-columns-1,n-columns,n-1,n);

                    // Keep the grid contiguous. Perimeter thread ends are emitted
                    // after the last row, using its measured frayed edge.
                    if (row==rows-1) ragEdge[column]=point;
                }
            }
            for (int j=0;j<columns-1;j++)
            {
                var a=ragEdge[j]+Up*.006f;
                var b=ragEdge[j+1]+Up*.006f;
                float loose=(j+seed)%3==0 ? .43f : .092f;
                f.Arc(a,(a+b)*.5f+z*(loose*r)+y*(.07f*r),b,.009f,Canvas,Lint,1,5);
            }
        }

        private readonly Vector3[] ragEdge=new Vector3[11];

        private void Stuffing(AttackSolids form,float age)
        {
            float settle = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.54f,1.26f,age));
            form.Strength *= 1f-.52f*settle;
            var forward = root.forward;
            var right = root.right;
            // Keep the large button continuous across the last living frame and
            // the first frame of the burst. Spin about its own axis before it tips flat.
            float fly = Mathf.Clamp01(age/.69f), hop = Mathf.Clamp01((age-.69f)/.32f);
            var landing = InRoom(floor+forward*1.35f+right*.63f,room,floor.y+.075f);
            var pos = Vector3.Lerp(button,landing,fly) + Up*(3.52f*fly*(1-fly)+.94f*hop*(1-hop));
            var face = Quaternion.Slerp(fastening,Quaternion.LookRotation(Up,forward),fly)*
                Quaternion.Euler(0,26*Mathf.Sin(hop*Mathf.PI),fly*540+hop*34);
            form.SewnButton(pos,face,.312f,MrCuddlesBoss.Lacquer,Lint);
            for (int side=-1;side<=1;side+=2)
            {
                var tail = Vector3.Lerp(seam,landing+right*(.69f*side)-forward*.76f,fly*fly);
                form.Arc(pos,(pos+tail)*.5f+right*(.5f*side)+Up*(1-fly)*.43f,tail,.012f,Canvas,Lint);
            }

            // The coat falls first. The cotton slows down and drifts apart
            // while the heavy clasp is already bouncing on the boards.
            int panels=CombatVisuals.Details(12,3);
            int clouds=CombatVisuals.Details(35,5);
            for (int i=0;i<panels+clouds;i++)
            {
                var seed=spray[i];
                bool cloth=i<panels;
                float elapsed=age-seed.x*(cloth ? .06f : .135f);
                if (elapsed<0) continue;
                float duration=cloth ? .48f+seed.y*.27f : .76f+seed.y*.39f;
                float t=Mathf.Clamp01(elapsed/duration);
                if (!cloth) t+=t*t*(1-t);
                float a=i*2.399963f+seed.x*1.12f;
                var ray=right*Mathf.Cos(a)+forward*Mathf.Sin(a);
                float lift=cloth ? .37f+.54f*seed.y : .63f+.91f*seed.y;
                float size=cloth ? .215f+.22f*seed.x : .074f+.134f*seed.x;
                var end=InRoom(floor+ray*(.24f+seed.z*(cloth ? 2.26f : 3.13f)),room,
                    floor.y+(cloth ? .041f : .49f*size));
                float slide=cloth ? t*(1.34f-.34f*t) : 1-(1-t)*(1-t)*(1-t);
                var p=Vector3.Lerp(Vector3.Lerp(center,seam,.54f),end,slide);
                p.y=Mathf.Lerp(seam.y,end.y,t)+4*lift*t*(1-t);
                p+=Vector3.Cross(Up,ray)*((cloth?.14f:.42f)*Mathf.Sin(a+t*7)*Mathf.Sin(Mathf.PI*t));
                float spin=t+t*t*(1-t);
                var turn=Quaternion.Euler(360*spin,seed.x*261+spin*115,Mathf.Sin(spin*Mathf.PI)*125*Mathf.Sin(a));
                if (cloth) Patch(form,p,turn,size,t,i);
                else Tuft(form,p,turn,size*(1-.23f*t),i);
            }
        }
    }
}
