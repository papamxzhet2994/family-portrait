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
            new(11.87f,13.45f,.019f,-.008f,.012f,-2.4f,-.8f),
            new(13.45f,15.32f,.039f,-.016f,.038f,-2.35f,-1.1f),
            new(15.32f,17.16f,-.029f,.014f,.043f,2.04f,.93f),
            new(17.16f,19.52f,-.063f,.02f,.054f,3.1f,.8f),
            new(19.52f,22.04f,.079f,.015f,.074f,-4.56f,.76f),
            new(22.04f,24.62f,.167f,.066f,-.081f,-3.1f,1.31f),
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
            new(172.68f,177.1f,.29f,.19f,.32f,-4.2f,2),
            new(188.16f,191.07f,.16f,.19f,.028f,-5.9f,4.73f),
            new(191.07f,196.32f,-.078f,-.037f,.075f,4,-2.07f),
            new(210.42f,214.15f,-.087f,.015f,.103f,3.8f,.45f),
            new(214.15f,216.5f,.055f,-.013f,.058f,-2.62f,-.6f),
            new(222.43f,224.18f,-.023f,.007f,.022f,1.56f,.3f),
            new(224.18f,227.55f,.047f,-.022f,.035f,-2,-1.27f),
            new(227.55f,230.46f,.053f,-.016f,.057f,-3.4f,-.96f),
            new(230.46f,233.3f,-.034f,-.012f,.056f,2.03f,-.81f),
            new(233.3f,236.72f,-.078f,-.018f,.033f,4.6f,-.9f),
            new(236.72f,239.9f,.035f,.008f,.061f,-2.61f,.52f),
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

        // Ease the longer tracks to a standstill before the hold. Use marks
        // independent of the character's vertical bob at each footfall.
        static float Travel(float seconds,float start,float end)
        {
            float t=Mathf.InverseLerp(start,end,seconds);
            return t*t*t*(10+t*(-15+6*t));
        }

        internal static float FitWidth(Camera view,float vertical)
        {
            float scale=Mathf.Max(1f,(16f/9f)/view.aspect);
            return 2*Mathf.Atan(scale*Mathf.Tan(.5f*vertical*Mathf.Deg2Rad))*Mathf.Rad2Deg;
        }

        internal static (Vector3 from,Vector3 aim,float lens) Portrait(Camera view,float seconds)
        {
            float settle=Travel(seconds,199.7f,205.18f);
            var from=Vector3.Lerp(new(.158f,1.48f,-.61f),new(-.125f,1.44f,-.39f),settle);
            var aim=Vector3.Lerp(new(-.124f,1.285f,1.74f),new(-.095f,1.32f,1.74f),settle);
            return (from,aim,FitWidth(view,36.8f));
        }

        internal static (Vector3 from,Vector3 aim,float lens) Approach(float seconds)
        {
            float t=Mathf.Clamp01((seconds-216.5f)/3.17f);
            t=Mathf.Lerp(t,Mathf.SmoothStep(0,1,t),.28f);
            var from=Vector3.Lerp(new(8.58f,1.07f,.67f),new(9.86f,1.16f,.60f),t);
            var aim=Vector3.Lerp(new(6.34f,.85f,.113f),new(8.27f,.87f,.11f),t);
            return (from,aim,Mathf.Lerp(51,66,t));
        }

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
