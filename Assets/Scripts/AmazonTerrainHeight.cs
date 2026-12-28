using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Deterministic Amazon rainforest valley heightfield, river channel, mud bogs, and buildable clearing.
    /// Every world system (terrain mesh, trees, rocks, shelter snap, player, predators) samples this.
    /// </summary>
    public static class AmazonTerrainHeight
    {
        public const float WorldHalfSize = 80f;
        public const float WaterLevel = 0.05f;

        /// <summary>X coordinate of the winding Amazon river at world Z.</summary>
        public static float GetRiverCenterX(float z)
        {
            return 16f + Mathf.Sin(z * 0.055f) * 14f + Mathf.Cos(z * 0.025f) * 6f;
        }

        public static float GetRiverHalfWidth(float z)
        {
            return 5.6f + Mathf.Sin(z * 0.08f + 1.1f) * 1.1f;
        }

        public static float GetRiverSignedDistance(float x, float z)
        {
            return Mathf.Abs(x - GetRiverCenterX(z)) - GetRiverHalfWidth(z);
        }

        public static bool IsInRiver(float x, float z)
        {
            return GetRiverSignedDistance(x, z) < 0f && !IsOnLogBridge(x, z);
        }

        public static bool IsOnLogBridge(float x, float z)
        {
            // Two wooden log bridges across the river at Z = 0 and Z = 36
            float rx0 = GetRiverCenterX(0f);
            if (Mathf.Abs(z - 0f) < 1.8f && Mathf.Abs(x - rx0) < 9.5f) return true;

            float rx1 = GetRiverCenterX(36f);
            if (Mathf.Abs(z - 36f) < 1.8f && Mathf.Abs(x - rx1) < 9.5f) return true;

            return false;
        }

        public static bool IsNearWaterDrinkable(float x, float z)
        {
            return GetRiverSignedDistance(x, z) < 3.2f;
        }

        public static bool IsInMudBog(float x, float z)
        {
            Vector2 p = new Vector2(x, z);
            return Vector2.Distance(p, new Vector2(-24f, 18f)) < 6.5f ||
                   Vector2.Distance(p, new Vector2(36f, -18f)) < 7.0f;
        }

        /// <summary>Returns world ground Y at (x, z).</summary>
        public static float GetHeight(float x, float z)
        {
            // Base rolling rainforest hills (strictly above WaterLevel everywhere outside the river channel)
            float h = 2.35f;
            h += Mathf.Sin(x * 0.045f + 0.4f) * Mathf.Cos(z * 0.042f - 0.3f) * 2.4f;
            h += Mathf.Sin(x * 0.11f - z * 0.09f) * 0.55f;
            h += (Mathf.PerlinNoise((x + 200f) * 0.035f, (z + 200f) * 0.035f) - 0.5f) * 3.0f;
            h = Mathf.Max(h, WaterLevel + 1.05f);

            // Flatten a generous buildable clearing near spawn (-8, -4) so modular multi-room houses sit cleanly
            float distClearing = Vector2.Distance(new Vector2(x, z), new Vector2(-8f, -4f));
            float clearingMask = 1f - Mathf.SmoothStep(12f, 23f, distClearing);
            h = Mathf.Lerp(h, 1.85f, clearingMask);

            // Elevate the Rescue Beacon ridge in the northeast (-38, 44)
            float distRidge = Vector2.Distance(new Vector2(x, z), new Vector2(-36f, 44f));
            float ridgeMask = 1f - Mathf.SmoothStep(7f, 24f, distRidge);
            h = Mathf.Lerp(h, 6.2f, ridgeMask);

            // Outer valley canyon walls to naturally frame the 160x160 open world
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            if (edge > 64f)
            {
                float rim = Mathf.SmoothStep(64f, WorldHalfSize, edge);
                h += rim * 12f;
            }

            // Carve the winding Amazon river channel
            float riverDist = GetRiverSignedDistance(x, z);
            if (riverDist < 5.5f)
            {
                float bankT = Mathf.SmoothStep(-1.8f, 5.5f, riverDist);
                float riverBed = -1.25f;
                h = Mathf.Lerp(riverBed, h, bankT);
            }

            // Slight depression in mud bogs
            if (IsInMudBog(x, z))
            {
                h -= 0.25f;
            }

            return h;
        }
    }
}
