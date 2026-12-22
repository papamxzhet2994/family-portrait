using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    // Hand-keyed additive poses for the four first-wave rigs. Editor-only: the
    // legacy clips carry the results, with no Update(), runtime allocations or IK.
    internal static class FirstWavePoseAccents
    {
        // actor | states | bones | channel | normalized time:value. Rotation in
        // parent-local degrees, acting-root displacement in centimetres (never
        // gameplay root motion). Keep a held value by repeating it at another key.
        private const string Sheet = @"
Mite|Idle|JawL|ry|0:0 .14:0 .21:15 .28:1 .38:8 .52:0 1:0
Mite|Idle|JawR|ry|0:0 .33:0 .41:-10 .53:0 1:0
Mite|Idle|ActingRoot|ry|0:0 .16:0 .36:-5 .53:-5 .76:0 1:0
Mite|Chase,Reposition|ActingRoot|ry|0:0 .1:5 .28:2 .40:0 .60:-5 .78:-1 .90:0 1:0
Mite|Chase,Reposition|ActingRoot|pz|0:0 .10:-1.6 .23:2.4 .42:0 .6:-1.3 .73:2.0 .90:0 1:0
Mite|Chase,Reposition|LegL0,LegR1,LegL2|ry|0:0 .11:-11 .25:9 .39:0 .68:0 .82:4 1:0
Mite|Chase,Reposition|LegR0,LegL1,LegR2|ry|0:0 .18:0 .32:-4 .50:0 .61:11 .75:-9 .89:0 1:0
Mite|Telegraph|JawL|ry|0:0 .32:9 .79:14 1:13
Mite|Telegraph|JawR|ry|0:0 .53:0 .82:-13 1:-13
Mite|Attack|JawL|ry|0:5 .21:23 .44:-14 .60:-10 .75:9 1:0
Mite|Attack|JawR|ry|0:-5 .27:-18 .49:13 .62:9 .8:-6 1:0
Mite|Attack|ActingRoot|ry|0:0 .20:-9 .47:11 .66:5 .84:-3 1:0
Mite|Recovery|JawL|ry|0:0 .22:10 .47:-5 .76:0 1:0
Mite|Recovery|ActingRoot|pz|0:0 .27:-2.3 .63:.6 1:0

Fly|Idle|ActingRoot|px|0:0 .19:-2.2 .40:-2.6 .72:2 .87:2 1:0
Fly|Idle|Head|ry|0:0 .18:0 .30:14 .54:14 .71:-5 .85:-5 1:0
Fly|Chase,Reposition|ActingRoot|rz|0:0 .17:-9 .41:-13 .58:-2 .78:10 1:0
Fly|Chase,Reposition|ActingRoot|px|0:0 .20:-1.2 .43:-3.2 .65:.3 .83:2.1 1:0
Fly|Chase,Reposition|Tail|rz|0:0 .23:3 .44:18 .62:8 .81:-13 1:0
Fly|Chase,Reposition|Head|rz|0:0 .23:6 .42:9 .57:2 .78:-7 1:0
Fly|Chase|WingR|ry|0:0 .06:-9 .13:4 .25:0 .31:-8 .38:5 .50:0 .56:-11 .63:4 .75:0 .81:-8 .88:5 1:0
Fly|Telegraph|ActingRoot|px|0:0 .34:1.9 .67:3.2 1:3.0
Fly|Telegraph|ActingRoot|rz|0:0 .42:9 .83:16 1:14
Fly|Attack|ActingRoot|rz|0:0 .18:13 .46:-18 .68:-9 .84:6 1:0
Fly|Attack|ActingRoot|px|0:0 .20:2 .50:-4 .73:-1.8 .88:1 1:0
Fly|Attack|Tail|ry|0:0 .18:4 .40:16 .63:-19 .84:-6 1:0
Fly|Recovery|ActingRoot|py|0:0 .21:-2.1 .53:3.0 .76:1.7 1:0
Fly|Recovery|Tail|rx|0:0 .20:-12 .52:17 .80:-5 1:0

Dustling|Idle|Head|rz|0:0 .20:0 .46:-11 .67:-11 .90:0 1:0
Dustling|Idle|ArmL|ry|0:0 .31:0 .55:-12 .68:-8 .84:0 1:0
Dustling|Chase,Reposition|ActingRoot|px|0:0 .22:-2.8 .38:-3.2 .53:0 .74:2.1 .88:1.5 1:0
Dustling|Chase,Reposition|ActingRoot|ry|0:0 .24:-8 .42:-8 .57:1 .76:6 .90:3 1:0
Dustling|Chase,Reposition|ArmL|ry|0:0 .10:-18 .27:-21 .45:10 .67:6 .89:0 1:0
Dustling|Chase,Reposition|ArmR|ry|0:0 .20:7 .43:5 .59:18 .74:20 .89:-7 1:0
Dustling|Chase,Reposition|Head|rz|0:0 .14:2 .42:10 .60:5 .83:-9 1:0
Dustling|Telegraph|ArmL|ry|0:0 .31:-18 .69:-25 1:-20
Dustling|Telegraph|Head|ry|0:0 .48:0 .84:11 1:9
Dustling|Attack|ArmL|ry|0:0 .13:-28 .38:19 .56:11 .80:2 1:0
Dustling|Attack|ArmR|ry|0:0 .23:4 .37:16 .59:-24 .76:-16 1:0
Dustling|Attack|ActingRoot|px|0:0 .19:-2.7 .43:2.3 .69:3.1 .86:.4 1:0
Dustling|Recovery|Head|rz|0:0 .24:12 .48:7 .70:-5 .89:0 1:0
Dustling|Recovery|ArmR|ry|0:0 .25:-14 .58:6 .82:3 1:0

WindUp|Idle|Key|rx|0:0 .16:0 .22:27 .39:27 .48:6 .55:10 .70:0 1:0
WindUp|Idle|Head|ry|0:0 .30:0 .39:-8 .65:-8 .77:0 1:0
WindUp|Chase,Reposition|ActingRoot|ry|0:0 .12:-6 .27:-6 .37:0 .60:6 .76:6 .89:0 1:0
WindUp|Chase,Reposition|ArmL|rx|0:0 .11:-21 .27:-21 .38:5 .58:17 .74:17 .87:-2 1:0
WindUp|Chase,Reposition|ArmR|rx|0:0 .14:19 .28:19 .40:-4 .61:-17 .74:-17 .89:2 1:0
WindUp|Chase,Reposition|Key|rx|0:0 .15:25 .29:25 .39:-4 .55:14 .69:14 .84:-5 1:0
WindUp|Telegraph|Key|rx|0:0 .20:-18 .37:-18 .54:-43 .67:-43 .86:-63 1:-63
WindUp|Telegraph|ArmL|rz|0:0 .33:-5 .56:-19 .72:-19 1:-21
WindUp|Attack|Key|rx|0:0 .13:30 .23:30 .33:-10 .48:21 .58:21 .73:-8 .84:7 1:0
WindUp|Attack|ArmL|rz|0:0 .14:-19 .41:-26 .68:-12 .86:-15 1:0
WindUp|Attack|ArmR|rz|0:0 .17:8 .35:18 .63:13 .81:6 1:0
WindUp|Attack|ActingRoot|pz|0:0 .15:-1.6 .36:2.2 .50:1.5 .68:2.4 .86:-.8 1:0
WindUp|Recovery|Key|rx|0:0 .16:34 .27:34 .41:-15 .60:8 .77:-3 1:0
WindUp|Recovery|Head|rx|0:0 .12:-4 .29:15 .53:-7 .74:3 1:0
";
        internal sealed class Track
        {
            internal string Channel;
            internal Vector2[] Keys;
            internal float At(float t)
            {
                for (int i=1;i<Keys.Length;i++)
                {
                    if (t>Keys[i].x) continue;
                    float a=Keys[i-1].x, b=Keys[i].x;
                    return Mathf.SmoothStep(Keys[i-1].y, Keys[i].y, (t-a)/(b-a));
                }
                return Keys[Keys.Length-1].y;
            }
        }

        // A table lookup occurs when authoring a clip, never on a gameplay frame.
        private static readonly Dictionary<string,List<Track>> Profiles = Parse();
        private static Dictionary<string,List<Track>> Parse()
        {
            var result=new Dictionary<string,List<Track>>(StringComparer.Ordinal);
            foreach (var line in Sheet.Trim().Split('\n'))
            {
                var row=line.Trim();
                if (row.Length==0) continue;
                var c=row.Split('|');
                var samples=c[4].Split(' ');
                var keys=new Vector2[samples.Length];
                for(int i=0;i<keys.Length;i++)
                {
                    var pair=samples[i].Split(':');
                    keys[i]=new Vector2(float.Parse(pair[0],CultureInfo.InvariantCulture),float.Parse(pair[1],CultureInfo.InvariantCulture));
                }
                foreach (var state in c[1].Split(','))
                foreach (var part in c[2].Split(','))
                {
                    var key=c[0]+"/"+state+"/"+part;
                    if(!result.TryGetValue(key,out var tracks)) result.Add(key,tracks=new List<Track>());
                    tracks.Add(new Track{ Channel=c[3], Keys=keys });
                }
            }
            return result;
        }

        // All four imported first-wave rigs use upright, parallel +Y edit bones.
        // Add to their local poses, not to the CharacterController or facing logic.
        internal static List<Track> For(string actor, string state, string bone)
            => Profiles.TryGetValue(actor+"/"+state+"/"+bone, out var tracks) ? tracks : null;

        internal static void Apply(List<Track> tracks, float t, ref Quaternion pose, ref Vector3 offset)
        {
            var rotation=Vector3.zero;
            foreach (var k in tracks)
            {
                float v=k.At(t);
                switch (k.Channel)
                {
                    case "rx": rotation.x=v; break;
                    case "ry": rotation.y=v; break;
                    case "rz": rotation.z=v; break;
                    case "px": offset.x+=.01f*v; break;
                    case "py": offset.y+=.01f*v; break;
                    case "pz": offset.z+=.01f*v; break;
                }
            }
            pose=Quaternion.Euler(rotation)*pose;
        }
    }
}
