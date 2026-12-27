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
            var samples = new float[Rate];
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
                samples[i] = (float)(Math.Tanh(thump+texture)*Math.Min(1,t*900)*Math.Min(1,20*(1-t)));
            }
            var clip = AudioClip.Create("Rupture / "+kind, samples.Length, 1, Rate, false);
            clip.SetData(samples,0);
            return Clips[id] = clip;
        }
    }
}
