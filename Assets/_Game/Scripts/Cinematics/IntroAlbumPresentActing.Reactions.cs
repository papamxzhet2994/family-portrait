using UnityEngine;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Cinematics
{
    internal sealed partial class IntroAlbumPresentActing
    {
        // Cues are indexed from 1. Work in recorded seconds, independent of the
        // compressed clock that drives the original body poses.
        float Line(int line)=>cues[line-1].start;

        void Listen(AlbumRig listener,AlbumRig speaker,int line,float turn,float delay=.14f,float hold=.43f,float tilt=0)
        {
            var cue=cues[line-1];
            Glance(listener,speaker.Pupils,cue.start+delay,cue.start+cue.duration+hold,turn,tilt);
        }

        void Glance(AlbumRig actor,Vector3 point,float from,float to,float turn,float tilt=0)
        {
            if(seconds<=from || seconds>=to+.73f)return;
            // Shift fixation first, then let the neck catch up. Short glances
            // finish before the head reaches its full rotation.
            float eyes=Pulse(from,from+.135f,to,to+.27f);
            float head=Pulse(from+.105f,Mathf.Min(from+.76f,to),to+.08f,to+.73f);
            actor.Look(point,tilt,turn*head,eyes);
        }

        void DinnerReactions()
        {
            // A private joke over the phone, then another one over the album.
            Listen(Elena,Viktor,1,.47f);
            Listen(Sonya,Adam,3,.84f,-.21f,.31f,5);
            Listen(Adam,Sonya,3,.89f,.24f,1.53f,3);
            Listen(Sonya,Adam,4,.93f,.05f,1.05f,4);
            Listen(Sonya,Viktor,5,.67f,.55f);
            Listen(Viktor,Adam,6,.83f);
            Listen(Sonya,Elena,7,.87f,.18f,.8f,-4);
            Listen(Elena,Sonya,8,.64f);
            Listen(Adam,Sonya,10,.63f,.21f,.37f,3);
            Listen(Sonya,Adam,11,.81f,.23f,.58f,5);
            Listen(Adam,Sonya,12,.87f);
            Listen(Elena,Viktor,14,.77f,-.02f,.81f,4);
            Listen(Sonya,Adam,15,.9f,.65f,1.1f,-4);
            Listen(Adam,Sonya,16,.76f,.27f,.15f);
            Listen(Viktor,Sonya,16,.65f,.4f);
            Listen(Elena,Adam,18,.96f,.12f,2.4f,2);
            Listen(Viktor,Adam,18,.87f,.49f,1.16f);

            // Viktor meets the question, retreats to the cup and looks to Elena
            // for the answer. Sonya checks on Adam before challenging her father.
            Glance(Viktor,Adam.Pupils,Line(22)+.27f,Line(25)-.99f,1,-3);
            Glance(Viktor,Cup.position,Line(25)-1.05f,Line(26)+.08f,.84f,4);
            Listen(Elena,Viktor,23,.68f,.18f,1.81f);
            Listen(Sonya,Adam,24,.89f,.05f,1.52f,-4);
            Listen(Viktor,Sonya,26,.95f,.16f,1.1f);
            Listen(Adam,Sonya,26,.42f,.28f,.42f);
            Listen(Sonya,Viktor,27,.98f);
            Listen(Viktor,Adam,28,.76f,.31f,.04f);
            Glance(Viktor,Elena.Eye,Line(29)-.26f,Line(30)+.28f,.87f,-3);
            Listen(Elena,Viktor,29,.91f,.24f);
            Listen(Adam,Elena,30,.97f,.15f,1.56f);
            Listen(Elena,Adam,31,.94f,.18f,1.65f);
            Listen(Sonya,Adam,31,1,.16f,3.8f,5);
            Listen(Viktor,Adam,31,.48f,.51f);
            Listen(Elena,Sonya,33,.98f,.15f,.84f);
            Listen(Adam,Sonya,35,.49f,.31f,.53f,-4);
            Listen(Elena,Viktor,37,.87f,.17f,1.06f);
            Listen(Sonya,Adam,39,.84f,.19f,1.31f,-3);
            Listen(Viktor,Adam,39,.72f,.33f);
            Listen(Elena,Adam,42,.71f);
            Listen(Adam,Elena,43,.54f,.41f);
            Listen(Adam,Viktor,45,.59f,.42f);
            Listen(Sonya,Adam,48,.43f,.28f,.29f,3);

            float tease=Pulse(13.13f,13.89f,16.12f,16.48f);
            float laugh=Pulse(16.24f,16.88f,18.48f,20.07f);
            float album=Pulse(49.06f,49.57f,53.01f,56.12f);
            float flinch=Pulse(64.53f,65.11f,66.07f,68.52f);
            float challenge=Pulse(104.78f,105.89f,110.53f,111.69f)+Pulse(118.76f,119.54f,122.91f,125.26f);
            float hurt=Pulse(129.57f,132.16f,134.89f,135.41f)+Pulse(136.38f,137.67f,142.54f,146.5f);
            float refuse=Pulse(171.24f,173.76f,181.93f,187.54f);
            float photo=Pulse(203.83f,206.72f,208.14f,208.68f);
            Adam.React(
                smile:.55f*Pulse(14.09f,15.17f,17.87f,19.74f)+.36f*album+.17f*Pulse(24,24.5f,25,26.1f),
                concern:.73f*challenge+.86f*hurt+.56f*refuse,
                knit:.53f*flinch+.44f*Pulse(77.9f,79,82.64f,83.5f)+.4f*refuse,
                lift:.52f*Pulse(125,125.52f,126.59f,128.8f),
                press:.84f*hurt+.63f*Pulse(201.25f,202.17f,206.82f,207.55f),
                narrow:.45f*laugh+.55f*hurt,
                shut:Pulse(137.11f,137.2f,137.32f,137.63f),
                nod:2.6f*laugh+3.4f*hurt-2.8f*flinch,
                glanceX:.49f*Pulse(135.81f,135.96f,136.43f,136.67f),
                glanceY:-.65f*hurt-.47f*Pulse(201,201.15f,202.85f,203.24f));

            float defend=Pulse(73.63f,74.54f,79.7f,82.92f)+Pulse(113.02f,113.68f,117.77f,119.18f)
                         +Pulse(143.77f,144.92f,148.03f,149.97f);
            float empathy=Pulse(66.2f,68.54f,73.45f,74.51f)+Pulse(82.57f,83.56f,90.34f,91.74f)
                         +Pulse(105.41f,106.24f,112.92f,113.76f)+Pulse(130,135.84f,141.41f,143.84f)
                         +Pulse(149,149.91f,158.38f,162.6f);
            Sonya.React(smile:.74f*tease+.91f*laugh+.69f*album+.48f*photo,
                concern:.88f*empathy+.26f*defend,knit:.79f*defend,
                lift:.75f*tease+.86f*Pulse(37.06f,37.39f,38.04f,39)+.63f*Pulse(53.08f,53.47f,54.24f,55.3f),
                press:.64f*empathy+.48f*Pulse(146.42f,147.2f,149.34f,149.61f),
                narrow:.71f*laugh+.35f*defend, nod:-2.8f*tease+3.2f*laugh,tilt:2.1f*empathy);

            float relish=Pulse(64.83f,65.92f,69.16f,72.27f);
            float dismiss=Pulse(76.69f,77.4f,80.14f,82.38f)+Pulse(138.39f,138.91f,141.67f,143.16f)
                         +Pulse(153.04f,154.16f,156.71f,157.59f);
            float scold=Pulse(84,85.26f,87.79f,90.05f)+Pulse(125.62f,128.89f,134.35f,136.27f)
                       +Pulse(144.93f,145.81f,149.13f,150.66f)+Pulse(192.1f,192.65f,194.64f,195.33f);
            float stopped=Pulse(157.4f,157.78f,161.46f,164.84f);
            Elena.React(smile:.51f*Pulse(8.15f,10.48f,17.62f,21.92f)+.79f*relish+.76f*photo+
                        .65f*Pulse(209.21f,209.76f,211.76f,214.53f),
                knit:.83f*scold,lift:.82f*dismiss+.61f*stopped+.48f*Pulse(31.12f,31.87f,33.05f,35.04f),
                press:.85f*stopped,narrow:.58f*relish+.41f*scold,
                nod:-3.8f*dismiss-2.2f*stopped,tilt:-2.7f*dismiss);

            float startled=Pulse(105.78f,106.34f,108.23f,109.11f);
            float evade=Pulse(110.74f,111.34f,113.64f,114.42f)+Pulse(121.07f,123.44f,126.12f,128.45f);
            float enough=Pulse(155.96f,157.34f,159.16f,162.54f);
            Viktor.React(smile:.54f*Pulse(6.13f,7.44f,9.23f,11.05f)+.42f*Pulse(18.9f,20.07f,23.84f,25.64f)
                          +.65f*Pulse(63.64f,64.78f,67.18f,69.53f)+.38f*photo,
                concern:.58f*evade,knit:.78f*enough+.48f*Pulse(113.88f,114.45f,116.59f,118.13f),
                lift:.89f*startled,press:.8f*evade+.44f*enough,narrow:.47f*enough,
                shut:Pulse(110.92f,111.02f,111.09f,111.3f),nod:-3.1f*startled+2.7f*evade);
        }

        void HallReactions()
        {
            // His first answer avoids her eyes. Her reply brings him back for a
            // moment, before she is called away from the hall.
            Glance(Hall,Guest.Eye+down*.25f,Line(54)-.42f,Line(55)+.18f,.43f,-3);
            Listen(Hall,Guest,55,.91f,.23f,.22f,-4);
            Glance(Hall,Guest.Eye,Line(56)+.83f,Line(57)+.22f,.81f,-5);
            Glance(Guest,Hall.Pupils+down*.29f,Line(57)-.42f,Line(57)+.64f,.52f,6);
            Glance(Guest,new Vector3(6,1.43f,.68f),Line(58)+.11f,Line(59)+.41f,.59f,3);
            Listen(Hall,Guest,60,.93f,.07f,.77f,-3);

            float check=Pulse(220.04f,220.66f,221.72f,222.92f);
            float mask=Pulse(221.98f,222.34f,222.78f,223.39f);
            float remember=Pulse(223.64f,224.36f,226.41f,227.29f);
            float question=Pulse(227.02f,227.67f,228.83f,230.45f);
            float falter=Pulse(229.73f,230.47f,231.31f,232.88f);
            float nod=Pulse(239.25f,239.58f,239.68f,240.19f);
            float embrace=Pulse(241.69f,242.66f,245.12f,246.68f);
            Guest.React(smile:.29f*check+.33f*Pulse(236.66f,237.55f,239.6f,240.88f)+.54f*embrace,
                concern:.75f*check+.56f*remember+.93f*question+.71f*falter+.56f*embrace,
                knit:.42f*Pulse(222.45f,223.07f,223.62f,224.37f),
                lift:.52f*Pulse(233.39f,233.72f,234.54f,235.6f),press:.72f*falter+.45f*question,
                narrow:.44f*embrace,shut:Pulse(242.34f,242.56f,244.37f,244.99f),
                nod:2.3f*remember+2.7f*falter,tilt:-2.7f*check);
            Hall.React(smile:.29f*mask+.24f*Pulse(244.35f,244.91f,245.43f,246.76f),
                concern:.78f*remember+.95f*question+.69f*falter+.54f*embrace,
                lift:.44f*Pulse(223.83f,224.21f,224.86f,225.71f),
                press:.56f*check+.78f*Pulse(229.44f,230.03f,232.31f,233.7f),
                narrow:.53f*falter+.36f*embrace,shut:Pulse(243.04f,243.26f,244.79f,245.28f),
                nod:2.6f*mask+4.4f*nod-2.7f*remember,tilt:1.9f*question,
                glanceX:.57f*Pulse(233.52f,233.68f,234.87f,235.13f),glanceY:-.42f*falter);
        }

        void RoomReactions()
        {
            // Let the eyes respond to voices behind the door, even when a hand
            // holds the headphones or the face and the head must stay put.
            float echo=Pulse(289.91f,290.65f,291.89f,293.64f)+Pulse(293.81f,294.33f,296.42f,298.81f);
            float call=Pulse(306.13f,306.56f,307.41f,308.92f)+Pulse(318.1f,318.38f,318.87f,319.88f);
            float tired=Pulse(308.69f,309.62f,316.53f,318.13f)+Pulse(325.85f,327.5f,337.74f,339.45f);
            float resist=Pulse(321.62f,322.71f,324.29f,325.93f)+Pulse(340.78f,343.66f,346.39f,349.32f);
            float keys=Pulse(349.38f,349.82f,350.11f,351.35f)+Pulse(351.74f,352.14f,354.7f,355.81f)
                      +Pulse(356.85f,357.21f,362.5f,365.5f);
            float plead=Pulse(375.67f,376.39f,381.83f,384.22f);
            Room.React(concern:.71f*tired+.87f*keys+.92f*plead,knit:.75f*resist+.44f*echo,
                lift:.73f*call+.76f*keys+.62f*plead,press:.65f*tired+.68f*resist,
                narrow:.67f*tired+.31f*echo+.41f*plead,
                shut:Pulse(297.74f,297.89f,298.24f,298.73f)+Pulse(329.11f,329.23f,329.69f,330.04f),
                nod:-2.8f*call-2.1f*keys,
                glanceX:.43f*echo+.57f*call+.52f*keys,glanceY:.48f*call-.56f*tired+.57f*keys);
        }
    }
}
