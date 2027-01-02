using UnityEngine;

namespace AmazonSurvival
{
    internal struct WildlifeClock
    {
        internal static int Decisions { get; private set; }
        internal static int Requested { get; private set; }
        internal static void BeginSample() => Decisions = Requested = 0;

        float pending;
        int offset;

        public static int Interval(float distanceSquared, GraphicsPreset preset)
        {
            if (distanceSquared < 32*32) return 1;
            if (preset == GraphicsPreset.Low && distanceSquared > 85*85) return 0;
            if (distanceSquared > 180*180) return 0;
            if (distanceSquared > 80*80) return 8;
            return preset == GraphicsPreset.Low ? 4 : 2;
        }

        public bool Tick(Transform owner, out float dt, bool animation = false)
        {
            dt = 0;
            var player = PlayerSurvival.Instance;
            if (!player || Time.deltaTime <= 0) return false;
            bool measure = AmazonBenchmark.Running && !animation;
            if (measure) Requested++;
            var scaler = PerformanceScaler.Instance;
            int interval = Interval((owner.position-player.transform.position).sqrMagnitude,
                scaler ? scaler.CurrentPreset : GraphicsPreset.Medium);
            if (interval == 0) { pending = 0; return false; }
            pending += Time.deltaTime;
            if (offset == 0)
            {
                uint id = unchecked((uint)owner.GetHashCode() * 2654435761u);
                offset = 1 + (int)(id >> 29);
            }
            if (((Time.frameCount + offset) & (interval-1)) != 0) return false;
            if (measure) Decisions++;
            dt = Mathf.Min(pending, .35f);
            pending = 0;
            return true;
        }
    }
}
