using System;
using UnityEngine;

namespace ECS.Planet
{
    /// <summary>
    /// Low-resolution Earth-inspired geographic mask. Coordinates are approximate hand-authored
    /// continent outlines, not surveyed GIS coastlines or a substitute for licensed elevation data.
    /// </summary>
    public static class EarthGeographyData
    {
        // Each ring is [longitude, latitude] in degrees. Simplified silhouettes preserve recognizable
        // broad continental placement while keeping the base project fully offline.
        private static readonly Vector2[][] Continents =
        {
            new[] { new Vector2(-168,72), new Vector2(-140,70), new Vector2(-125,55), new Vector2(-130,48),
                new Vector2(-117,32), new Vector2(-105,22), new Vector2(-96,15), new Vector2(-82,9),
                new Vector2(-78,25), new Vector2(-60,48), new Vector2(-80,62), new Vector2(-105,72), new Vector2(-140,75) },
            new[] { new Vector2(-81,12), new Vector2(-70,8), new Vector2(-50,-2), new Vector2(-42,-20),
                new Vector2(-52,-42), new Vector2(-68,-56), new Vector2(-76,-35), new Vector2(-80,-5) },
            new[] { new Vector2(-12,36), new Vector2(-10,58), new Vector2(8,72), new Vector2(40,70),
                new Vector2(60,58), new Vector2(42,42), new Vector2(30,35), new Vector2(12,36) },
            new[] { new Vector2(-18,35), new Vector2(8,38), new Vector2(35,30), new Vector2(50,10),
                new Vector2(40,-12), new Vector2(25,-35), new Vector2(12,-34), new Vector2(-2,-20),
                new Vector2(-16,5) },
            new[] { new Vector2(35,72), new Vector2(65,78), new Vector2(110,72), new Vector2(160,62),
                new Vector2(178,50), new Vector2(145,40), new Vector2(125,20), new Vector2(105,5),
                new Vector2(78,8), new Vector2(60,25), new Vector2(45,42) },
            new[] { new Vector2(112,-11), new Vector2(155,-10), new Vector2(154,-40), new Vector2(130,-44),
                new Vector2(113,-28) },
            new[] { new Vector2(-52,60), new Vector2(-25,60), new Vector2(-20,78), new Vector2(-45,84) }
        };

        // Approximate major river centre-lines as [longitude, latitude] samples.
        private static readonly Vector2[][] Rivers =
        {
            new[] { new Vector2(-74,-4), new Vector2(-66,-3), new Vector2(-60,-3), new Vector2(-52,-1), new Vector2(-49,0) },
            new[] { new Vector2(31,1), new Vector2(30,-5), new Vector2(32,-12), new Vector2(29,-20), new Vector2(25,-29) },
            new[] { new Vector2(90,30), new Vector2(88,25), new Vector2(90,20), new Vector2(91,15), new Vector2(90,10) },
            new[] { new Vector2(32,31), new Vector2(31,24), new Vector2(31,16), new Vector2(32,8) },
            new[] { new Vector2(105,33), new Vector2(110,28), new Vector2(115,24), new Vector2(120,22) }
        };

        public static bool IsLand(float latitudeDegrees, float longitudeDegrees)
        {
            Vector2 point = new Vector2(NormalizeLongitude(longitudeDegrees), Mathf.Clamp(latitudeDegrees, -90f, 90f));
            for (int i = 0; i < Continents.Length; i++)
                if (InsideRing(point, Continents[i])) return true;
            return false;
        }

        public static float RiverInfluence(float latitudeDegrees, float longitudeDegrees, float widthDegrees = 1.2f)
        {
            Vector2 point = new Vector2(NormalizeLongitude(longitudeDegrees), Mathf.Clamp(latitudeDegrees, -90f, 90f));
            float best = float.PositiveInfinity;
            for (int r = 0; r < Rivers.Length; r++)
                for (int i = 0; i < Rivers[r].Length - 1; i++)
                    best = Mathf.Min(best, DistanceToSegment(point, Rivers[r][i], Rivers[r][i + 1]));
            return Mathf.Clamp01(1f - best / Mathf.Max(0.01f, widthDegrees));
        }

        private static bool InsideRing(Vector2 p, Vector2[] ring)
        {
            bool inside = false;
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
            {
                Vector2 a = ring[i], b = ring[j];
                if (((a.y > p.y) != (b.y > p.y)) &&
                    p.x < (b.x - a.x) * (p.y - a.y) / ((b.y - a.y) + 0.000001f) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        private static float NormalizeLongitude(float value)
        {
            value = Mathf.Repeat(value + 180f, 360f) - 180f;
            return value;
        }
    }
}
