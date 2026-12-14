using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Cinematics
{
    /// <summary>A private film set: tactile tabletop props and two door-side childhood memories.
    /// No state is written to the gameplay bedroom, models, lights, or camera.</summary>
    public sealed class AlbumCutSet : MonoBehaviour
    {
        private readonly List<Object> owned = new();
        private Transform board, album, turning, reveal, memory, backpack;
        private Transform firstPhoto, secondPhoto, reversePhoto;
        private Renderer leftPrint;
        private Material firstLeftPrint, turnedLeftPrint;
        private Material leather, leatherEdge, pages, paper, ink, photoBorder, brass, paintedWood, doorWood,
            wallpaper, hallWall, plank, carpet, clothRed, clothWheat, denim, darkDenim, soles, skinA, skinS,
            hairA, hairS, eyeLight, iris, satchelCloth, lining, scarlet, ochre, dullBlue, pine, schoolWall, glass;

        public Transform AlbumTransform => album;
        public Vector3 AlbumFocus => album ? album.TransformPoint(new Vector3(0,.026f,.018f)) : transform.position;

        internal static AlbumCutSet Create(Transform owner, IntroAlbumHeroProps props, Transform adamVisualRoot = null, Transform sonyaVisualRoot = null)
        {
            var root = new GameObject("Album and childhood memory backlot");
            if (owner) root.transform.SetParent(owner, false);
            var set = root.AddComponent<AlbumCutSet>();
            set.BuildMaterials();
            set.BuildAlbum();
            set.Sideboard();
            set.BuildMemory(props);
            set.MakeAlbumPhotos(adamVisualRoot, sonyaVisualRoot);
            return set;
        }

        // The left cover (positive local X from Elena’s side) folds about the spine.
        // Its origin stays on the table when the time cursor is dragged backwards.
        internal float Closed { get; private set; }
        internal Vector3 Edge(float width,float depth) =>
            board.TransformPoint(new Vector3(width,.015f,depth));
        internal Vector3 PageEdge => turning.TransformPoint(new Vector3(.238f,.025f,-.129f));

        internal void StageAlbum(float clock,int memory)
        {
            float E(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,clock));
            Closed=1-E(46.43f,48.47f)+E(151.95f,153.51f);
            ShowAlbum(clock<216.5f && memory==0,E(56.56f,58.4f),Closed);
        }

        internal void Carry(float clock,AlbumRig mother)
        {
            float E(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,clock));
            float pickup=E(41.55f,42.23f);
            float down=E(44.51f,46.21f);
            float place=E(46.35f,48.62f);
            float pull=E(150.47f,152.05f);
            // Keep the near edge in front of her blouse until both hands clear the table.
            Vector3 carry=mother.Shoulder+mother.Front*.361f-Vector3.up*.21f;
            Vector3 start=new(.977f,.959f,2.411f);
            Vector3 table=new(.342f,.822f,1.269f);
            Vector3 centre=Vector3.Lerp(Vector3.Lerp(start,carry,pickup),table,down);
            var position=centre-Vector3.right*(.189f*place-.017f*pull)-Vector3.forward*(.070f*place-.031f*pull);
            var angle=Quaternion.Euler(0,Mathf.Lerp(-2,6,place)-8*pull,0);
            var grip=Quaternion.LookRotation(-mother.Front,Vector3.up);
            var rot=Quaternion.Slerp(Quaternion.Slerp(Quaternion.Euler(0,180,0),grip,pickup),angle,down);
            album.SetPositionAndRotation(position+rot*Vector3.right*(.143f*(1-E(44.51f,46.20f))),rot);
        }

        void Sideboard()
        {
            var shelf=Group(transform,"Sideboard behind Elena");
            shelf.position=new Vector3(.98f,0,2.45f);
            RoundBox(shelf,"Veneer top",new(0,.928f,0),new(.68f,.048f,.45f),.012f,doorWood);
            Box(shelf,"Carcass",new(0,.516f,.009f),new(.634f,.816f,.382f),paintedWood);
            for (int i=0;i<3;i++)
            {
                float y=.25f+.266f*i;
                RoundBox(shelf,"Drawer",new(0,y,-.197f),new(.62f,.257f,.027f),.007f,doorWood);
                RoundBox(shelf,"Pull",new(0,y,-.225f),new(.13f,.024f,.035f),.005f,brass);
            }
            for(int i=0;i<4;i++)Box(shelf,"Foot",new(i%2==0?-.265f:.265f,.064f,i<2?-.147f:.147f),new(.043f,.132f,.05f),doorWood);
        }

        public void ShowAlbum(bool visible, float pageTurn, float close=0)
        {
            if (!album) return;
            if (album.gameObject.activeSelf != visible) album.gameObject.SetActive(visible);
            pageTurn = Mathf.Clamp01(pageTurn);
            float turn = Ease(pageTurn);
            // The right leaf lifts around the binding, like a turned sheet rather than a floating dissolve.
            turning.localRotation = Quaternion.Euler(0,0,180*turn);
            turning.localPosition = new Vector3(0,.018f + .026f*turn + .010f*Mathf.Sin(Mathf.PI*turn),0);
            turning.gameObject.SetActive(visible && pageTurn < .998f);
            // At rest the print joins the cover stack, preserving its position through the close.
            leftPrint.sharedMaterial=pageTurn<.998f ? firstLeftPrint : turnedLeftPrint;
            var fold=Quaternion.Euler(0,0,180*close);
            board.localRotation=fold;
            board.localPosition=Vector3.up*.039f-fold*(Vector3.up*.039f);
            reveal.gameObject.SetActive(visible);
            firstPhoto.gameObject.SetActive(pageTurn < .81f);
            secondPhoto.gameObject.SetActive(true);
        }

        public void AlbumCamera(float seconds, out Vector3 position, out Vector3 lookAt)
        {
            float t = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(seconds/7f));
            position=album.TransformPoint(Vector3.Lerp(new Vector3(-.01f,.52f,.21f),new Vector3(-.11f,.405f,.12f),t));
            lookAt=album.TransformPoint(Vector3.Lerp(new Vector3(-.025f,.02f,-.011f),new Vector3(-.10f,.022f,-.028f),t));
        }

        private AlbumMemory performance;
        private Transform thresholdShadow;
        private Light hallSpot;
        internal float MemoryLens=>performance.Lens;

        public void ShowMemory(int kind,float seconds,float speech=0)
        {
            if(memory.gameObject.activeSelf!=(kind!=0))memory.gameObject.SetActive(kind!=0);
            if(kind==0)return;
            performance.Perform(kind,seconds,speech);
            performance.FinishPose(kind);
            float shade=kind==1?Mathf.SmoothStep(0,1,Mathf.InverseLerp(6.62f,7.7f,seconds))*
                Mathf.SmoothStep(1,0,Mathf.InverseLerp(10.49f,11.31f,seconds)):0;
            thresholdShadow.localScale=new Vector3(.43f*shade,.002f,.105f);
            hallSpot.intensity=6.7f-1.6f*shade;
        }

        public void MemoryCamera(int kind,float seconds,out Vector3 position,out Vector3 lookAt)
            =>performance.Frame(kind,seconds,out position,out lookAt);

        private void BuildMaterials()
        {
            leather=Make("Brown album leather",new Color(.31f,.151f,.084f),.27f,Pattern(11,4.7f,2));
            leatherEdge=Make("Worn binding seam",new Color(.46f,.261f,.122f),.18f,Pattern(12,5,2));
            pages=Make("Uneven paper edge",new Color(.63f,.515f,.360f),.08f,Pattern(23,9,3));
            paper=Make("Cotton album paper",new Color(.81f,.704f,.53f),.1f,Pattern(17,4.1f,1));
            ink=Make("Faded carbon ink",new Color(.26f,.19f,.126f),.1f);
            photoBorder=Make("Photograph satin border",new Color(.91f,.815f,.65f),.13f,Pattern(53,5,1));
            brass=Make("Tarnished brass",new Color(.52f,.39f,.20f),.56f,Pattern(90,8,2));
            paintedWood=Make("Memory skirting paint",new Color(.29f,.22f,.19f),.24f,Pattern(83,5,0));
            doorWood=Make("Amber veneer",new Color(.34f,.204f,.122f),.28f,Pattern(63,12,0));
            wallpaper=Make("Bedroom paper, faded gray flowers",new Color(.34f,.37f,.33f),.1f,Pattern(79,6,4));
            hallWall=Make("Hallway clay-green",new Color(.38f,.43f,.36f),.16f,Pattern(50,5,4));
            plank=Make("Scuffed linoleum planks",new Color(.39f,.29f,.215f),.22f,Pattern(102,7,0));
            carpet=Make("Childhood woven rug",new Color(.33f,.21f,.206f),.11f,Pattern(104,7,5));
            clothRed=Make("Adam's washed burgundy sweater",new Color(.28f,.105f,.088f),.12f,Pattern(25,8,2));
            clothWheat=Make("Sonya's sand-green wool",new Color(.43f,.45f,.34f),.10f,Pattern(21,8,2));
            denim=Make("Adam's slate-blue trousers",new Color(.24f,.28f,.33f),.13f,Pattern(54,5,2));
            darkDenim=Make("Sonya's soot-brown trousers",new Color(.28f,.244f,.216f),.13f,Pattern(74,5,2));
            soles=Make("Scuffed shoe rubber",new Color(.18f,.15f,.12f),.14f);
            skinA=Make("Adam, childhood complexion",new Color(.65f,.43f,.31f),.18f,Pattern(56,3,1));
            skinS=Make("Sonya, childhood complexion",new Color(.71f,.49f,.37f),.18f,Pattern(47,3,1));
            hairA=Make("Adam's chestnut matted hair",new Color(.12f,.086f,.061f),.23f,Pattern(19,5,0));
            hairS=Make("Sonya's chestnut cropped hair",new Color(.16f,.097f,.056f),.24f,Pattern(31,6,0));
            eyeLight=Make("Cream eye white",new Color(.69f,.59f,.48f),.28f);
            iris=Make("Iris gray-brown",new Color(.20f,.19f,.16f),.22f);
            satchelCloth=Make("School satchel canvas",new Color(.30f,.132f,.105f),.12f,Pattern(73,5,2));
            lining=Make("Satchel edging",new Color(.177f,.181f,.171f),.13f,Pattern(72,7,5));
            scarlet=Make("Cinnabar toy varnish",new Color(.57f,.19f,.13f),.23f,Pattern(81,8,0));
            ochre=Make("Ochre toy varnish",new Color(.62f,.42f,.17f),.24f,Pattern(21,8,0));
            dullBlue=Make("Worn school blue",new Color(.222f,.345f,.38f),.21f,Pattern(13,9,1));
            pine=Make("Amber pine",new Color(.48f,.284f,.148f),.28f,Pattern(13,8,0));
            schoolWall=Make("School, pebbled green plaster",new Color(.52f,.555f,.461f),.06f,Pattern(81,6,4));
            glass=Make("Foggy window glass",new Color(.34f,.44f,.47f),.49f,Pattern(87,3,1));
        }

        private void BuildAlbum()
        {
            album = Group(transform,"Old brown family album");
            album.gameObject.SetActive(false);
            board=Group(album,"Hinged cover and leaves");
            RoundBox(album,"Left board",new(-.146f,.003f,0),new(.285f,.014f,.371f),.009f,leather);
            RoundBox(board,"Right board",new(.146f,.003f,0),new(.285f,.014f,.371f),.009f,leather);
            RoundBox(board,"Embossed inset",new(.146f,-.0046f,0),new(.236f,.002f,.318f),.008f,leatherEdge);
            RoundBox(board,"Inset leather",new(.146f,-.006f,0),new(.23f,.002f,.312f),.008f,leather);
            for(int i=0;i<3;i++)RoundBox(board,"Gilt rule",new(.146f,-.0076f,-.078f+i*.013f),new(.125f-i*.033f,.0015f,.0035f),.001f,brass);
            RoundBox(album,"Rounded spine",new Vector3(0,.012f,0),new Vector3(.055f,.025f,.378f),.014f,leatherEdge);
            for (int side=-1;side<=1;side+=2)
            {
                for (int i=0;i<5;i++)
                {
                    float lift=i*.0018f;
                    var edge=RoundBox(side==1?board:album,"Showing leaf "+i,new Vector3(side*(.142f-i*.0014f),.012f+lift,i*.0005f),
                        new Vector3(.263f-i*.0013f,.0028f,.344f-i*.0011f),.009f,(i%2==0)?pages:paper);
                    edge.localRotation=Quaternion.Euler(0,side*(i-.7f)*.24f,0);
                }
                for (int i=0;i<26;i++)
                {
                    float z=-.158f+i*.0123f;
                    Box(album,"Spine stitch",new Vector3(side*.0224f,.025f,z),new Vector3(.0051f,.0009f,.0047f),brass);
                }
            }
            // The cover and stand-in use table axes. All printed details use the
            // reader's axes, with local +Z running away from Elena towards the cake.
            var left=Group(board,"School album page");
            var right=Group(album,"Right page stack");
            left.localRotation=right.localRotation=Quaternion.Euler(0,180,0);
            Page(left,-1,paper);
            Mark(left,"Year mark",new Vector3(-.240f,.026f,-.139f),.096f,ink);
            Mark(left,"Second ink mark",new Vector3(-.236f,.026f,-.152f),.061f,ink);
            for (int i=0;i<3;i++)
                Box(left,"Archival tissue",new Vector3(-.237f+i*.019f,.027f,.127f),new Vector3(.014f,.001f,.014f),photoBorder);
            reveal=Group(right,"School portrait page");
            Page(reveal,1,paper);
            RoundBox(reveal,"Inside back cover",new Vector3(.144f,.017f,0),new Vector3(.265f,.005f,.35f),.004f,pages);
            secondPhoto=PhotoMount(reveal,new Vector3(.141f,.034f,.009f),.215f,.153f,4f,"School portrait");
            Mark(reveal,"Two pencil lines",new Vector3(.056f,.032f,-.115f),.144f,ink);
            turning=Group(right,"Turning leaf");
            Page(turning,1,paper);
            firstPhoto=PhotoMount(turning,new Vector3(.138f,.033f,.025f),.217f,.153f,-5f,"Siblings assembling the toy");
            Mark(turning,"A name written below the print",new Vector3(.069f,.031f,-.105f),.124f,ink);
            var reverse=Group(turning,"Reverse of leaf");
            reverse.localRotation=Quaternion.Euler(0,0,180);
            reverse.localPosition=Vector3.up*.044f;
            var mount=new Vector3(-.151f,.032f,.037f);
            reversePhoto=PhotoMount(reverse,mount,.187f,.117f,6f,"Truck detail");
            leftPrint=PhotoMount(left,mount,.187f,.117f,6f,"Old print left").GetComponent<Renderer>();
        }

        private void Page(Transform root,int side,Material mat)
        {
            const int strips=15;
            var vertices=new Vector3[(strips+1)*2];
            var uv=new Vector2[vertices.Length];
            var tris=new int[strips*6];
            for (int i=0;i<=strips;i++)
            {
                float t=i/(float)strips;
                float x=(.015f+.258f*t)*side;
                float y=.020f+.014f*Mathf.Exp(-t*9)+.0055f*t*t*t;
                vertices[i*2]=new Vector3(x,y,-.172f);
                vertices[i*2+1]=new Vector3(x,y,.172f);
                uv[i*2]=new Vector2(t,0);
                uv[i*2+1]=new Vector2(t,1);
                if (i==strips) continue;
                int a=i*2,b=a+1,c=a+2,d=a+3,k=i*6;
                if(side>0) { tris[k]=a;tris[k+1]=b;tris[k+2]=c;tris[k+3]=b;tris[k+4]=d;tris[k+5]=c; }
                else { tris[k]=a;tris[k+1]=c;tris[k+2]=b;tris[k+3]=b;tris[k+4]=c;tris[k+5]=d; }
            }
            Surface(root,"Curved cotton leaf",vertices,uv,tris,mat,true);
        }

        private Transform PhotoMount(Transform parent,Vector3 position,float width,float height,float yaw,string name)
        {
            var mount=Group(parent,name);
            mount.localPosition=position;
            mount.localRotation=Quaternion.Euler(0,yaw,0);
            RoundBox(mount,"Ivory print stock",Vector3.zero,new Vector3(width+.016f,.002f,height+.020f),.004f,photoBorder);
            var photo=Plane(mount,"Printed emulsion",new Vector3(0,.0018f,.0018f),width,height,photoBorder);
            for (int x=-1;x<=1;x+=2)
            for(int z=-1;z<=1;z+=2)
            {
                const float f=.015f;
                Vector3 p=new(x*(width*.5f+.007f),.003f,z*(height*.5f+.008f));
                Surface(mount,"Folded paper photo corner",new []{p,p+new Vector3(-x*f,0,0),p+new Vector3(0,0,-z*f)},
                    new []{Vector2.zero,Vector2.right,Vector2.up},new[]{0,1,2},pages,true);
            }
            return photo;
        }

        private void Mark(Transform parent,string name,Vector3 from,float length,Material mat)
        {
            var random=new System.Random(Mathf.RoundToInt(length*100000));
            for(int i=0;i<14;i++)
            {
                float x=i*length/14f;
                float z=(float)(random.NextDouble()-.5)*.0034f;
                var stroke=Box(parent,name,from+new Vector3(x,0,z),new Vector3(length*.045f,.0005f,.0011f+Mathf.Abs(z)*.4f),mat);
                stroke.localRotation=Quaternion.Euler(0,(float)(random.NextDouble()-.5)*36,0);
            }
        }


        private void BuildMemory(IntroAlbumHeroProps props)
        {
            memory=Group(transform,"Memory 1 and 2, both sides of the locked door");
            memory.SetPositionAndRotation(new Vector3(118,1,-96),Quaternion.identity);
            performance=new AlbumMemory(memory,props);
            RoundBox(performance.Bolt,"Sliding tongue",Vector3.zero,new Vector3(.087f,.014f,.014f),.003f,brass);
            RoundBox(memory,"Catch",new Vector3(-.311f,.99f,-.076f),new Vector3(.02f,.032f,.018f),.004f,paintedWood);
            // The camera is on the free edge of the set. Nothing from the live apartment is in its frustum.
            PanelWall(memory,new Vector3(-2.16f,1.10f,0),new Vector3(.10f,2.2f,4.2f),wallpaper);
            PanelWall(memory,new Vector3(-.2f,1.1f,-2.14f),new Vector3(4.1f,2.2f,.09f),wallpaper);
            PanelWall(memory,new Vector3(-.2f,1.1f,1.94f),new Vector3(4.1f,2.2f,.09f),hallWall);
            for (int i=0;i<18;i++)
            {
                float x=-2.2f+i*.259f;
                var floor=Box(memory,"Linoleum plank",new Vector3(x,-.036f,-.08f),new Vector3(.257f,.071f,4.16f),plank);
                floor.localRotation=Quaternion.Euler(0,(i%3-1)*.025f,0);
            }
            PanelWall(memory,new Vector3(1.74f,1.16f,0),new Vector3(.1f,2.38f,4.0f),hallWall);
            Box(memory,"Hall-to-bedroom partition",new Vector3(-1.59f,1.01f,0),new Vector3(1.13f,2.03f,.12f),hallWall);
            Box(memory,"Door right partition growing dark",new Vector3(.08f,1.01f,0),new Vector3(.76f,2.03f,.12f),hallWall);
            Box(memory,"Door header wall",new Vector3(-.65f,1.99f,0),new Vector3(.81f,.25f,.12f),hallWall);
            Door(memory,new Vector3(-.65f,.91f,0));
            // The late-evening hallway catches light beneath the fixed leaf.
            Box(memory,"Line of hallway amber under the door",new Vector3(-.65f,.006f,-.070f),
                new Vector3(.68f,.004f,.055f),Flat("Old fluorescent sliver",new Color(.82f,.47f,.20f)));
            thresholdShadow=Box(memory,"Shadow that stops at the threshold",new Vector3(-.62f,.010f,-.145f),new Vector3(.49f,.002f,.105f),carpet);
            Rug(memory,new Vector3(-.70f,.01f,-.88f),1.75f,1.19f);
            backpack=Satchel(memory,new Vector3(-1.11f,.039f,-.72f),157f,true);
            Frame(memory,new Vector3(-.86f,1.37f,-.073f),.15f,.182f,dullBlue,9);
            Frame(memory,new Vector3(-1.45f,1.49f,-.073f),.19f,.17f,ochre,-4);
            Frame(memory,new Vector3(-1.19f,1.17f,-.073f),.16f,.12f,paper,4);
            Box(memory,"Hall skirting top",new Vector3(.16f,.035f,.09f),new Vector3(1.1f,.07f,.041f),paintedWood);
            Box(memory,"Bedroom skirting top",new Vector3(-1.59f,.034f,-.093f),new Vector3(1.12f,.068f,.048f),paintedWood);
            var shelving=Group(memory,"Short childhood shelving");
            shelving.localPosition=new Vector3(-1.96f,.0f,-1.30f);
            for(int i=0;i<2;i++)
            {
                Box(shelving,"Pine shelf",new Vector3(0,.27f+i*.263f,0),new Vector3(.34f,.020f,.68f),pine);
                for(int j=0;j<4;j++)
                    Box(shelving,"Crayon boxes",new Vector3((j%2-.5f)*.075f,.30f+i*.263f,-.205f+j*.106f),
                        new Vector3(.127f,.063f,.091f),new[]{paper,dullBlue,ochre,scarlet}[j]);
            }
            for(int j=-1;j<=1;j+=2)
                Box(shelving,"Pine upright",new Vector3(0,.31f,j*.335f),new Vector3(.34f,.62f,.022f),pine);
            Spot(memory,"Window light in child's room",new Vector3(.40f,1.91f,-1.31f),new Vector3(-.68f,.32f,-.34f),new Color(.55f,.65f,.87f),6.2f,3.8f,83);
            Spot(memory,"Hall light",new Vector3(.04f,1.91f,.92f),new Vector3(-.72f,.28f,.36f),new Color(1f,.70f,.41f),6.7f,3.6f,88); hallSpot=memory.Find("Hall light").GetComponent<Light>();
            Spot(memory,"Dull return light in memory",new Vector3(-1.59f,1.19f,-.91f),new Vector3(-.67f,.46f,-.27f),new Color(.64f,.72f,.85f),2.6f,2.7f,72);
            Spot(memory,"Cool bounced light along Adam's cheek",new Vector3(-1.08f,1.08f,-.20f),new Vector3(-.52f,.89f,-.34f),new Color(.65f,.73f,.84f),.93f,1.0f,75);
            Spot(memory,"Warm paint bounce along Sonya's cheek",new Vector3(-1.1f,.88f,.245f),new Vector3(-.58f,.55f,.39f),new Color(1f,.78f,.57f),1.0f,1.0f,71);
            memory.gameObject.SetActive(false);
        }

        private void Door(Transform root,Vector3 position)
        {
            var frame=Group(root,"Closed bedroom door and jamb");
            frame.localPosition=position;
            for(int side=-1;side<=1;side+=2)
            {
                RoundBox(frame,"Routed jamb",new Vector3(side*.384f,.008f,0),new Vector3(.071f,1.871f,.183f),.010f,paintedWood);
                for (int step=0;step<2;step++)
                    Box(frame,"Warm bevel strip",new Vector3(side*(.343f+step*.013f),.014f,-.083f),new Vector3(.008f,1.81f,.009f),doorWood);
            }
            RoundBox(frame,"Routed lintel",new Vector3(0,.934f,0),new Vector3(.83f,.073f,.181f),.009f,paintedWood);
            RoundBox(frame,"Closed solid leaf",new Vector3(0,.019f,0),new Vector3(.699f,1.768f,.064f),.013f,doorWood);
            foreach (float z in new[]{-.034f,.034f})
            {
                for (int i=0;i<2;i++)
                {
                    float y=i==0?-.44f:.36f, height=i==0?.48f:.62f;
                    RoundBox(frame,"Raised hardwood panel",new Vector3(0,y,z),new Vector3(.506f,height,.020f),.021f,doorWood);
                    float zz=z+Mathf.Sign(z)*.013f;
                    foreach (float side in new[]{-1f,1f})
                    {
                        Box(frame,"Long bevel highlight",new Vector3(side*.240f,y,zz),new Vector3(.0078f,height-.026f,.003f),paintedWood);
                        Box(frame,"Short bevel highlight",new Vector3(0,y+side*(height*.5f-.012f),zz),new Vector3(.468f,.0072f,.003f),paintedWood);
                    }
                }
                if(z<0)continue;
                RoundBox(frame,"Tarnished escutcheon",new Vector3(.255f,-.023f,z*1.41f),new Vector3(.052f,.172f,.012f),.011f,brass);
                Ball(frame,"Porcelain door handle",new Vector3(.251f,.003f,z*2.35f),new Vector3(.041f,.029f,.054f),brass);
                Ball(frame,"Recessed keyhole",new Vector3(.255f,-.078f,z*1.63f),new Vector3(.010f,.023f,.002f),soles);
            }
        }

        private Transform Child(Transform root,string label,Vector3 position,float yaw,bool girl,bool sitting,bool assembling)
        {
            var kid=AlbumMemory.Child(root,girl);
            kid.Root.name=label;
            float height=sitting?.12f:.56f;
            AlbumMemory.Ground(kid,root.position+position+Vector3.up*height,yaw,sitting?1:0,girl);
            kid.Bend(sitting?18:0,0,0);
            kid.Look(root.position+new Vector3(.06f,sitting?.06f:1.04f,sitting?.23f:-1.6f));
            if(assembling)
            {
                var block=root.position+new Vector3(girl?.091f:-.191f,.124f,.261f);
                (girl?kid.Left:kid.Right).Hand(block,kid.Front-Vector3.up*.39f,Vector3.down,.38f);
            }
            return kid.Root;
        }

        private Transform Satchel(Transform parent,Vector3 position,float angle,bool torn)
        {
            var bag=Group(parent,torn?"School bag with torn strap":"School satchel");
            bag.localPosition=position;
            bag.localRotation=Quaternion.Euler(torn?21f:0f,angle,torn?12f:0f);
            RoundBox(bag,"Padded main compartment",new Vector3(0,.141f,0),new Vector3(.259f,.274f,.139f),.030f,satchelCloth);
            RoundBox(bag,"Canvas gusset",new Vector3(0,.126f,.074f),new Vector3(.219f,.215f,.048f),.026f,lining);
            RoundBox(bag,"Flap",new Vector3(0,.162f,.102f),new Vector3(.228f,.141f,.032f),.021f,satchelCloth);
            RoundBox(bag,"Stitched patch",new Vector3(-.040f,.174f,.121f),new Vector3(.077f,.052f,.007f),.008f,photoBorder);
            Box(bag,"Faded blue stripe",new Vector3(-.041f,.174f,.126f),new Vector3(.054f,.011f,.006f),dullBlue);
            Box(bag,"Flap clasp",new Vector3(.058f,.102f,.125f),new Vector3(.035f,.028f,.012f),brass);
            Box(bag,"Handle webbing",new Vector3(0,.291f,-.012f),new Vector3(.094f,.013f,.022f),lining);
            for(int side=-1;side<=1;side+=2)
            {
                Box(bag,"Handle link",new Vector3(side*.048f,.279f,-.012f),new Vector3(.017f,.034f,.024f),lining);
                if(!torn||side<0)
                    Limb(bag,"Continuous shoulder strap",new Vector3(side*.07f,.245f,-.069f),
                        new Vector3(side*.09f,.033f,-.09f),.017f,.017f,lining);
                else
                {
                    Limb(bag,"Torn webbing stub",new Vector3(.07f,.245f,-.069f),new Vector3(.121f,.146f,-.11f),.015f,.009f,lining);
                    Limb(bag,"Loose strap in front",new Vector3(.090f,.032f,-.080f),new Vector3(.224f,.012f,-.026f),.016f,.013f,lining);
                    for(int i=0;i<5;i++)
                        Limb(bag,"Unraveling fiber",new Vector3(.213f,.011f,-.034f+i*.004f),
                            new Vector3(.242f,.01f,-.035f+i*.0043f),.0014f,.00065f,pages);
                }
            }
            return bag;
        }

        private void Rug(Transform parent,Vector3 pos,float w,float h)
        {
            Box(parent,"Woven rug",pos,new Vector3(w,.010f,h),carpet);
            for (int s=-1;s<=1;s+=2)
            {
                Box(parent,"Rug border warp",pos+new Vector3(s*(w*.5f-.052f),.006f,0),new Vector3(.039f,.0008f,h-.047f),paper);
                Box(parent,"Rug border weft",pos+new Vector3(0,.006f,s*(h*.5f-.048f)),new Vector3(w-.062f,.0008f,.035f),paper);
                for (int i=0;i<24;i++)
                    Box(parent,"Tied fringe",pos+new Vector3(w*(i/24f-.48f),-.0007f,s*(h*.5f+.009f)),new Vector3(.006f,.007f,.029f),pages);
            }
        }

        private void Frame(Transform parent,Vector3 pos,float w,float h,Material tint,float angle)
        {
            var t=Group(parent,"Very old family picture");
            t.localPosition=pos;
            t.localRotation=Quaternion.Euler(0,0,angle);
            RoundBox(t,"Stained family frame",Vector3.zero,new Vector3(w,h,.018f),.006f,pine);
            Box(t,"Matte picture paper",new Vector3(0,0,-.011f),new Vector3(w*.82f,h*.80f,.004f),paper);
            Box(t,"Sun-faded image",new Vector3(0,0,-.014f),new Vector3(w*.72f,h*.71f,.001f),tint);
            for(int i=0;i<3;i++)
            {
                Box(t,"Figure on photo",new Vector3((i-1)*w*.16f,-.008f,-.016f),new Vector3(w*.112f,h*.29f,.001f),wallpaper);
                Ball(t,"Old photo face",new Vector3((i-1)*w*.16f,h*.10f,-.017f),new Vector3(w*.10f,h*.12f,.001f),skinS);
            }
        }


        private void MakeAlbumPhotos(Transform adamModel,Transform sonyaModel)
        {
            // The recognizable hair color comes from the actual film cast when available. The
            // bodies below are made with child proportions, not downscaled adult silhouettes.
            CopyHairTint(adamModel,hairA);
            CopyHairTint(sonyaModel,hairS);
            var first=Group(transform,"Photo backlot: arranging the constructor");
            first.position=new Vector3(172,2,-137);
            Box(first,"Living room floor",new Vector3(0,-.071f,0),new Vector3(5,.12f,4.4f),plank);
            Box(first,"Behind living-room window",new Vector3(0,1.26f,1.62f),new Vector3(5,2.52f,.14f),wallpaper);
            Box(first,"Living-room side",new Vector3(-2.01f,1.26f,0),new Vector3(.10f,2.52f,3.8f),wallpaper);
            Box(first,"Skirting, warm wood",new Vector3(0,.044f,1.53f),new Vector3(4,.088f,.061f),paintedWood);
            Rug(first,new Vector3(0,.002f,.11f),2.33f,1.74f);
            Window(first,new Vector3(.80f,1.16f,1.52f),1.37f,1.33f);
            Frame(first,new Vector3(-.84f,1.34f,1.525f),.31f,.263f,ochre,-4f);
            Child(first,"Young Adam in the old photograph",new Vector3(-.42f,0,.32f),107f,false,true,true);
            Child(first,"Young Sonya in the old photograph",new Vector3(.44f,0,.29f),-123f,true,true,true);
            var blocks=Group(first,"Wooden constructor with deliberately missing blocks");
            blocks.localPosition=new Vector3(-.03f,0,.26f);
            for (int i=0;i<14;i++)
            {
                float x=(i%5-2)*.113f,z=(i/5-1)*.118f;
                var b=RoundBox(blocks,"Scattered painted toy brick",new Vector3(x,.025f,z),
                    new Vector3(.095f,.047f,.060f),.006f,new[]{scarlet,ochre,dullBlue,pine}[i%4]);
                b.localRotation=Quaternion.Euler(0,(i*71)%64,0);
            }
            Box(blocks,"Toy truck wheelbarrow chassis",new Vector3(.063f,.043f,.11f),new Vector3(.258f,.062f,.129f),dullBlue);
            Box(blocks,"Toy truck cab",new Vector3(.141f,.100f,.11f),new Vector3(.087f,.105f,.122f),ochre);
            foreach(float x in new[]{-.02f,.138f})
            foreach(float z in new[]{.034f,.182f})
                Ball(blocks,"Toy truck wood wheel",new Vector3(x,.038f,z),new Vector3(.066f,.065f,.025f),soles);
            Spot(first,"Window throw",new Vector3(.41f,2.72f,.55f),new Vector3(-.26f,.34f,.13f),new Color(.85f,.85f,.89f),10f,5.6f,92);
            Spot(first,"Room light",new Vector3(-1.12f,1.61f,-1.23f),new Vector3(-.14f,.22f,.33f),new Color(1f,.77f,.54f),7f,4.8f,84);
            var earlier=Snapshot(first,new Vector3(-.77f,.708f,-.591f),new Vector3(.372f,.496f,.302f),"Sonya and the truck",11,false);
            var detail=Snapshot(first,new Vector3(.11f,1.30f,-.34f),new Vector3(.068f,.107f,.314f),"Wooden truck",16,false);
            var imageA=Snapshot(first,new Vector3(1.13f,1.25f,-1.46f),new Vector3(0,.34f,.28f),"Builders in the family room",20);

            var school=Group(transform,"Photo backlot: outside school");
            school.position=new Vector3(215,2,-142);
            Box(school,"Schoolyard pavement",new Vector3(0,-.065f,0),new Vector3(7,.12f,6),plank);
            Box(school,"Green school wall",new Vector3(0,1.95f,1.68f),new Vector3(5.8f,3.9f,.244f),schoolWall);
            Box(school,"Paint below the windows",new Vector3(0,.64f,1.52f),new Vector3(5.81f,1.28f,.06f),dullBlue);
            for(int i=0;i<7;i++)
                Box(school,"School siding seam",new Vector3(0,1.31f+i*.147f,1.536f),new Vector3(5.8f,.008f,.009f),paintedWood);
            Window(school,new Vector3(-1.52f,1.74f,1.48f),1.45f,1.50f);
            Window(school,new Vector3(1.59f,1.74f,1.48f),1.50f,1.50f);
            var schoolDoor=Group(school,"School entry porch");
            schoolDoor.localPosition=new Vector3(.05f,.0f,1.46f);
            Box(schoolDoor,"Dark double entrance",new Vector3(0,1.04f,0),new Vector3(1.10f,2.08f,.062f),doorWood);
            Box(schoolDoor,"Door split",new Vector3(0,1.02f,-.044f),new Vector3(.019f,2.04f,.008f),soles);
            for(int i=-1;i<=1;i+=2)
            {
                Box(schoolDoor,"Door glass",new Vector3(i*.268f,1.46f,-.046f),new Vector3(.354f,.593f,.009f),glass);
                Box(schoolDoor,"Push bar",new Vector3(i*.265f,1.007f,-.062f),new Vector3(.231f,.029f,.022f),brass);
                Box(schoolDoor,"School ivy tile",new Vector3(i*.61f,.925f,-.032f),new Vector3(.095f,1.84f,.124f),pine);
            }
            for(int step=0;step<3;step++)
                Box(schoolDoor,"Entrance step",new Vector3(0,.026f*step,-.32f+step*.083f),
                    new Vector3(1.60f-step*.07f,.049f,.29f),paintedWood);
            for(int i=0;i<7;i++)
                Box(school,"Weathered paving seam",new Vector3((i-3)*.51f,.001f,.14f),new Vector3(.012f,.002f,3.4f),pages);
            var pupil=Child(school,"Adam outside primary school",new Vector3(.125f,0,.27f),177f,false,false,false);
            var rucksack=Satchel(pupil,new Vector3(.0f,.59f,-.134f),0,false);
            rucksack.localScale=Vector3.one*1.17f;
            for (int side=-1;side<=1;side+=2)
                Limb(pupil,"Worn red shoulder strap visible from front",new Vector3(side*.088f,.916f,-.019f),
                    new Vector3(side*.112f,.68f,.077f),.015f,.012f,lining);
            Spot(school,"Cloudy daylight",new Vector3(-1.85f,3.65f,-.55f),new Vector3(0,.74f,.57f),new Color(.75f,.84f,1f),23f,7f,91);
            Spot(school,"Rebound from pavement",new Vector3(.91f,1.22f,-1.8f),new Vector3(0,.42f,.51f),new Color(.89f,.83f,.72f),6f,5.2f,79);
            var imageB=Snapshot(school,new Vector3(1.26f,.97f,-2.14f),new Vector3(.07f,.65f,.56f),"Second-year school portrait",43);
            firstPhoto.GetComponent<Renderer>().sharedMaterial=Flat("Old sibling print emulsion",Color.white,imageA);
            secondPhoto.GetComponent<Renderer>().sharedMaterial=Flat("Old school print emulsion",Color.white,imageB);
            firstLeftPrint=Flat("Earlier family print residue",new Color(.92f,.93f,.84f),earlier);
            turnedLeftPrint=Flat("Truck detail print",Color.white,detail);
            reversePhoto.GetComponent<Renderer>().sharedMaterial=turnedLeftPrint;
            leftPrint.sharedMaterial=firstLeftPrint;
        }

        private void CopyHairTint(Transform reference,Material target)
        {
            if(!reference) return;
            foreach(var renderer in reference.GetComponentsInChildren<Renderer>(true))
            foreach(var material in renderer.sharedMaterials)
            {
                if(!material || !material.name.Contains("hair",StringComparison.OrdinalIgnoreCase)) continue;
                string key=material.HasProperty("_BaseColor")?"_BaseColor":"_Color";
                if(!material.HasProperty(key)) continue;
                var c=material.GetColor(key);
                if(c.maxColorComponent<.045f || c.maxColorComponent>.66f) continue;
                if(target.HasProperty("_BaseColor")) target.SetColor("_BaseColor",Color.Lerp(target.GetColor("_BaseColor"),c,.29f));
                return;
            }
        }

        private void Window(Transform root,Vector3 position,float w,float h)
        {
            var t=Group(root,"Four-pane window");
            t.localPosition=position;
            Box(t,"Weathered window surround",Vector3.zero,new Vector3(w,h,.074f),paintedWood);
            Box(t,"Almond-painted frame",new Vector3(0,0,-.048f),new Vector3(w*.94f,h*.93f,.035f),paper);
            for(int x=-1;x<=1;x+=2)
            for(int y=-1;y<=1;y+=2)
            {
                Box(t,"Fogged pane",new Vector3(x*w*.234f,y*h*.229f,-.071f),new Vector3(w*.413f,h*.411f,.007f),glass);
                Box(t,"Long daylight glint",new Vector3(x*w*.234f-.08f,y*h*.229f,-.078f),new Vector3(.034f,h*.372f,.001f),dullBlue);
            }
        }

        private Texture2D Snapshot(Transform stage,Vector3 camera,Vector3 aim,string title,int seed,bool last=true)
        {
            const int w=480,h=330;
            var rig=Group(stage,"Still photograph view");
            rig.localPosition=camera;
            rig.rotation=Quaternion.LookRotation(stage.TransformPoint(aim)-rig.position,Vector3.up);
            var view=rig.gameObject.AddComponent<Camera>();
            view.enabled=false;
            view.fieldOfView=35;
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=new Color(.27f,.32f,.33f);
            view.nearClipPlane=.055f;
            view.farClipPlane=16;
            view.allowHDR=false;
            view.allowMSAA=false;
            var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            RenderTexture prior=RenderTexture.active;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,true);
            tex.name=title+" (aged print)";
            owned.Add(tex);
            try
            {
                view.targetTexture=target;
                view.Render();
                RenderTexture.active=target;
                tex.ReadPixels(new Rect(0,0,w,h),0,0,false);
                var pixels=tex.GetPixels32();
                int brightest=0;
                foreach(var c in pixels) brightest=Mathf.Max(brightest,Mathf.Max(c.r,Mathf.Max(c.g,c.b)));
                if(brightest<18) throw new InvalidOperationException("The private photo camera returned an empty image.");
                var random=new System.Random(seed);
                for (int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    int i=y*w+x;
                    var c=pixels[i];
                    float l=(.29f*c.r + .58f*c.g + .13f*c.b)/255f;
                    float dx=(x-(w-1)*.5f)/(w*.5f),dy=(y-(h-1)*.5f)/(h*.5f);
                    float v=Mathf.Clamp01(1-.17f*(dx*dx+dy*dy));
                    float grain=(float)(random.NextDouble()-.5)*.084f;
                    float dust=random.NextDouble()>.995?-.075f:0;
                    byte Byte(float f)=> (byte)(255*Mathf.Clamp01(f));
                    pixels[i]=new Color32(Byte(.044f+v*(.76f*c.r/255f+.16f*l)+grain+dust),
                        Byte(.048f+v*(.73f*c.g/255f+.12f*l)+grain+dust),
                        Byte(.050f+v*(.69f*c.b/255f+.12f*l)+grain+dust),255);
                }
                tex.SetPixels32(pixels);
                tex.Apply(true,false);
            }
            catch(Exception e)
            {
                Debug.LogWarning("A family photo could not be collected from the private camera: "+e.Message,this);
                var pixels=new Color32[w*h];
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    float u=x/(float)w,v=y/(float)h;
                    float floor=v<.32f?.24f:.49f;
                    float dark=seed==20
                        ? Mathf.Min(Portrait(u,v,.34f,.42f,.16f),Portrait(u,v,.65f,.41f,.15f))
                        : Portrait(u,v,.52f,.45f,.18f);
                    float n=Mathf.PerlinNoise(u*60f+seed,v*55f)*.13f;
                    pixels[y*w+x]=new Color(floor*dark+n+.080f,floor*dark+n+.054f,floor*dark+n+.032f,1);
                }
                tex.SetPixels32(pixels);
                tex.Apply(true,false);
                static float Portrait(float x,float y,float cx,float cy,float width)
                {
                    float head=(x-cx)*(x-cx)/(width*.26f*width*.26f)+(y-cy-.14f)*(y-cy-.14f)/(.102f*.102f);
                    float body=(x-cx)*(x-cx)/(width*.52f*width*.52f)+(y-cy+.03f)*(y-cy+.03f)/(.13f*.13f);
                    return Mathf.Min(head,body)<1f?.46f:1f;
                }
            }
            finally
            {
                view.targetTexture=null;
                RenderTexture.active=prior;
                RenderTexture.ReleaseTemporary(target);
                if(last)
                {
                    stage.gameObject.SetActive(false);
                    Destroy(stage.gameObject);
                }
                else Destroy(rig.gameObject);
            }
            tex.filterMode=FilterMode.Bilinear;
            tex.wrapMode=TextureWrapMode.Clamp;
            return tex;
        }


        private Texture2D Pattern(int seed, float cells, int kind)
        {
            const int size=96;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true);
            texture.name="Album backlot grain "+seed;
            texture.wrapMode=TextureWrapMode.Repeat;
            texture.filterMode=FilterMode.Bilinear;
            var pixels=new Color32[size*size];
            var random=new System.Random(seed);
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                float u=x/(float)size,v=y/(float)size;
                float coarse=Mathf.PerlinNoise(seed+u*cells,v*cells+35f);
                float speck=(float)random.NextDouble();
                float weight=kind switch
                {
                    0=>.71f + .14f*coarse+.10f*Mathf.PerlinNoise(seed+u*24f,v*3.1f)+.05f*speck,
                    1=>.81f + .12f*coarse+.07f*speck,
                    2=>.72f + .10f*coarse+.09f*((x+y)%3==0?0:1)+.09f*speck,
                    3=>.69f + .19f*coarse+.12f*(Mathf.Sin(y*2.7f)*.5f+.5f),
                    4=>.69f+.13f*coarse+.10f*(Mathf.Sin(u*21f*Mathf.PI)*Mathf.Sin(v*21f*Mathf.PI)*.5f+.5f)+.08f*speck,
                    _=>.68f+.16f*coarse+.11f*((x%3==0||y%3==0)?0:1)+.05f*speck
                };
                byte c=(byte)Mathf.Clamp(Mathf.RoundToInt(weight*255),0,255);
                pixels[y*size+x]=new Color32(c,c,c,255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            owned.Add(texture);
            return texture;
        }

        private Material Make(string name,Color tint,float smooth,Texture tex=null)
        {
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader) shader=Shader.Find("Standard");
            if(!shader) shader=Shader.Find("Unlit/Color");
            var mat=new Material(shader){name=name};
            if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",tint);
            if(mat.HasProperty("_Color")) mat.SetColor("_Color",tint);
            if(mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",smooth);
            if(mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness",smooth);
            if(tex && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",tex);
            if(tex && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex",tex);
            owned.Add(mat);
            return mat;
        }

        private Material Flat(string name,Color tint,Texture tex=null)
        {
            Shader shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(!shader) shader=Shader.Find(tex?"Unlit/Texture":"Unlit/Color");
            if(!shader) return Make(name,tint,.1f,tex);
            var mat=new Material(shader){name=name};
            if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",tint);
            if(mat.HasProperty("_Color")) mat.SetColor("_Color",tint);
            if(tex&&mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",tex);
            if(tex&&mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex",tex);
            owned.Add(mat);
            return mat;
        }

        private static Transform Group(Transform parent,string name)
        {
            var n=new GameObject(name).transform;
            n.SetParent(parent,false);
            return n;
        }

        private static void Spot(Transform parent,string name,Vector3 position,Vector3 focus,Color tint,float power,float range,float angle)
        {
            var node=Group(parent,name);
            node.localPosition=position;
            node.localRotation=Quaternion.LookRotation(focus-position);
            var light=node.gameObject.AddComponent<Light>();
            light.type=LightType.Spot;
            light.color=tint;
            light.intensity=power;
            light.range=range;
            light.spotAngle=angle;
            light.innerSpotAngle=angle*.60f;
            light.shadows=LightShadows.None;
        }

        private Transform Geom(Transform parent,string name,Mesh mesh,Material mat)
        {
            var node=Group(parent,name);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return node;
        }

        private Mesh cube, sphere;
        private Transform Box(Transform root,string name,Vector3 at,Vector3 dims,Material mat)
        {
            if(!cube)
            {
                var verts=new List<Vector3>(24);
                var uv=new List<Vector2>(24);
                var triangles=new List<int>(36);
                Face(Vector3.forward,Vector3.right,Vector3.up);
                Face(Vector3.back,Vector3.left,Vector3.up);
                Face(Vector3.right,Vector3.back,Vector3.up);
                Face(Vector3.left,Vector3.forward,Vector3.up);
                Face(Vector3.up,Vector3.right,Vector3.back);
                Face(Vector3.down,Vector3.right,Vector3.forward);
                cube=MeshAsset("Backlot rectangular stock",verts.ToArray(),uv.ToArray(),triangles.ToArray());
                void Face(Vector3 n,Vector3 r,Vector3 u)
                {
                    int i=verts.Count;
                    n*=.5f;r*=.5f;u*=.5f;
                    verts.AddRange(new[]{n-r-u,n+r-u,n+r+u,n-r+u});
                    uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                    triangles.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
                }
            }
            var node=Geom(root,name,cube,mat);
            node.localPosition=at;
            node.localScale=dims;
            return node;
        }

        private Transform RoundBox(Transform root,string name,Vector3 at,Vector3 dims,float rad,Material mat)
        {
            const int resolution=5;
            const int sides=resolution*4;
            float x=dims.x*.5f,z=dims.z*.5f,y=dims.y*.5f;
            float r=Mathf.Min(rad,Mathf.Min(x,z)*.98f);
            float bevel=Mathf.Min(dims.y*.23f,r*.65f);
            var verts=new Vector3[sides*4+2];
            var uv=new Vector2[verts.Length];
            var tri=new List<int>(sides*24);
            for(int layer=0;layer<4;layer++)
            {
                float inset=layer==0||layer==3?bevel:0;
                float yy=layer switch{0=>-y,1=>-y+bevel,2=>y-bevel,_=>y};
                for(int c=0;c<4;c++)
                for(int i=0;i<resolution;i++)
                {
                    float angle=(c+i/(float)(resolution-1))*Mathf.PI*.5f;
                    float cx=(c==0||c==3?1:-1)*(x-r),cz=(c<=1?1:-1)*(z-r);
                    Vector3 p=new(cx+Mathf.Cos(angle)*(r-inset),yy,cz+Mathf.Sin(angle)*(r-inset));
                    int id=layer*sides+c*resolution+i;
                    verts[id]=p;
                    uv[id]=new Vector2(p.x/dims.x+.5f,p.z/dims.z+.5f);
                }
            }
            int bottom=sides*4,top=bottom+1;
            verts[bottom]=new Vector3(0,-y,0);verts[top]=new Vector3(0,y,0);
            uv[bottom]=uv[top]=new Vector2(.5f,.5f);
            for(int i=0;i<sides;i++)
            {
                int next=(i+1)%sides;
                for(int layer=0;layer<3;layer++)
                {
                    int a=layer*sides+i,b=layer*sides+next,c=(layer+1)*sides+i,d=(layer+1)*sides+next;
                    tri.AddRange(new[]{a,c,b,b,c,d});
                }
                tri.AddRange(new[]{bottom,i,next,top,3*sides+next,3*sides+i});
            }
            var node=Geom(root,name,MeshAsset(name,verts,uv,tri.ToArray()),mat);
            node.localPosition=at;
            return node;
        }

        private Transform Ball(Transform root,string name,Vector3 at,Vector3 dims,Material mat)
        {
            if(!sphere)
            {
                const int rows=8,cols=14;
                var verts=new Vector3[(rows+1)*(cols+1)];
                var uv=new Vector2[verts.Length];
                var triangles=new List<int>(rows*cols*6);
                for(int r=0;r<=rows;r++)
                for(int c=0;c<=cols;c++)
                {
                    float y=r/(float)rows,v=c/(float)cols;
                    float h=Mathf.PI*(y-.5f),a=2*Mathf.PI*v;
                    int i=r*(cols+1)+c;
                    verts[i]=new Vector3(Mathf.Cos(h)*Mathf.Cos(a),Mathf.Sin(h),Mathf.Cos(h)*Mathf.Sin(a))*.5f;
                    uv[i]=new Vector2(v,y);
                    if(r==rows||c==cols)continue;
                    int next=(r+1)*(cols+1)+c;
                    triangles.AddRange(new[]{i,next,i+1,i+1,next,next+1});
                }
                sphere=MeshAsset("Backlot rounded child silhouette",verts,uv,triangles.ToArray());
                var normals=new Vector3[verts.Length];
                for(int i=0;i<verts.Length;i++)normals[i]=verts[i].normalized;
                sphere.normals=normals;
            }
            var node=Geom(root,name,sphere,mat);
            node.localPosition=at;
            node.localScale=dims;
            return node;
        }

        private Transform Loft(Transform root,string name,Vector3 at,Vector3[] rings,Material mat,int sides)
        {
            var verts=new Vector3[rings.Length*sides+2];
            var uv=new Vector2[verts.Length];
            var tris=new List<int>(sides*rings.Length*6);
            for(int y=0;y<rings.Length;y++)
            for(int r=0;r<sides;r++)
            {
                float angle=2*Mathf.PI*r/sides;
                int id=y*sides+r;
                verts[id]=new Vector3(rings[y].x*Mathf.Cos(angle),rings[y].y,rings[y].z*Mathf.Sin(angle));
                uv[id]=new Vector2(r/(float)(sides-1),y/(float)(rings.Length-1));
                if(y==rings.Length-1)continue;
                int a=id,b=y*sides+(r+1)%sides,c=id+sides,d=b+sides;
                tris.AddRange(new[]{a,c,b,b,c,d});
            }
            int low=rings.Length*sides,hi=low+1,last=(rings.Length-1)*sides;
            verts[low]=new Vector3(0,rings[0].y,0);verts[hi]=new Vector3(0,rings[^1].y,0);
            for(int i=0;i<sides;i++)
                tris.AddRange(new[]{low,i,(i+1)%sides,hi,last+(i+1)%sides,last+i});
            var node=Geom(root,name,MeshAsset(name,verts,uv,tris.ToArray()),mat);
            node.localPosition=at;
            return node;
        }

        private Transform Limb(Transform root,string name,Vector3 from,Vector3 to,float a,float b,Material mat)
        {
            Vector3 step=to-from;
            var node=Loft(root,name,from,new[]{new Vector3(a*.75f,-.005f,a*.75f),
                new Vector3(a,.018f,a),new Vector3(b,Mathf.Max(.019f,step.magnitude-.018f),b),
                new Vector3(b*.78f,step.magnitude+.007f,b*.78f)},mat,8);
            node.localRotation=Quaternion.FromToRotation(Vector3.up,step);
            return node;
        }

        private void PanelWall(Transform root,Vector3 at,Vector3 dimensions,Material mat)
            => Box(root,"Closed in by patterned plaster",at,dimensions,mat);

        private Transform Plane(Transform parent,string title,Vector3 pos,float w,float h,Material mat)
        {
            float x=w*.5f,z=h*.5f;
            var node=Surface(parent,title,new[]{new Vector3(-x,0,-z),new Vector3(-x,0,z),new Vector3(x,0,z),new Vector3(x,0,-z)},
                new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},new[]{0,1,2,0,2,3},mat,false);
            node.localPosition=pos;
            return node;
        }

        private Transform Surface(Transform root,string name,Vector3[] points,Vector2[] uv,int[] tris,Material mat,bool both)
        {
            if(both)
            {
                int n=points.Length;
                var p=new Vector3[n*2];var tex=new Vector2[n*2];var t=new int[tris.Length*2];
                Array.Copy(points,p,n);Array.Copy(points,0,p,n,n);
                Array.Copy(uv,tex,n);Array.Copy(uv,0,tex,n,n);
                Array.Copy(tris,t,tris.Length);
                for(int i=0;i<tris.Length;i+=3)
                { t[tris.Length+i]=tris[i]+n;t[tris.Length+i+1]=tris[i+2]+n;t[tris.Length+i+2]=tris[i+1]+n; }
                points=p;uv=tex;tris=t;
            }
            return Geom(root,name,MeshAsset(name,points,uv,tris),mat);
        }

        private Mesh MeshAsset(string name,Vector3[] p,Vector2[] uv,int[] t)
        {
            var mesh=new Mesh{name=name,vertices=p,uv=uv,triangles=t};
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            owned.Add(mesh);
            return mesh;
        }

        private static float Ease(float t)=>t*t*(3f-2f*t);

        private void OnDestroy()
        {
            foreach(var resource in owned)
                if(resource) Destroy(resource);
            owned.Clear();
        }
    }
}
