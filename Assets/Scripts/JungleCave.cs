using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Walk-in 3D Amazon Jungle Cave volume.
    /// Provides natural shelter from rainstorms & predators inside its cavern chamber
    /// and animates glowing bioluminescent crystal lights inside the cave.
    /// </summary>
    public class JungleCave : MonoBehaviour
    {
        public static JungleCave Instance { get; private set; }

        public Vector3 chamberCenterOffset = new Vector3(0f, 2.5f, 8.5f);
        public Vector3 chamberHalfExtents = new Vector3(6.8f, 4.5f, 9.5f);
        public Light[] crystalLights;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            if (crystalLights == null) return;
            for (int i = 0; i < crystalLights.Length; i++)
            {
                if (crystalLights[i] == null) continue;
                crystalLights[i].intensity = 4.2f + Mathf.Sin(Time.time * 2.2f + i * 1.4f) * 1.1f;
            }
        }

        public bool ContainsPoint(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos) - chamberCenterOffset;
            return Mathf.Abs(local.x) <= chamberHalfExtents.x &&
                   Mathf.Abs(local.y) <= chamberHalfExtents.y &&
                   Mathf.Abs(local.z) <= chamberHalfExtents.z;
        }
    }
}
