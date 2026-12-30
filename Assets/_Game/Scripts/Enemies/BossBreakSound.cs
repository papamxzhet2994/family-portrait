using System;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    // Short, locally synthesized foley through the game's spatial SFX bus.
    internal static class BossBreakSound
    {
        private const int Rate = 24000;
        private static readonly AudioClip[] Clips = new AudioClip[5];

        internal static AudioClip Get(Breakup kind)
        {
            int id = (int)kind;
            if (Clips[id]) return Clips[id];
            // Only the three new CHILDHOOD II bosses use these breakup kinds.
            // Plush/Receiver retain the old first-floor and legacy arena sounds.
            string recorded = kind switch
            {
                Breakup.Puppet => "PuppetMaster-Breakup",
                Breakup.Mirror => "OtherMe-Breakup",
                Breakup.Guest => "Uninvited-Breakup",
                _ => null
            };
            if (recorded != null)
            {
                var asset = Resources.Load<AudioClip>("ChildhoodIIBossFoley/" + recorded);
                if (asset) return Clips[id] = asset;
            }
            var samples = new float[kind is Breakup.Guest or Breakup.Plush or Breakup.Receiver or Breakup.Puppet ? Rate*6/5 : Rate];
            uint seed = 0x7f31u + (uint)id;
            double low = 0, mid = 0, phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                double t = i/(double)Rate;
                seed ^= seed << 13;
                seed ^= seed >> 17;
                seed ^= seed << 5;
                double n = seed/(double)uint.MaxValue*2-1;
                low += .027*(n-low);
                mid += .31*(n-mid);
                phase += 2*Math.PI*(41+107*Math.Exp(-26*t))/Rate;
                double thump = (.54*Math.Sin(phase)+1.55*low)*Math.Exp(-8.1*t);
                double texture = kind switch
                {
                    Breakup.Plush => (mid-low)*(.81+.46*Math.Cos(225*t))*Math.Exp(-5*t),
                    Breakup.Receiver => ((n-mid)*.42+.24*Math.Sin(12330*t+26*Math.Sin(76*t)))*Math.Exp(-5*t),
                    Breakup.Mirror => (.29*Math.Sin(17830*t)+.18*Math.Sin(22350*t)+.36*(n-mid))*Math.Exp(-4*t),
                    Breakup.Puppet => (.58*mid+.41*Math.Sin(2490*t)) * Math.Exp(-7*t),
                    _ => (2.9*low+.61*mid+.21*Math.Sin(phase*1.65))*Math.Exp(-5.6*t)
                };
                for (int j=0; j<5; j++)
                {
                    double a = t - .11 - .056*j - .014*j*j;
                    if (a<0) break;
                    double pitch = kind switch
                    {
                        Breakup.Puppet => 630, Breakup.Mirror => 3460, Breakup.Receiver => 2080,
                        Breakup.Plush => 940, _ => 175
                    };
                    texture += (.19*Math.Sin(2*Math.PI*pitch*(1+.29*(j%3))*a) + .4*mid) *
                        Math.Exp(-a*(kind==Breakup.Mirror ? 22 : 61)-.29*j);
                }
                if (kind is Breakup.Guest or Breakup.Plush)
                {
                    // The seven-tenths landing coincides with the flying prop,
                    // followed by a much smaller contact on its first rebound.
                    double first=kind==Breakup.Guest ? 1138 : 563;
                    double ring=kind==Breakup.Guest ? 14 : 42;
                    for (int j=0;j<2;j++)
                    {
                        double a=t-.69-j*(kind==Breakup.Guest ? .31 : .32);
                        if (a<=0) break;
                        double p=2*Math.PI*first*a;
                        texture+=(.29*Math.Sin(p)+.15*Math.Sin(2.71*p)+.55*(mid-low))*
                            Math.Exp(-a*ring)*Math.Min(1,a*2000)*(j==0 ? 1 : .38);
                    }
                }
                if (kind==Breakup.Puppet)
                {
                    // Enamel strikes the boards, then the loose axle ticks to a stop.
                    double tap = t-.73;
                    if (tap>0)
                        texture += (.27*Math.Sin(7430*tap)+.15*Math.Sin(12330*tap)+.74*mid)*
                            Math.Exp(-tap*21)*Math.Min(1,tap*1200);
                    for (int j=0;j<5;j++)
                    {
                        double tick = t-.52-.072*j-.017*j*j;
                        if (tick<0) break;
                        texture += (.19*Math.Sin(4670*tick)+.28*(n-mid))*Math.Exp(-92*tick-.25*j);
                    }
                }
                if (kind==Breakup.Receiver)
                {
                    // The valve rings on its first contact. The heavier plug
                    // follows, with a much quieter knock when it settles.
                    double glass=t-.56;
                    if (glass>0)
                    {
                        double tap=2*Math.PI*1383*glass;
                        texture+=(.21*Math.Sin(tap)+.12*Math.Sin(tap*2.39)+.32*(n-mid))*
                            Math.Exp(-glass*21)*Math.Min(1,glass*1800);
                    }
                    for (int j=0;j<2;j++)
                    {
                        double hit=t-.69-.28*j;
                        if (hit<=0) break;
                        texture+=(.32*Math.Sin(2*Math.PI*324*hit)+.82*(mid-low)+.14*Math.Sin(14026*hit))*
                            Math.Exp(-hit*45)*Math.Min(1,hit*1600)*(j==0 ? 1 : .39);
                    }
                }
                double remaining=(samples.Length-i)/(double)Rate;
                samples[i] = (float)(Math.Tanh(thump+texture)*Math.Min(1,t*900)*Math.Min(1,20*remaining));
            }
            var clip = AudioClip.Create("Rupture / "+kind, samples.Length, 1, Rate, false);
            clip.SetData(samples,0);
            return Clips[id] = clip;
        }
    }
}
