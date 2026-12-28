using UnityEngine;

namespace AmazonSurvival
{
    public enum HazardKind
    {
        VenomousThorns,
        MudBog
    }

    /// <summary>
    /// Amazon jungle obstacles: venomous crimson briar patches (damage + knockback)
    /// and quicksand/mud bogs (stamina drain & slowdown handled with AmazonTerrainHeight).
    /// </summary>
    public class JungleHazard : MonoBehaviour
    {
        public HazardKind kind = HazardKind.VenomousThorns;
        public float damage = 14f;
        public float radius = 2.1f;

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            if (PlayerSurvival.Instance == null) return;

            if (kind == HazardKind.VenomousThorns)
            {
                Vector3 delta = PlayerSurvival.Instance.transform.position - transform.position;
                delta.y = 0f;
                if (delta.magnitude < radius)
                {
                    PlayerSurvival.Instance.TakeDamage(
                        damage,
                        "Cut down by venomous Amazon briar thorns!",
                        delta.sqrMagnitude > 0.01f ? delta.normalized : Vector3.back);
                }
            }
        }
    }
}
