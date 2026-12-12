using System;

namespace FamilyPortrait.Cinematics
{
    /// <summary>Maps the accepted movement, prop and lighting cues to the dialogue-led cut.</summary>
    public static class IntroStoryTime
    {
        public const double OriginalDuration = 100.20;
        public const double Duration = 147.94;
        public const double Shutter = 76.00;
        public const double Scream = 136.92;
        public const double Break = 137.55;
        private static readonly (double old, double cut)[] marks =
        {
            (0,0), (8.58,8.4), (14.02,12.65), (19.4,20.55), (22.1,24.1),
            (24.0,45.4), (24.6,48.14), (27.68,50.78), (32.8,54.05), (36.9,58.48),
            (38.45,60.03), (41.92,65.6), (46.22,Shutter), (48.52,78.9),
            (49.37,79.35), (52.64,82.4), (57.96,87.72), (63.43,93.19), (69.254,98.65),
            (73.45,106.15), (79.922,111.22), (82.62,116.33), (85.479,121.28),
            (87.434,129.2), (89.18,Scream), (100.20,Duration)
        };

        public static double ToCut(double time) => Map(time,false);
        public static double ToOriginal(double time) => Map(time,true);
        public static double Speed(double time, bool incoming)
        {
            int i = Segment(time, false, incoming);
            return (marks[i+1].cut - marks[i].cut)/(marks[i+1].old - marks[i].old);
        }

        public static System.Collections.Generic.IEnumerable<double> Seams()
        {
            for (int i=1;i<marks.Length-1;i++) yield return marks[i].old;
        }

        private static int Segment(double time, bool inverse, bool incoming)
        {
            for (int i=0;i<marks.Length-2;i++)
            {
                double next = inverse ? marks[i+1].cut : marks[i+1].old;
                if (time < next-.00005 || incoming && time <= next+.00005) return i;
            }
            return marks.Length-2;
        }
        private static double Map(double t, bool inverse)
        {
            if (t < 0) return t;
            int i = Segment(t,inverse,false);
            var (x,y) = marks[i];
            var (x1,y1) = marks[i+1];
            return inverse ? x+(t-y)*(x1-x)/(y1-y) : y+(t-x)*(y1-y)/(x1-x);
        }
    }
}
