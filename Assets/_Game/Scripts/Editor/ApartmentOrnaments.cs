using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace FamilyPortrait.Editor
{
    internal static partial class ApartmentLookBuilder
    {
        // Each assemblage is a single low-poly mesh. The UV strips select enamels and metals.
        private sealed class Ornament
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<int> indices = new();
            private readonly List<Vector2> uv = new();
            private void Triangle(Vector3 a, Vector3 b, Vector3 c, int ink)
            {
                int i=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                float t=(ink+.5f)/8;
                uv.Add(new Vector2(t-.034f,.32f)); uv.Add(new Vector2(t+.032f,.13f)); uv.Add(new Vector2(t,.91f));
            }

            public void Rod(Vector3 from, Vector3 to, float radius, int ink)
            {
                Vector3 axis=(to-from).normalized;
                Vector3 x=Vector3.Cross(axis,Vector3.forward).normalized*radius;
                Vector3 y=Vector3.Cross(axis,x);
                Vector3 at=x;
                for (int i=1;i<=6;i++)
                {
                    float t=i*PI/3;
                    Vector3 next=x*Cos(t)+y*Sin(t);
                    Triangle(from+at,from+next,to+next,ink);
                    Triangle(from+at,to+next,to+at,ink);
                    at=next;
                }
            }

            public void Disc(Vector3 center, float rx, float ry, float relief, int ink, int count=16)
            {
                Vector3 prev=center+Vector3.right*rx;
                for (int i=1;i<=count;i++)
                {
                    float angle=-2*PI*i/count;
                    Vector3 point=center+new Vector3(Cos(angle)*rx,Sin(angle)*ry);
                    Triangle(center+Vector3.back*relief,prev,point,ink);
                    prev=point;
                }
            }

            private void Star(Vector3 p, float radius, int ink)
            {
                Vector3 last=p+Vector3.up*radius;
                for (int i=1;i<=10;i++)
                {
                    float angle=PI*.2f*i;
                    Vector3 point=p+new Vector3(Sin(angle),Cos(angle))*(i%2==0?radius:radius*.43f);
                    Triangle(p+Vector3.back*.05f,last,point,ink);
                    last=point;
                }
            }

            public void Mobile()
            {
                Rod(new(-.76f,0),new(.76f,-.09f),.016f,2);
                for (int i=0;i<5;i++)
                {
                    float x=(i-2)*.34f;
                    Vector3 hook=new(x,-.045f-.059f*x);
                    Vector3 drop=hook+Vector3.down*(.35f+.16f*((i*3)%5));
                    Rod(hook,drop,.0075f,3);
                    if (i==2)
                    {
                        Disc(drop,.205f,.205f,.019f,2);
                        Disc(drop+new Vector3(.076f,.035f,-.023f),.151f,.15f,.01f,6);
                    }
                    else Star(drop,.123f,i%2==0?4:3);
                }
            }

            public void Portrait(Vector3 at, float size)
            {
                Vector3 p=at+Vector3.down*(.55f*size);
                Rod(at,p+new Vector3(-.2f,.21f)*size,.011f,0);
                Rod(at,p+new Vector3(.2f,.21f)*size,.011f,0);
                Disc(at,.027f,.027f,.02f,2);
                void Oval(float z,float w,float h,int ink,float dy=0,float dx=0) =>
                    Disc(p+new Vector3(dx,dy,-z)*size,w*size,h*size,.009f,ink,24);
                Oval(.02f,.323f,.411f,0);
                Oval(.033f,.30f,.39f,2);
                Oval(.046f,.277f,.363f,1);
                Oval(.059f,.25f,.333f,3);
                Oval(.072f,.22f,.30f,5);
                Oval(.084f,.09f,.116f,0,.058f,-.015f);
                Oval(.094f,.045f,.058f,0,.036f,.061f);
                Oval(.106f,.048f,.077f,0,-.055f);
                Oval(.117f,.154f,.098f,0,-.14f);
                Oval(.129f,.068f,.011f,4,.065f,.02f);
            }

            public void Wiring()
            {
                Vector3 last=new(-.82f,-.04f);
                for (int i=1;i<=16;i++)
                {
                    float t=i/16f;
                    Vector3 next=new(-.82f+1.64f*t,-.04f-.32f*Sin(t*PI));
                    Rod(last,next,.018f,0);
                    if(i%4==0) Disc(next,.033f,.036f,.024f,2);
                    last=next;
                }
                Rod(last,last+Vector3.down*.81f,.024f,0);
                Rod(last+Vector3.left*.074f,last+new Vector3(-.074f,-.81f),.012f,2);
                Disc(last+new Vector3(-.038f,-.88f),.127f,.123f,.045f,3);
                Disc(last+new Vector3(-.038f,-.88f,-.049f),.066f,.064f,.028f,0);
                Rod(last+new Vector3(-.038f,-.88f,-.083f),last+new Vector3(-.038f,-1.23f,-.10f),.008f,3);
                Disc(last+new Vector3(-.038f,-1.24f,-.10f),.026f,.049f,.018f,4);
            }

            public void Handle(float x,float y)
            {
                Vector3 p=new(x,y,-.022f);
                Disc(p,.038f,.032f,.019f,2,10);
                Disc(p+Vector3.back*.021f,.02f,.018f,.012f,0,10);
                for (int i=0;i<8;i++)
                {
                    Vector3 At(float t) => p+new Vector3(.035f*Sin(t),.037f*(Cos(t)-1),-.034f);
                    Rod(At(i*PI/4),At((i+1)*PI/4),.007f,3);
                }
            }

            public Mesh Save(string name)
            {
                string path=Root+name+".asset";
                Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!mesh)
                {
                    mesh=new Mesh();
                    AssetDatabase.CreateAsset(mesh,path);
                }
                mesh.Clear();
                mesh.name=name;
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                EditorUtility.SetDirty(mesh);
                return mesh;
            }
        }
    }
}
