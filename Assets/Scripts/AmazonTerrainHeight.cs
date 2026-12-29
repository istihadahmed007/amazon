using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Full 1 km x 1 km (1,000m x 1,000m = 1 km²) Amazon rainforest valley heightfield,
    /// winding 1 km river with 5 log bridges, 28m waterfall cliff & plunge pool, walk-in crystal cave,
    /// abandoned expedition camp, ancient jungle temple, lost Aztec pyramid, and rescue summit.
    /// </summary>
    public static class AmazonTerrainHeight
    {
        public const float WorldHalfSize = 500f; // 1,000m x 1,000m = 1 km²!
        public const float TerrainMinY = -6f;
        public const float TerrainHeightSpan = 72f; // -6m to +66m
        public const float WaterLevel = 0.05f;

        public static readonly Vector2 SpawnClearingCenter = new Vector2(-8f, -4f);
        public static readonly Vector2 CrashedPlaneCenter = new Vector2(-21f, -15f);
        public static readonly Vector2 ExpeditionCampCenter = new Vector2(54f, -40f);
        public static readonly Vector2 JungleRuinsCenter = new Vector2(-56f, 54f);
        public static readonly Vector2 WaterfallPoolCenter = new Vector2(96f, 114f);
        public static readonly Vector2 WaterfallCliffCenter = new Vector2(114f, 132f);
        public static readonly Vector2 CaveEntranceCenter = new Vector2(-126f, 84f);
        public static readonly Vector2 AztecPyramidCenter = new Vector2(162f, -144f);
        public static readonly Vector2 RescueBeaconCenter = new Vector2(-182f, 224f);

        public static readonly float[] BridgeZs = { -220f, -86f, 0f, 94f, 226f };

        /// <summary>X coordinate of the winding 1 km Amazon river at world Z.</summary>
        public static float GetRiverCenterX(float z)
        {
            return 22f + Mathf.Sin(z * 0.022f) * 34f + Mathf.Cos(z * 0.011f) * 18f;
        }

        public static float GetRiverHalfWidth(float z)
        {
            return 7.8f + Mathf.Sin(z * 0.045f + 1.1f) * 1.9f;
        }

        public static float GetRiverSignedDistance(float x, float z)
        {
            return Mathf.Abs(x - GetRiverCenterX(z)) - GetRiverHalfWidth(z);
        }

        public static bool IsInWaterfallPool(float x, float z)
        {
            return Vector2.Distance(new Vector2(x, z), WaterfallPoolCenter) < 15.5f;
        }

        public static bool IsInRiver(float x, float z)
        {
            if (IsOnLogBridge(x, z)) return false;
            return GetRiverSignedDistance(x, z) < 0f || IsInWaterfallPool(x, z);
        }

        public static bool IsOnLogBridge(float x, float z)
        {
            for (int i = 0; i < BridgeZs.Length; i++)
            {
                float bz = BridgeZs[i];
                float rx = GetRiverCenterX(bz);
                if (Mathf.Abs(z - bz) < 2.4f && Mathf.Abs(x - rx) < 13.5f) return true;
            }
            return false;
        }

        public static bool IsNearWaterDrinkable(float x, float z)
        {
            return GetRiverSignedDistance(x, z) < 4.2f ||
                   Vector2.Distance(new Vector2(x, z), WaterfallPoolCenter) < 18.5f;
        }

        public static bool IsInMudBog(float x, float z)
        {
            Vector2 p = new Vector2(x, z);
            return Vector2.Distance(p, new Vector2(-36f, 24f)) < 8.5f ||
                   Vector2.Distance(p, new Vector2(82f, -26f)) < 9.5f ||
                   Vector2.Distance(p, new Vector2(-72f, -88f)) < 10.0f ||
                   Vector2.Distance(p, new Vector2(124f, 44f)) < 9.0f;
        }

        static float Smooth01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Returns world ground Y at (x, z), matching the 1 km² Unity Terrain heightmap.</summary>
        public static float GetHeight(float x, float z)
        {
            // Multi-octave rolling Amazon basin hills & distant mountain topography
            float h = 3.2f;
            h += Mathf.Sin(x * 0.016f + 0.4f) * Mathf.Cos(z * 0.015f - 0.3f) * 6.5f;
            h += (Mathf.PerlinNoise((x + 600f) * 0.0085f, (z + 600f) * 0.0085f) - 0.45f) * 14.0f;
            h += (Mathf.PerlinNoise((x + 1200f) * 0.026f, (z + 1200f) * 0.026f) - 0.5f) * 3.6f;
            h += Mathf.Sin(x * 0.075f - z * 0.068f) * 0.55f;
            h = Mathf.Max(h, WaterLevel + 1.25f);

            // Flat sunlit buildable campsite clearing near spawn (-8, -4)
            float distClearing = Vector2.Distance(new Vector2(x, z), SpawnClearingCenter);
            float clearingMask = 1f - Smooth01(18f, 38f, distClearing);
            h = Mathf.Lerp(h, 2.0f, clearingMask);

            // Flat Expedition Camp terrace (54, -40)
            float distCamp = Vector2.Distance(new Vector2(x, z), ExpeditionCampCenter);
            float campMask = 1f - Smooth01(12f, 28f, distCamp);
            h = Mathf.Lerp(h, 2.8f, campMask);

            // Flat Jungle Temple Ruins terrace (-56, 54)
            float distRuins = Vector2.Distance(new Vector2(x, z), JungleRuinsCenter);
            float ruinsMask = 1f - Smooth01(14f, 30f, distRuins);
            h = Mathf.Lerp(h, 3.6f, ruinsMask);

            // Flat walk-in Cave plateau around (-126, 84..102)
            float distCave = Vector2.Distance(new Vector2(x, z), new Vector2(-126f, 92f));
            float caveMask = 1f - Smooth01(16f, 34f, distCave);
            h = Mathf.Lerp(h, 4.2f, caveMask);

            // Flat Lost Aztec Pyramid plaza (162, -144)
            float distPyr = Vector2.Distance(new Vector2(x, z), AztecPyramidCenter);
            float pyrMask = 1f - Smooth01(20f, 44f, distPyr);
            h = Mathf.Lerp(h, 5.0f, pyrMask);

            // Towering 28m Waterfall Cliff Highlands behind the plunge pool (114, 132)
            float distCliff = Vector2.Distance(new Vector2(x, z), WaterfallCliffCenter);
            float cliffMask = 1f - Smooth01(12f, 38f, distCliff);
            h = Mathf.Lerp(h, 26.0f, cliffMask);

            // Rescue Beacon Mountain Summit (-182, 224)
            float distRidge = Vector2.Distance(new Vector2(x, z), RescueBeaconCenter);
            float ridgeMask = 1f - Smooth01(14f, 52f, distRidge);
            h = Mathf.Lerp(h, 22.0f, ridgeMask);

            // Distant misty rainforest mountain range framing the 1 km x 1 km basin
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            if (edge > 390f)
            {
                float rim = Smooth01(390f, WorldHalfSize, edge);
                float ridgeNoise = 0.7f + 0.6f * Mathf.PerlinNoise((x + 900f) * 0.015f, (z + 900f) * 0.015f);
                h += rim * 36f * ridgeNoise;
            }

            // Carve winding 1 km Amazon river channel
            float riverDist = GetRiverSignedDistance(x, z);
            if (riverDist < 9.5f)
            {
                float bankT = Smooth01(-2.5f, 9.5f, riverDist);
                h = Mathf.Lerp(-1.65f, h, bankT);
            }

            // Carve Waterfall Plunge Pool basin (96, 114)
            float poolDist = Vector2.Distance(new Vector2(x, z), WaterfallPoolCenter);
            if (poolDist < 22f)
            {
                float poolT = Smooth01(10.5f, 22f, poolDist);
                h = Mathf.Lerp(-1.75f, h, poolT);
            }

            if (IsInMudBog(x, z))
                h -= 0.30f;

            return Mathf.Clamp(h, TerrainMinY + 0.2f, TerrainMinY + TerrainHeightSpan - 0.5f);
        }

        /// <summary>Returns approximate terrain surface normal at (x, z) for aligning wildlife & props.</summary>
        public static Vector3 GetNormal(float x, float z)
        {
            const float eps = 0.75f;
            float hL = GetHeight(x - eps, z);
            float hR = GetHeight(x + eps, z);
            float hD = GetHeight(x, z - eps);
            float hU = GetHeight(x, z + eps);
            return new Vector3(hL - hR, 2f * eps, hD - hU).normalized;
        }
    }
}
