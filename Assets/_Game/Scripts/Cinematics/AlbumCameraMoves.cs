using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    internal static class AlbumCameraMoves
    {
        // Local camera truck / pedestal / dolly in metres. A separate pan keeps the
        // dramatic subject framed while the foreground moves against the background.
        readonly struct Move
        {
            public readonly float start,end,yaw,pitch;
            public readonly Vector3 travel;
            public Move(float start,float end,float x,float y,float z,float yaw=0,float pitch=0)
            {
                this.start=start;this.end=end;
                travel=new Vector3(x,y,z);
                this.yaw=yaw;this.pitch=pitch;
            }
        }

        static readonly Move[] Moves=
        {
            new(0,3.4f,.078f,.025f,.055f,-4.4f,.8f),
            new(3.4f,5.96f,-.097f,-.041f,.087f,5.6f,-2.1f),
            new(5.96f,9.8f,-.25f,-.079f,.14f,3.8f,-1.5f),
            new(12.36f,14.6f,.054f,-.024f,.048f,-2.5f,-.8f),
            new(14.6f,16.6f,.024f,-.008f,.018f,-2.9f,-.8f),
            new(16.6f,19.52f,-.07f,.02f,.08f,2.1f,.8f),
            new(22.04f,26.7f,.28f,.12f,-.14f,-4,1.65f),
            new(31.32f,37.13f,.088f,.024f,.065f,-3.6f,1),
            new(39.57f,41.79f,.14f,-.054f,.09f,-3.3f,-3),
            new(44.67f,48.62f,.061f,.186f,.216f,-1,9),
            new(52.22f,56.45f,.13f,.012f,.056f,-5.4f),
            new(67.67f,71.12f,-.064f,0,.063f,2.98f),
            new(71.12f,74.54f,.047f,-.015f,.088f,-2.29f,-.92f),
            new(74.54f,78.32f,-.087f,.015f,.041f,4.45f),
            new(86.2f,91.8f,-.027f,.035f,.09f,1,1.7f),
            new(91.8f,93.26f,-.036f,-.014f,.039f,1.8f,-.6f),
            new(93.26f,97.48f,-.032f,-.034f,.038f,2,-1.83f),
            new(97.48f,99.48f,.051f,.172f,.082f,-3,6.17f),
            new(101.01f,103.18f,.042f,0,0,-4),
            new(104.4f,108.15f,-.05f,.012f,.065f,1.75f),
            new(111.48f,114.5f,.054f,-.028f,.055f,-4,-1.07f),
            new(120.42f,124.4f,.067f,0,.058f,-3.1f),
            new(133.22f,139.28f,-.092f,-.03f,.11f,3.18f,-1.62f),
            new(139.28f,144.84f,.077f,.026f,.04f,-3.23f,1.23f),
            new(157.72f,162.74f,-.15f,-.04f,.092f,5.06f,-1.56f),
            new(172.68f,177.1f,.29f,.19f,.32f,-4.2f,2),
            new(188.16f,191.07f,.16f,.19f,.028f,-5.9f,4.73f),
            new(191.07f,196.32f,-.078f,-.037f,.075f,4,-2.07f),
            new(199.7f,208.04f,-.09f,.022f,.086f,2.37f,.54f),
            new(216.5f,220.545f,-.09f,.108f,.144f,5,3),
            new(224.18f,227.55f,.047f,-.022f,.035f,-2,-1.27f),
            new(241.26f,246.85f,.078f,.014f,.043f,-6.25f,1.14f),
            new(248.8f,251.98f,-.117f,-.265f,.233f,4.96f,-7.2f),
            new(251.98f,254.48f,.044f,.017f,.034f,-3.45f,1),
            new(257.73f,259.01f,-.021f,0,.04f,1.4f),
            new(260.8f,264.75f,.194f,-.14f,.181f,-3.18f,-3),
            new(264.75f,271,.068f,-.058f,.066f,-3.73f,-2.64f),
            new(271,283.3f,-.026f,-.009f,.024f,3.6f,-1.2f),
            new(283.3f,AlbumStory.DeskInsert,.072f,.025f,.049f,-2.9f,1),
            new(AlbumStory.DeskInsert,AlbumStory.DeskReturn,.071f,-.020f,.026f,-1.1f,0),
            new(AlbumStory.DeskReturn,289.3f,.052f,.015f,.033f,-2,1),
            new(289.3f,298.966f,-.118f,.017f,.067f,5.96f,1),
            new(305.37f,309.82f,.066f,-.036f,.161f,-3,-1),
            new(309.82f,316.92f,.23f,-.09f,.187f,-5.2f,-1.6f),
            new(323.3f,327.6f,-.2f,.023f,.143f,4.77f,1),
            new(333.02f,338.2f,.15f,-.124f,.142f,-3.53f,-4.11f),
            new(338.2f,342.45f,-.052f,-.043f,.104f,2.52f,-2),
            new(352.28f,356,.088f,.031f,-.11f,-2.55f,1.33f),
            new(361.62f,365.5f,.136f,.31f,.088f,-2.85f,5.71f),
            new(AlbumStory.KnockbackMemory,AlbumStory.KnockbackMemory+1.38f,.052f,.025f,.032f,-2.8f,1.1f),
            new(AlbumStory.KnockbackMemory+1.38f,AlbumStory.KnockbackReturn,.024f,-.012f,.026f,-1.2f,.4f),
            new(375.32f,380.13f,-.083f,.017f,.088f,4,.93f),
            new(382.85f,385.52f,.033f,.016f,.103f,-1.62f,.8f)
        };

        internal static void Apply(Transform camera,float seconds)
        {
            foreach(var move in Moves)
            {
                if(seconds<move.start)break;
                if(seconds>=move.end)continue;
                // Centre the travel on the original camera mark. Each move settles
                // before the cut and never interpolates through walls into another set.
                float p=Mathf.SmoothStep(-.5f,.5f,Mathf.InverseLerp(move.start,move.end,seconds));
                camera.position+=camera.rotation*(move.travel*p);
                camera.rotation*=Quaternion.Euler(move.pitch*p,move.yaw*p,0);
                return;
            }
        }
    }
}
