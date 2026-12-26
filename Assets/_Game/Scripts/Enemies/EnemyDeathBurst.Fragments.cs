using UnityEngine;
using static UnityEngine.Mathf;

namespace FamilyPortrait.Enemies
{
    internal sealed partial class EnemyDeathBurst
    {
        // Model each solid just once in its own space. The burst only transforms
        // these vertices; nothing is instantiated for individual pieces.
        private void BuildFragment(ref Fragment f, int index)
        {
            f.first = vertices.Count;
            float s = f.seed;
            if (f.droplet)
                Lobe(Vector3.zero, new(.66f,.43f,1.15f), piece, s, 4, 5);
            else switch (kind)
            {
                case Residue.Blood:
                    Color fibre = new(.79f,.35f,.2f,.62f);
                    if (index % 4 == 0)
                    {
                        Lobe(Vector3.zero, new(1.31f,.68f,.89f), piece, s);
                        Lobe(new(.47f,.25f,.31f), new(.87f,.52f,.61f), wet, s+2);
                        float hook=.4f*Sin(s);
                        Tube(new(-1.06f,.24f,-.5f), new(-.46f,1.22f,hook), new(.95f,.38f,.37f),
                            .082f, fibre, s);
                        Tube(new(-.84f,.3f,-.3f), new(-.26f,1.15f,hook+.25f), new(.68f,.36f,.84f),
                            .12f, wet, s+1);
                        Tube(new(.48f,.05f,.19f), new(1.8f,.55f,.49f), new(1.64f,-.47f,-.82f),
                            .21f, piece, s+4);
                    }
                    else if (index % 4 == 1)
                    {
                        Lobe(Vector3.zero,new(.89f,.52f,1.43f),piece,s);
                        Lobe(new(.35f,.2f,-.5f),new(.74f,.35f,.76f),wet,s+3);
                        for(int i=0; i<3; i++)
                            Tube(new(-.46f+i*.21f,.1f,-1.34f),new(-.49f+i*.25f,.95f,-.49f),
                                new(.38f+i*.21f,.16f,.74f),.084f,i==0 ? fibre : piece,s+i,6);
                    }
                    else if (index % 4 == 2)
                    {
                        float bend = .66f + .62f*Sin(s);
                        Tube(new(-1.51f,-.08f,-.45f), new(-.51f,.28f,bend*2), new(1.6f,0,-.64f),
                            .37f+.15f*Cos(s), piece, s);
                        Tube(new(-1.55f,-.12f,-.46f), new(-.81f,.46f,bend*1.6f), new(1.15f,.03f,-.56f),
                            .112f, Sin(s) > 0 ? fibre : wet, s);
                        Lobe(new(-.8f,.06f,bend*.58f), new(.68f,.45f,.52f), wet, s+5);
                    }
                    else
                    {
                        Lobe(new(-.51f,0,0),new(.87f,.61f,.9f),wet,s);
                        Tube(new(-.8f,.1f,-.3f),new(.72f,.59f,-1.36f),new(1.14f,.07f,.38f),
                            .38f, piece, s);
                        Tube(new(1.14f,.07f,.38f),new(.79f,.24f,1.67f),new(-.43f,.14f,.6f),
                            .32f, wet, s+1);
                        Lobe(new(1.12f,.1f,.4f),new(.31f,.24f,.43f),piece,s+2,5,6);
                    }
                    break;
                case Residue.Insect:
                    if (index % 2 == 0)
                    {
                        Lobe(Vector3.zero, new(.88f,.58f,1.43f),piece,s);
                        for (int i = -1; i <= 1; i++)
                            Tube(new(-.89f,.02f,i*.47f), new(0,1.1f,i*.47f-.37f), new(.9f,.04f,i*.47f),
                                .096f, new(.069f,.026f,.009f,.84f), s+i, 5);
                    }
                    else
                    {
                        Vector3 joint = new(.28f,.42f,.77f);
                        Tube(new(-1.53f,0,-.72f), new(-.84f,.12f,.29f), joint, .25f, piece, s);
                        Lobe(joint, new(.3f,.23f,.25f), wet, s, 5, 6);
                        Tube(joint, new(1.22f,.17f,.17f), new(1.49f,-.04f,-1.34f), .127f, piece, s+1);
                    }
                    break;
                case Residue.Wet:
                    Lobe(Vector3.zero, new(1,.66f,1.21f), wet, s);
                    Lobe(new(.31f,.37f,-.2f), new(.62f,.50f,.54f),piece,s+2);
                    if (index%2==0)
                    {
                        Lobe(new(-.51f,.31f,.48f),new(.43f,.39f,.48f),piece,s+3,5,7);
                        Tube(new(-.71f,0,.4f),new(-2.2f,.37f,-.5f),new(.03f,-.43f,-1.83f),.16f,wet,s);
                    }
                    break;
                case Residue.Metal:
                    if (index%3 == 0) Wheel(true, s);
                    else if (index%3 == 1)
                    {
                        for (int j=0; j<3; j++)
                        {
                            float z = j*.64f-1;
                            Tube(new(-.45f,0,z),new(0,.84f,z+.14f),new(.45f,0,z+.32f),.086f,piece,s,4);
                            Tube(new(.45f,0,z+.32f),new(0,-.84f,z+.51f),new(-.45f,0,z+.64f),.086f,piece,s,4);
                        }
                    }
                    else Shard(s);
                    break;
                case Residue.Cloth:
                    if (index%5 == 0) Wheel(false, s);
                    else
                    {
                        Shard(s);
                        Tube(new(-.44f,0,-1.4f),new(-1.7f,.36f,.81f),new(-.86f,-.22f,1.83f),.055f,piece,s);
                    }
                    break;
                case Residue.Glass:
                    Shard(s);
                    break;
                case Residue.Dust:
                    Lobe(Vector3.zero, new(1.13f,.54f,.85f), piece, s);
                    Lobe(new(.74f,-.19f,.42f), new(.79f,.48f,.62f), wet, s+1, 5, 6);
                    for(int i=0; i<4; i++)
                        Tube(new(-1.43f,-.34f,Sin(i+s)),new(1.38f,.6f,-.92f),new(Cos(i*3+s),-.24f,1.43f),
                            .045f,piece,s+i,4);
                    break;
            }
            f.count = vertices.Count - f.first;
            float bottom = 0;
            for (int j=f.first; j<vertices.Count; j++)
            {
                vertices[j] *= f.radius;
                bottom = Min(bottom, vertices[j].y);
            }
            f.restHeight = .006f - bottom;
        }

