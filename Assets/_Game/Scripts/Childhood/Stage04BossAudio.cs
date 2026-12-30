using System;
using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    // Short, spatial recorded Foley for the three second-floor bosses.
    // The older synthesized cues remain only as a missing-asset compatibility fallback.
    // These are played through the existing SFX mixer and never touch music.
    internal static class Stage04BossAudio
    {
        private const int Hz = 24000, BossCount = 3, CueCount = 6, Variations = 7;
        private static readonly AudioClip[,,] Cache = new AudioClip[BossCount, CueCount, Variations];
        private static readonly string[] Names = { "Puppet Master", "Other Me", "Uninvited" };
        private static readonly string[] Labels = { "entrance", "tell", "release", "phase crack", "hurt", "defeat" };
        private static readonly string[] ResourceNames = { "PuppetMaster", "OtherMe", "Uninvited" };
        private static readonly string[] ResourceEvents = { "Entrance", "Tell", "Release", "Phase", "Hurt", "Defeat" };
        private const string FoleyRoot = "ChildhoodIIBossFoley/";
        private static readonly float[] Length = { .79f, .43f, .38f, .70f, .135f, .91f };
        private static readonly float[] Volume = { .64f, .77f, .83f, .71f, .37f, .73f };
        private static readonly double[] HurtAt = { -10d, -10d, -10d };
        private static readonly float[] Peak = { .64f, .74f, .77f, .68f, .50f, .72f };
        private static readonly double[] Ratios = { 1, .84, 1.17, .72, 1.38, .95, 1.12 };

        internal static void Play(int boss, int cue, int attack, Vector3 position)
        {
            var audio = Stage02Audio.Active;
            if (audio == null || (uint)boss >= BossCount || (uint)cue >= CueCount)
                return;
            if (cue == 4)
            {
                double now = AudioSettings.dspTime;
                if (now >= HurtAt[boss] && now - HurtAt[boss] < .11d)
                    return; // Multishot should not drown out an attack warning.
                HurtAt[boss] = now;
            }
            AudioClip clip = ResolveClip(boss, cue, attack);
            if (clip) audio.PlayEnemyCue(clip, position + Vector3.up * .32f, Volume[cue], .987f, 1.013f);
        }

        // Load only the current boss's actual resources before its introductory cue.
        // Puppet Master still uses the separate, already approved PuppetFoley attack bank.
        internal static void Prepare(int boss)
        {
            if ((uint)boss >= BossCount) return;
            for (int cue = 0; cue < CueCount; cue++)
            {
                if (cue is 1 or 2)
                {
                    int count = boss == 0 ? 0 : boss == 1 ? 6 : 7;
                    for (int color = 0; color < count; color++) LoadRecorded(boss, cue, color);
                }
                else LoadRecorded(boss, cue, 0);
            }
        }

        private static AudioClip LoadRecorded(int boss, int cue, int color)
        {
            if (Cache[boss, cue, color]) return Cache[boss, cue, color];
            if (boss == 0 && (cue is 1 or 2)) return null;
            string suffix = cue is 1 or 2 ? "-" + color : "";
            var clip = Resources.Load<AudioClip>(FoleyRoot + ResourceNames[boss] + "-" + ResourceEvents[cue] + suffix);
            if (clip) Cache[boss, cue, color] = clip;
            return clip;
        }

        internal static AudioClip ResolveClip(int boss, int cue, int attack)
        {
            if ((uint)boss >= BossCount || (uint)cue >= CueCount) return null;
            int color = cue is 1 or 2 ? Math.Max(0, attack) % Variations : 0;
            AudioClip clip = LoadRecorded(boss, cue, color);
            if (clip) return clip;
            // Keep old save/custom-build compatibility if an asset is genuinely missing.
            float[] pcm = Synthesize(boss, cue, color);
            clip = AudioClip.Create($"{Names[boss]} · {Labels[cue]} {color + 1}", pcm.Length, 1, Hz, false);
            if (!clip.SetData(pcm, 0))
            {
                UnityEngine.Object.Destroy(clip);
                return null;
            }
            return Cache[boss, cue, color] = clip;
        }

        internal static float[] Synthesize(int boss, int cue, int color)
        {
            float[] output = new float[(int)(Hz * Length[cue] + .5f)];
            uint state = unchecked((uint)(0x51BD + boss * 0xFE12 + cue * 0xC54F + color * 0x3D41));
            double low = 0, slow = 0, previous = 0, peak = .001;
            double key = Ratios[color], length = (output.Length - 1.0) / Hz;
            for (int i = 0; i < output.Length; i++)
            {
                double t = i / (double)Hz;
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                double n = (state >> 8) * (1.0 / 8388608.0) - 1.0;
                low += .105 * (n - low);
                slow += .013 * (n - slow);
                double hiss = n - low, grain = low - slow;
                double raw = boss switch
                {
                    0 => Puppet(cue, color, t, key, grain, hiss),
                    1 => Other(cue, color, t, key, grain, hiss),
                    _ => Uninvited(cue, color, t, key, grain, slow)
                };
                // Soften edge clicks and retain transients without delaying the short warning.
                double window = Smooth(t / .009) * Smooth((length - t) / .046);
                double y = (raw - previous) * .28 + raw * .72;
                previous = raw * .82 + previous * .18;
                output[i] = (float)(y * window);
                peak = Math.Max(peak, Math.Abs(output[i]));
            }

            for (int i = 0; i < output.Length; i++)
                output[i] *= (float)(Peak[cue] / peak);
            return output;
        }

        private static double Puppet(int cue, int color, double t, double key, double grain, double hiss)
        {
            // Bow scrape, timber knocks and sharply cut tensioned threads.
            return cue switch
            {
                0 => Wood(t, 167, grain) + Wood(t - .162, 228, grain) * .59 +
                    String(t - .235, 169, -.17, grain) * .46,
                1 when color == 5 => String(t, 136, .52, grain) + Wood(t-.14, 319, grain)*.65 +
                    Wood(t-.28, 248, grain)*.56,
                1 when color == 6 => Wood(t, 154, grain) + Wood(t-.071, 197, grain)*.8 +
                    String(t-.118, 204, .58, grain)*.78,
                1 => String(t, (182 + color * 23) * key, .39, grain) * .84 +
                    Wood(t - (.101 + .009 * color), 290 * key, grain) * .44 +
                    (color % 2 == 0 ? Wood(t - .216, 259 * key, grain) * .32 : 0),
                2 => Wood(t, 126 * key, grain) * .96 + Snap(t, 860 * key, hiss) * .64 +
                    Wood(t - (.073 + .009 * color), 147 * key, grain) * (color % 2 == 0 ? .43 : .65),
                3 => Snap(t, 1180, hiss) + Snap(t - .11, 930, hiss) * .67 +
                    String(t - .081, 206, -.38, grain) * .55 + Wood(t - .43, 95, grain) * .66,
                4 => Wood(t, 216, grain) * .74 + Snap(t, 710, hiss) * .26,
                _ => Snap(t, 981, hiss) * .77 + String(t, 195, -.58, grain) * .44 +
                    Wood(t - .144, 164, grain) * .64 + Wood(t - .329, 112, grain) * .62 +
                    Wood(t - .47, 88, grain) * .60 + Snap(t - .25, 1170, hiss)*.47 +
                    Snap(t - .512, 848, hiss)*.58 + Snap(t - .742, 638, hiss)*.68
            };
        }

        private static double Other(int cue, int color, double t, double key, double grain, double hiss)
        {
            // Glass with alternating close pitches; no sampled voice or musical backing.
            return cue switch
            {
                0 => Glass(t, 352, -.18, hiss) * .67 + Glass(t - .197, 445, .13, hiss) * .73,
                1 => Glass(t, 690 * key, -.19, hiss) * .93 + Glass(t - (.117 + .017 * color),
                    720 / key, .17, hiss) * .44 + String(t, 242 * key, .21, grain) * .28,
                2 => Glass(t, 542 * key, -.53, hiss) * .65 + Snap(t, 1622 * key, hiss) * .75 +
                    Snap(t - (.055 + .016 * color), 930 / key, hiss) * .42,
                3 => Snap(t, 1930, hiss) * .70 + Glass(t, 453, -.47, hiss) * .70 +
                    Glass(t - .16, 563, .33, hiss) * .48 + Snap(t - .36, 1400, hiss) * .51,
                4 => Glass(t, 592, -.35, hiss) * .72 + Snap(t, 1095, hiss) * .23,
                _ => Snap(t, 1295, hiss) + Glass(t, 428, -.61, hiss) * .82 +
                    Snap(t - .17, 1792, hiss) * .69 + Glass(t - .27, 855, -.24, hiss) * .27 +
                    Glass(t - .36, 233, -.43, hiss) * .41
            };
        }

        private static double Uninvited(int cue, int color, double t, double key, double grain, double slow)
        {
            if (color==Stage04BossEncounter.DoorChain)
            {
                double rattle=0;
                for (int j=0;j<5;j++)
                {
                    double time=t-.052*j;
                    rattle+=Glass(time,736+119*j,.19,grain)*.27+Snap(time,327+j*87,grain)*.41;
                }
                return rattle+(cue==1 ? Scrape(t,134,grain,slow)*.56 : Thud(t,73,grain));
            }
            // Upholstery, a sticky latch and slow footsteps; the release has an audible low-mid edge.
            return cue switch
            {
                0 => Thud(t, 69, grain) + Thud(t - .214, 81, grain) * .65 +
                    Scrape(t - .19, 84, grain, slow) * .42,
                1 => Scrape(t, (97 + color * 14) * key, grain, slow) * .65 +
                    Wood(t, 337 * key, grain) * .42 + Thud(t - (.143 + .014 * color), 129 * key, grain) * .45,
                2 => Thud(t, 103 * key, grain) + Wood(t, 208 / key, grain) * .30 +
                    Thud(t - (.083 + .014 * color), 78 * key, grain) * .35,
                3 => Thud(t, 76, grain) + Scrape(t - .07, 77, grain, slow) * .72 +
                    Wood(t - .27, 225, grain) * .61 + Thud(t - .37, 61, grain) * .56,
                4 => Thud(t, 126, grain) * .94 + Wood(t, 223, grain) * .22,
                _ => Thud(t, 87, grain) + Scrape(t - .085, 84, grain, slow) * .61 +
                    Thud(t - .257, 65, grain) * .68 + Scrape(t - .44, 58, grain, slow) * .35
            };
        }

        private static double String(double t, double f, double sweep, double n)
        {
            if (t < 0) return 0;
            double rise = 1 - Math.Exp(-t * 99);
            double bend = f * t * (1 + t * sweep);
            return rise * Math.Exp(-t * 4.9) * (Osc(bend) * .53 +
                Osc(2.01 * bend + n * .26) * .21 + Osc(4.09 * bend + n * .35) * .14 + n * .38);
        }

        private static double Wood(double t, double f, double n)
        {
            if (t < 0) return 0;
            double bend = f * (t + .009 * (1 - Math.Exp(-t * 54)));
            return (Osc(bend) * .65 + Osc(2.73 * bend) * .20 + n * .46) * Math.Exp(-t * 20);
        }

        private static double Snap(double t, double f, double n)
        {
            if (t < 0) return 0;
            double bend = f * (t + .016 * (1 - Math.Exp(-t * 78)));
            return (n * .58 + Osc(bend) * .26 + Osc(1.37 * bend) * .16) * Math.Exp(-t * 33);
        }

        private static double Glass(double t, double f, double sweep, double n)
        {
            if (t < 0) return 0;
            double bend = f * t * (1 + t * sweep);
            return (Osc(bend) * .48 + Osc(1.409 * bend) * .19 + Osc(2.81 * bend) * .11) *
                (1 - Math.Exp(-t * 180)) * Math.Exp(-t * 8.4) + n * .16 * Math.Exp(-t * 29);
        }

        private static double Thud(double t, double f, double n)
        {
            if (t < 0) return 0;
            double bend = f * (t + .027 * (1 - Math.Exp(-t * 32)));
            return (Osc(bend) * .69 + Osc(2.37 * bend) * .19 + n * .36) * Math.Exp(-t * 18);
        }

        private static double Scrape(double t, double f, double n, double slow)
        {
            if (t < 0) return 0;
            return (Osc(f * t * (1 + .21 * t) + slow * .44) * .32 + n * .56 + slow * .34) *
                (1 - Math.Exp(-t * 58)) * Math.Exp(-t * 5.2);
        }

        private static double Osc(double cycles) => Math.Sin(6.283185307179586 * cycles);

        private static double Smooth(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }
    }
}
