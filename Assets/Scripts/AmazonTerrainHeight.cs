using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Expanded 320m x 320m (4x area) Amazon rainforest valley heightfield, winding river,
    /// waterfall cliff & plunge pool, cave clearing, mud bogs, and buildable campsite clearing.
    /// </summary>
    public static class AmazonTerrainHeight
    {
        public const float WorldHalfSize = 160f;
        public const float WaterLevel = 0.05f;

        public static readonly Vector2 SpawnClearingCenter = new Vector2(-8f, -4f);
        public static readonly Vector2 WaterfallPoolCenter = new Vector2(54f, 60f);
        public static readonly Vector2 WaterfallCliffCenter = new Vector2(68f, 74f);
        public static readonly Vector2 CaveEntranceCenter = new Vector2(-64f, 44f);
        public static readonly Vector2 RescueBeaconCenter = new Vector2(-72f, 96f);

        /// <summary>X coordinate of the winding Amazon river at world Z.</summary>
        public static float GetRiverCenterX(float z)
        {
            return 20f + Mathf.Sin(z * 0.036f) * 18f + Mathf.Cos(z * 0.018f) * 8f;
        }

        public static float GetRiverHalfWidth(float z)
        {
            return 6.2f + Mathf.Sin(z * 0.06f + 1.1f) * 1.4f;
        }

        public static float GetRiverSignedDistance(float x, float z)
        {
            return Mathf.Abs(x - GetRiverCenterX(z)) - GetRiverHalfWidth(z);
        }

        public static bool IsInWaterfallPool(float x, float z)
        {
            return Vector2.Distance(new Vector2(x, z), WaterfallPoolCenter) < 11.5f;
        }

        public static bool IsInRiver(float x, float z)
        {
            if (IsOnLogBridge(x, z)) return false;
            return GetRiverSignedDistance(x, z) < 0f || IsInWaterfallPool(x, z);
        }

        public static bool IsOnLogBridge(float x, float z)
        {
            float[] bridgeZs = { -44f, 0f, 52f };
            for (int i = 0; i < bridgeZs.Length; i++)
            {
                float bz = bridgeZs[i];
                float rx = GetRiverCenterX(bz);
                if (Mathf.Abs(z - bz) < 2.1f && Mathf.Abs(x - rx) < 10.5f) return true;
            }
            return false;
        }

        public static bool IsNearWaterDrinkable(float x, float z)
        {
            return GetRiverSignedDistance(x, z) < 3.6f ||
                   Vector2.Distance(new Vector2(x, z), WaterfallPoolCenter) < 14.5f;
        }

        public static bool IsInMudBog(float x, float z)
        {
            Vector2 p = new Vector2(x, z);
            return Vector2.Distance(p, new Vector2(-28f, 20f)) < 7.0f ||
                   Vector2.Distance(p, new Vector2(48f, -24f)) < 7.5f ||
                   Vector2.Distance(p, new Vector2(-38f, -48f)) < 7.5f;
        }

        static float Smooth01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Returns world ground Y at (x, z).</summary>
        public static float GetHeight(float x, float z)
        {
            // Rolling expansive rainforest hills strictly above WaterLevel outside water channels
            float h = 2.6f;
            h += Mathf.Sin(x * 0.032f + 0.4f) * Mathf.Cos(z * 0.030f - 0.3f) * 3.4f;
            h += Mathf.Sin(x * 0.085f - z * 0.075f) * 0.75f;
            h += (Mathf.PerlinNoise((x + 300f) * 0.025f, (z + 300f) * 0.025f) - 0.5f) * 4.5f;
            h = Mathf.Max(h, WaterLevel + 1.15f);

            // Flat generous buildable campsite clearing near spawn (-8, -4)
            float distClearing = Vector2.Distance(new Vector2(x, z), SpawnClearingCenter);
            float clearingMask = 1f - Smooth01(14f, 28f, distClearing);
            h = Mathf.Lerp(h, 1.85f, clearingMask);

            // Flat walk-in Cave plateau around (-64, 44..62)
            float distCave = Vector2.Distance(new Vector2(x, z), new Vector2(-64f, 52f));
            float caveMask = 1f - Smooth01(12f, 24f, distCave);
            h = Mathf.Lerp(h, 3.2f, caveMask);

            // Towering Waterfall Cliff Highlands behind the plunge pool (68, 74)
            float distCliff = Vector2.Distance(new Vector2(x, z), WaterfallCliffCenter);
            float cliffMask = 1f - Smooth01(8f, 24f, distCliff);
            h = Mathf.Lerp(h, 18.5f, cliffMask);

            // Rescue Beacon mountain ridge at (-72, 96)
            float distRidge = Vector2.Distance(new Vector2(x, z), RescueBeaconCenter);
            float ridgeMask = 1f - Smooth01(9f, 28f, distRidge);
            h = Mathf.Lerp(h, 9.2f, ridgeMask);

            // Outer valley canyon mountains framing the 320m x 320m open world
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            if (edge > 132f)
            {
                float rim = Smooth01(132f, WorldHalfSize, edge);
                h += rim * 18f;
            }

            // Carve winding Amazon river channel
            float riverDist = GetRiverSignedDistance(x, z);
            if (riverDist < 6.0f)
            {
                float bankT = Smooth01(-2.0f, 6.0f, riverDist);
                h = Mathf.Lerp(-1.35f, h, bankT);
            }

            // Carve Waterfall Plunge Pool basin (54, 60)
            float poolDist = Vector2.Distance(new Vector2(x, z), WaterfallPoolCenter);
            if (poolDist < 16f)
            {
                float poolT = Smooth01(8.5f, 16f, poolDist);
                h = Mathf.Lerp(-1.4f, h, poolT);
            }

            if (IsInMudBog(x, z))
                h -= 0.28f;

            return h;
        }
    }
}
