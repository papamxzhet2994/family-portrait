using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static partial class IntroModernActing
    {
        // Absolute time from the shipped voiced edit. These are takes, not a random motion generator.
        // Coordinates are small, local offsets on top of the established pose and heel/hand blocking.
        private static readonly Beat[] Elena =
        {
            new("Wait for a gap", .25f, .97f, 1.28f, 2.30f, new(-2,3,1), .25f),
            new("Notice the headphones", 2.38f, 2.97f, 3.27f, 4.19f, new(3,-9,-2), .48f),
            new("Glance toward Sonya", 5.45f, 6.05f, 6.51f, 7.32f, new(-1,11,2), .33f, new(1,1,-2)),
            new("Listen to Viktor", 8.36f, 9.15f, 10.95f, 12.36f, new(1,8,2), .16f),
            new("Hold before answering", 13.74f, 14.32f, 15.15f, 16.09f, new(-4,-8,-1), -.31f, right:new(2,1,-2)),
            new("Comparison lands", 16.08f, 16.89f, 17.58f, 18.94f, new(2,-5,2), -.57f),
            new("Taken aback by Sonya", 19.60f, 19.93f, 20.49f, 21.77f, new(-4,9,-4), .84f, right:new(2,-1,-3)),
            new("Make it sound ordinary", 21.82f, 22.56f, 22.99f, 24.20f, new(2,2,4), .30f, new(0,2,2)),
            new("Look away from the table", 26.79f, 27.48f, 28.55f, 29.61f, new(7,7,-4), -.21f),
            new("Notice the phone", 30.41f, 30.96f, 31.32f, 32.71f, new(11,-3,-1), .37f),
            new("Watch him refuse", 36.87f, 37.23f, 37.80f, 38.40f, new(-5,-5,-3), .61f),
            new("Checking the framing", 41.24f, 41.81f, 42.39f, 43.32f, new(1,-8,2), .17f),
            new("Smile drops after photo", 48.49f, 48.96f, 49.74f, 51.65f, new(5,-9,-3), -.41f, right:new(1,0,3))
        };

        private static readonly Beat[] Viktor =
        {
            new("Listen over the table", .48f, 1.13f, 1.84f, 3.04f, new(-2,-5,3), -.19f),
            new("Shift attention from Elena", 3.28f, 3.92f, 5.03f, 5.79f, new(2,7,-2), .19f),
            new("Settle into the question", 7.91f, 8.40f, 8.89f, 9.72f, new(-3,-8,1), .32f, right:new(2,-2,-4)),
            new("Adjust spectacles without speaking", 11.31f, 11.89f, 12.86f, 13.63f, new(4,-5,1), -.20f),
            new("He almost answers", 14.13f, 14.54f, 15.17f, 15.94f, new(2,-8,-1), .43f),
            new("Look sideways at Elena", 16.79f, 17.41f, 18.84f, 19.37f, new(-2,-11,0), -.50f),
            new("Let the wrist go", 20.35f, 20.86f, 21.23f, 21.89f, new(3,5,3), right:new(-3,2,6)),
            new("Keep the reply to himself", 22.10f, 22.86f, 23.41f, 24.20f, new(5,-4,1), -.66f),
            new("Measure their distance", 24.46f, 25.15f, 26.22f, 27.16f, new(1,7,2), -.23f),
            new("Drop his gaze", 27.81f, 28.52f, 29.36f, 30.51f, new(9,3,-4), -.30f, new(4,1,-2)),
            new("Look to the phone", 32.18f, 32.96f, 33.65f, 34.83f, new(8,-5,1), .12f),
            new("Cut in", 37.75f, 38.40f, 39.13f, 40.10f, new(-3,9,-2), -.65f, right:new(3,-1,3)),
            new("Straighten for the photo", 44.63f, 45.03f, 45.31f, 45.90f, new(-3,-3,-1), .14f)
        };

        private static readonly Beat[] Sonya =
        {
            new("Look for Adam", .12f, .74f, 1.43f, 2.45f, new(2,-8,-4), .22f),
            new("See him draw inward", 4.84f, 5.38f, 6.08f, 7.04f, new(5,7,3), -.30f),
            new("Look at her father", 8.56f, 9.11f, 10.19f, 11.03f, new(-3,-7,4), .24f),
            new("Wait without smiling", 13.02f, 13.54f, 14.28f, 15.09f, new(4,4,-3), -.18f, new(2,-4,2)),
            new("Look up at comparison", 16.88f, 17.25f, 17.93f, 18.62f, new(-4,-12,2), .65f),
            new("Nearly interrupt", 18.72f, 19.35f, 19.72f, 20.52f, new(-1,-6,-3), -.51f, new(2,0,3)),
            new("Regret the interruption", 20.60f, 21.05f, 21.53f, 22.03f, new(5,3,-3), -.24f),
            new("Catch her mother's glance", 22.27f, 22.71f, 23.13f, 24.03f, new(-3,-5,1), .43f),
            new("Quietly make an offer", 24.08f, 24.60f, 25.50f, 26.83f, new(-2,8,5), .31f, right:new(1,4,0)),
            new("Hands still after rejection", 27.97f, 28.41f, 29.03f, 30.22f, new(6,-6,-3), -.46f, new(2,-3,3), new(1,2,-3)),
            new("Look into empty space", 30.41f, 31.42f, 32.08f, 33.21f, new(4,7,-5), -.55f),
            new("Stand beside them", 40.71f, 41.22f, 41.83f, 42.43f, new(1,-7,-2), -.15f),
            new("Let him go", 48.75f, 49.30f, 49.77f, 51.35f, new(3,13,3), -.38f)
        };

        private static readonly Beat[] AdamTable =
        {
            new("Fingers gather in his lap", .38f, 1.47f, 2.61f, 3.42f, new(2,2,-1), -.26f,
                new(2,0,1), new(2,-1,1), new(2,0,0)),
            new("Hear his name", 2.82f, 3.17f, 3.57f, 4.13f, new(-3,7,-2), .62f, chest:new(-1,0,0)),
            new("Headphones release", 5.86f, 6.44f, 6.76f, 7.39f, new(5,-4,2), -.18f),
            new("Hide behind the question", 8.28f, 9.22f, 10.78f, 11.74f, new(7,-7,1), -.28f, chest:new(2,0,-1)),
            new("Find the first word", 13.35f, 13.92f, 14.45f, 15.37f, new(-5,9,0), .43f, new(1,2,0), chest:new(-3,0,0)),
            new("Gives up speaking", 15.54f, 16.02f, 16.37f, 17.45f, new(7,-5,-2), -.51f, chest:new(3,0,1)),
            new("His shoulders go quiet", 17.50f, 18.23f, 19.07f, 19.83f, new(4,2,-1), -.48f, new(1,0,-1), new(2,0,1)),
            new("Sister speaks for him", 19.91f, 20.66f, 21.40f, 22.08f, new(-5,9,3), .24f),
            new("Wants to accept", 24.81f, 25.43f, 26.06f, 26.90f, new(-5,7,-2), .47f, chest:new(-2,1,1)),
            new("Answers the wrong thing", 27.18f, 27.70f, 28.81f, 29.59f, new(2,-5,2), -.51f, right:new(2,2,-1)),
            new("Refuses before he says it", 36.17f, 36.82f, 37.68f, 38.34f, new(5,-4,-1), -.62f, chest:new(2,0,0)),
            new("Swallows the answer", 38.54f, 39.21f, 39.81f, 40.54f, new(4,5,2), -.42f),
            new("Eyes on the photo", 48.53f, 49.00f, 49.66f, 50.37f, new(5,-1,0), .38f)
        };

        private static readonly Beat[] AdamRoom =
        {
            new("Wait behind closed door", 56.35f, 57.31f, 57.79f, 58.55f, new(3,8,-2), .28f),
            new("Quiet breath by the bed", 59.23f, 60.21f, 60.59f, 61.68f, new(5,-4,3), -.31f, chest:new(2.8f,0,0)),
            new("Read what she wrote", 63.53f, 64.20f, 65.85f, 67.00f, new(4,3,-2), .34f),
            new("Cannot answer yet", 67.11f, 67.77f, 68.33f, 69.05f, new(6,-4,2), -.37f, chest:new(2.3f,0,0)),
            new("Voice behind the music", 69.22f, 69.87f, 70.90f, 71.58f, new(-5,7,-3), .63f),
            new("Second echo", 71.85f, 72.39f, 72.86f, 73.24f, new(-3,-8,3), .63f, chest:new(-1.3f,0,0)),
            new("The room is too still", 75.69f, 76.34f, 77.21f, 78.29f, new(-3,7,-2), -.20f, chest:new(3,0,0)),
            new("Flinch at the first knock", 79.41f, 79.68f, 80.06f, 80.91f, new(-8,-9,2), .89f, chest:new(-2,0,0)),
            new("Tries to stay quiet", 81.68f, 82.40f, 83.58f, 84.46f, new(6,6,-3), -.48f, chest:new(3,0,0)),
            new("Wait for the shouting to stop", 86.31f, 86.81f, 87.37f, 87.90f, new(3,-5,-2), -.63f),
            new("Winded after the scream", 90.50f, 91.21f, 92.00f, 93.02f, new(8,2,3), -.60f, chest:new(2.5f,0,0))
        };
    }
}
