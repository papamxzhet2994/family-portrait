using System;
using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    // All tracks share the film clock. Occasional sounds use their own sources so a
    // leftward key rattle can't change the pan or playback rate of an earlier footstep.
    internal sealed class AlbumApartmentSound
    {
        readonly IntroAlbumFilm.SoundBank bank;
        readonly AudioSource air,outside,room,wall,tension,shoe;
        readonly AudioLowPassFilter throughDoor;
        float voiceDuck;
        readonly AudioSource[] spots=new AudioSource[10];
        int next,output;
        float previous=-1;
        string lastDraft;
        float lastTap=-1, lastShoe=-1;

        internal AlbumApartmentSound(IntroAlbumFilm.SoundBank bank,Func<string,bool,string,AudioSource> make)
        {
            this.bank=bank;
            AudioSource Layer(string name,float pan)
            {
                var a=make(name,true,"Ambience");
                a.clip=bank.Get(name);
                a.panStereo=pan;
                return a;
            }
            air=Layer("apartment",0f);
            var roomToneFilter=air.gameObject.AddComponent<AudioLowPassFilter>();
            roomToneFilter.cutoffFrequency=1300f;
            roomToneFilter.lowpassResonanceQ=1f;
            outside=make("window",false,"Ambience");
            shoe=make("parquet",false,"SFX");
            throughDoor=shoe.gameObject.AddComponent<AudioLowPassFilter>();
            throughDoor.lowpassResonanceQ=1;
            throughDoor.enabled=false;
            room=Layer("room",.08f);
            wall=Layer("wall",-.39f);
            tension=Layer("pressure",0);
            for(int i=0;i<spots.Length;i++)spots[i]=make("Detail "+i,false,"SFX");
        }

        static readonly (float time,string sound,float volume,float pan,float pitch)[] Cues=
        {
            (.1f,"street",.35f,-.35f,.97f),(1.2f,"ceramics",.55f,-.28f,1),
            (3.99f,"water",.35f,.46f,.98f),(7.22f,"cup",.57f,.36f,.84f),
            (9.67f,"cloth",.29f,-.26f,.94f),(12.48f,"tap",.18f,-.23f,1),
            (17.85f,"cloth",.47f,-.31f,1.08f),
            (22.17f,"ceramics",.42f,-.17f,1.08f),
            (25.81f,"cup",.36f,-.24f,1.31f),
            (27.19f,"cup",.47f,.34f,.93f),(28.04f,"cup",.22f,.13f,1.04f),
            (29.12f,"street",.37f,-.4f,1.13f),(30.23f,"cup",.33f,-.36f,1.08f),
            (30.68f,"cup",.37f,-.14f,.96f),(33.57f,"ceramics",.33f,.2f,.74f),
            (38.33f,"chair",.38f,.16f,.92f),(39.51f,"step2",.22f,.13f,.91f),
            (40.24f,"step3",.26f,.18f,.98f),(41.53f,"palm",.25f,.19f,.89f),
            (42.12f,"page",.18f,.22f,.65f),(43.32f,"step",.22f,.18f,1.05f),
            (44.24f,"step2",.23f,.16f,.94f),(45.56f,"chair",.21f,.09f,.84f),
            (46.11f,"palm",.38f,.075f,.81f),(46.74f,"page",.3f,.11f,.86f),
            (48.19f,"palm",.25f,.13f,.72f),(51.21f,"cloth",.32f,-.25f,.88f),
            (56.61f,"page",.48f,.08f,.75f),(62.41f,"ceramics",.41f,.16f,1.06f),
            (66.7f,"street",.25f,-.36f,.84f),(72.46f,"inhale",.42f,-.26f,1.13f),
            (78.6f,"creak",.19f,-.24f,.94f),(85.67f,"inhale",.48f,.11f,.92f),
            (92.71f,"inhale",.56f,-.11f,1.22f),(97.57f,"cloth",.51f,-.34f,.8f),
            (98.4f,"creak",.28f,.22f,1.14f),
            (98.61f,"step",.56f,-.15f,.94f),(AlbumStory.FootStops,"step2",.74f,-.05f,.90f),
            (AlbumStory.FootLeaves,"step3",.41f,-.10f,.92f),
            (102.95f,"inhale",.57f,-.12f,1.18f),(103.11f,"step2",.25f,-.13f,.91f),
            (108.44f,"cloth",.32f,.38f,.9f),
            (118.29f,"street",.22f,-.32f,.99f),
            (127.2f,"inhale",.46f,-.21f,.95f),(135.97f,"cloth",.51f,-.17f,1.06f),
            (143.62f,"chair",.26f,-.33f,.76f),(151.89f,"page",.54f,.22f,.7f),
            (153.39f,"palm",.39f,.14f,.68f),(161.5f,"ceramics",.27f,.29f,.92f),
            (165.81f,"street",.34f,-.34f,.92f),(174.37f,"step3",.32f,.15f,.97f),
            (176.57f,"chair",.47f,-.31f,1.05f),(179.1f,"step2",.27f,.10f,.98f),(182.77f,"cloth",.34f,-.26f,.95f),
            (186.32f,"step3",.51f,.31f,.85f),(189.36f,"step2",.42f,-.13f,.94f),
            (194.49f,"cloth",.42f,-.06f,1.15f),(198.16f,"step",.34f,-.32f,.92f),
            (203.04f,"inhale",.52f,-.13f,1),
            (210.59f,"cloth",.42f,.16f,.92f),(214.3f,"creak",.22f,.31f,.93f),
            (217.84f,"step",.31f,-.17f,.98f),(218.25f,"cloth",.42f,-.4f,.78f),
            (218.7f,"step2",.32f,-.10f,1.01f),(219.54f,"step3",.29f,-.04f,.94f),
            (225.14f,"cloth",.37f,-.22f,.89f),
            (228.71f,"inhale",.45f,.13f,.94f),(230.68f,"street",.41f,.33f,.84f),
            // The heel transients in Step1–3 are 26–33 ms into the clips.
            // Keep the pivot quiet under the voices. Let the last steps recede.
            (234.43f,"step3",.16f,-.21f,.94f),(236.85f,"step",.17f,-.19f,1.02f),
            (241.75f,"step2",.27f,-.25f,1),(242.45f,"step3",.15f,-.21f,.96f),
            (243.55f,"inhale",.41f,.12f,1.14f),(245.92f,"cloth",.49f,-.14f,.86f),
            (245.93f,"step2",.18f,-.17f,.93f),(246.58f,"step3",.26f,-.22f,1),
            (247.39f,"step",.36f,-.33f,.95f),(248.07f,"step2",.28f,-.45f,1.02f),
            (248.74f,"step3",.19f,-.52f,.96f),
            (249.32f,"step2",.36f,.08f,.96f),(249.86f,"step3",.24f,.13f,.93f),
            (251.36f,"creak",.28f,.2f,1.26f),(254.69f,"palm",.11f,.25f,.69f),
            (256.96f,"palm",.12f,-.19f,.8f),(258.62f,"inhale",.55f,-.12f,1.17f),
            (262.3f,"step",.44f,.14f,1),(262.94f,"step2",.37f,-.13f,.98f),
            (264.42f,"creak",.39f,-.21f,.91f),(265.42f,"street",.39f,.45f,.95f),
            (269.34f,"cloth",.35f,.06f,1),(275.12f,"inhale",.43f,-.12f,.88f),
            (AlbumStory.Send,"tap",.26f,.15f,1.09f),(283.85f,"cloth",.36f,-.23f,.84f),
            (295.61f,"headphones",.25f,.34f,1.08f),(302.37f,"inhale",.6f,0,.92f),
            (304.68f,"palm",.49f,.31f,.7f),(305.03f,"palm",.63f,.31f,.75f),
            (309.84f,"creak",.22f,-.32f,.86f),(315.6f,"street",.31f,-.28f,.9f),
            (326.15f,"cloth",.42f,-.14f,.97f),(330.86f,"inhale",.47f,-.19f,.96f),
            (334.03f,"creak",.21f,-.21f,.9f),(342.72f,"cloth",.44f,-.18f,.89f),
            (351.59f,"step2",.23f,.39f,.88f),(358.42f,"inhale",.47f,-.14f,1),
            (361.58f,"step",.63f,-.22f,.94f),(361.84f,"creak",.35f,-.21f,.88f),
            (362.42f,"step2",.68f,-.17f,.97f),(363.18f,"step3",.73f,-.12f,.98f),
            (363.98f,"step2",.75f,-.08f,.94f),(364.13f,"cloth",.58f,-.26f,.81f),
            (AlbumStory.FirstKnock,"knock",.64f,.08f,1),(AlbumStory.SecondKnock,"knock",.72f,-.12f,1.11f),
            (AlbumStory.LastKnock,"knock",.78f,.11f,.92f),
            (382.46f,"cloth",.52f,0,1.07f),
            (384.21f,"inhale",.76f,0,1.45f),
            (AlbumStory.CorridorReveal+.48f,"creak",.18f,-.3f,.78f),
            (388.24f,"cloth",.29f,-.23f,.84f),(391.44f,"inhale",.31f,-.20f,.94f),
            (396.58f,"inhale",.25f,-.06f,.84f),(399.37f,"cloth",.29f,-.21f,.93f),
            (400.16f,"step2",.33f,-.16f,.92f),(401.06f,"step3",.16f,-.21f,.87f)
        };

        static void Set(AudioSource a,float gain)
        {
            a.volume=gain;
            if(gain<.0001f) { if(a.isPlaying)a.Stop(); }
            else if(!a.isPlaying && a.clip)a.Play();
        }

        void Play(string label,float volume,float pan,float pitch,float at)
        {
            bool foot=label is "step" or "step2" or "step3";
            if(foot)
            {
                if(lastShoe>=0f && at-lastShoe<.155f)return;
                lastShoe=at;
                bool memory=at>=AlbumStory.Memory && at<AlbumStory.Return;
                bool approaching=at>=361f && at<AlbumStory.KnockbackMemory;
                throughDoor.enabled=memory || approaching;
                if(throughDoor.enabled)
                {
                    float near=memory ? 1-Mathf.InverseLerp(AlbumStory.FootLeaves,103.11f,at)
                        : Mathf.InverseLerp(361.58f,363.98f,at);
                    throughDoor.cutoffFrequency=Mathf.Lerp(930f,2450f,near);
                }
            }
            var a=foot ? shoe : label=="street" ? outside : spots[output++%spots.Length];
            a.clip=bank.Get(label);
            a.pitch=pitch;
            a.volume=label is "street" or "cloth" ? volume*.56f : volume;
            a.panStereo=pan;
            if(a.clip)a.Play();
        }

        internal void Mix(float t,string draft,float speech)
        {
            float Fade(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            float Window(float a,float b,float c,float d)=>Fade(a,b)-Fade(c,d);
            float memory=Window(90.17f,91.85f,103.11f,104.89f)+Window(247.45f,249,259.96f,261.34f);
            float hall=Window(215.12f,216.98f,247.5f,249.29f);
            float bedroom=Window(259.7f,261.22f,385.74f,386.45f);
            float isolation=Window(283.95f,285.2f,300,301.48f);
            // Bridge picture cuts with the same running room tone, not a fresh loop.
            // Let the headphones and the post-mirror pause narrow the room, not mute it.
            float afterMirror=Fade(385.79f,385.91f)*(1-Fade(387.33f,389.41f));
            float roomGain=(.27f+.044f*hall-.035f*bedroom)*(1-.53f*isolation)
                *(1-.69f*afterMirror)*(1-.47f*Fade(403.25f,405.44f));
            float targetDuck=Mathf.Clamp01(speech*2.35f);
            voiceDuck=Mathf.MoveTowards(voiceDuck,targetDuck,Time.unscaledDeltaTime*
                (targetDuck>voiceDuck ? 7f : 2.8f));
            Set(air,roomGain*(1-.50f*voiceDuck));
            if(t>=386.45f && previous<386.45f)SilenceDetails();
            // The final memories briefly narrow the apartment to the door.
            // Keep the pressure bed continuous so the cut back doesn't sound like a restart.
            float recall=Window(AlbumStory.KnockbackMemory-.09f,AlbumStory.KnockbackMemory+.14f,
                    AlbumStory.KnockbackReturn-.1f,AlbumStory.KnockbackReturn+.15f)
                +Window(370.32f,370.57f,372.23f,372.48f);
            float bedroomDetail=bedroom*(1-.79f*recall);
            Set(room,(.36f*memory+.33f*hall+.39f*bedroomDetail)*(1-.91f*isolation));
            Set(wall,.32f*memory+.42f*hall+.24f*recall+.19f*bedroomDetail*(1-isolation)*(1-Fade(311,316)));
            float pressure=.21f*Window(61,89,101,109)+.15f*Window(116,139,157,169)
                +.18f*Window(243,252,268,277)+.23f*Window(297,314,343,358)+.34f*Window(361,382,385.47f,386.22f);
            Set(tension,pressure);
            if(t<previous)ResetCues();
            while(next<Cues.Length && Cues[next].time<=t)
            {
                var cue=Cues[next++];
                if(t-cue.time<.14f)Play(cue.sound,cue.volume,cue.pan,cue.pitch,cue.time);
            }
            if(t>=271 && t<282.5f && draft!=lastDraft && !string.IsNullOrEmpty(draft)
                && t-lastTap>.097f+.023f*(draft.Length%4))
            {
                Play("tap",.040f,.13f,.77f+.055f*(draft.Length%6),t);
                lastTap=t;
            }
            lastDraft=draft;
            previous=t;
        }

        internal void Silence()
        {
            air.Stop();
            voiceDuck=0f;
            SilenceDetails();
            ResetCues();
        }

        void ResetCues()
        {
            next=0;
            previous=lastTap=lastShoe=-1;
            lastDraft=null;
        }

        void SilenceDetails()
        {
            outside.Stop();shoe.Stop();room.Stop();wall.Stop();tension.Stop();
            foreach(var a in spots)a.Stop();
        }
    }
}