        // Join two consecutive sections. The shared winding faces away from the core.
        private void Join(int count)
        {
            int k = vertices.Count-count;
            for (int j=0; j<count; j++)
            {
                int a=k+j, b=k+(j+1)%count;
                Tri(a-count,a,b); Tri(a-count,b,b-count);
            }
        }

        private void Lobe(Vector3 center, Vector3 radii, Color tone, float phase, int rings=7, int sides=9)
        {
            for (int i=0; i<=rings; i++)
            {
                float t=i/(float)rings, y=-Cos(PI*t);
                for (int j=0; j<sides; j++)
                {
                    float a=j*2*PI/sides;
                    float fold=Sin(a*3+phase+y*2)*.15f + Cos(a*5-y*3+phase)*.086f;
                    float w=Sin(PI*t)*(1+fold);
                    Vector3 local=new(Cos(a)*w+.17f*y, y*(.97f+fold*w), Sin(a)*w);
                    Point(center+Vector3.Scale(radii,local),Color.Lerp(dark,tone,.28f+.62f*t+fold));
                }
                if(i>0) Join(sides);
            }
        }

        private void Tube(Vector3 from, Vector3 mid, Vector3 to, float radius, Color tone, float phase, int steps=9)
        {
            const int sides=6;
            Vector3 axis=Vector3.Cross(mid-from,to-mid).normalized;
            for (int i=0; i<=steps; i++)
            {
                float t=i/(float)steps;
                Vector3 a=Vector3.Lerp(from,mid,t), b=Vector3.Lerp(mid,to,t);
                Vector3 center=Vector3.Lerp(a,b,t), up=Vector3.Cross(axis,b-a).normalized;
                float r=radius*(.21f+.82f*Sin(PI*t))*(1+.14f*Sin(phase+i*2.7f));
                for (int j=0; j<sides; j++)
                {
                    float angle=j*2*PI/sides;
                    Vector3 radial=axis*Cos(angle)+up*Sin(angle);
                    Point(center+radial*r, Color.Lerp(dark,tone,.64f+.31f*radial.y));
                }
                if (i>0) Join(sides);
            }
        }

        // Brass escapement wheels and rolled rims on discarded buttons.
        private void Wheel(bool gear, float phase)
        {
            int sides=gear ? 36 : 16;
            for(int ring=0; ring<4; ring++)
            {
                for(int j=0; j<sides; j++)
                {
                    float a=j*2*PI/sides;
                    float outer=gear && j%4<2 ? 1.24f : 1f;
                    float radius=ring is 1 or 2 ? outer : gear ? .34f : .16f;
                    float y=ring switch {0=>-.17f,1=>-.13f,2=>.17f,_=>.09f};
                    Vector3 point=new(Cos(a)*radius,y,Sin(a)*radius);
                    Color finish = gear ? piece : new Color(.32f,.048f,.025f,.64f);
                    Point(point,Color.Lerp(dark,finish,ring==2 ? 1f : .28f+.17f*Sin(phase+j)));
                }
                if(ring>0) Join(sides);
            }
            if (!gear) Tube(new(-.8f,.18f,0),new(.39f,.21f,0),new(1.54f,-.13f,.67f),.068f,dark,phase);
        }

        private void Shard(float phase)
        {
            bool glass=kind==Residue.Glass;
            bool cloth=kind==Residue.Cloth;
            float length=glass ? 1.4f+.62f*Sin(phase) : 1.55f;
            Color tone=cloth && Sin(phase)>.12f ? new Color(.35f,.06f,.047f,.05f) : piece;
            int steps=cloth ? 8 : 3;
            for(int i=0; i<=steps; i++)
            {
                float t=i/(float)steps;
                float width=glass ? (.62f+.25f*Cos(phase))*(1.04f-t) : .69f+.18f*Sin(phase+i*2);
                float y=cloth ? .31f*Sin(phase+t*7) : .24f*Abs(t-.44f);
                Vector3 c=new(glass ? t*Cos(phase)*.6f : .26f*Sin(t*4+phase),y,(t-.5f)*length*2);
                Vector3 edge=Vector3.right*width;
                Point(c-edge,Color.Lerp(dark,tone,.62f));
                Point(c-edge*.78f + Vector3.up*.085f,tone);
                Point(c+edge*.91f + Vector3.up*.035f,Color.Lerp(dark,tone,.39f));
                Point(c+edge+Vector3.forward*.14f,glass ? new Color(.68f,.98f,.97f,1) : tone);
                if (i==0) continue;
                for(int j=vertices.Count-4; j<vertices.Count-1; j++)
                {
                    Tri(j-4,j,j+1); Tri(j-4,j+1,j-3);
                }
            }
        }
    }
}
