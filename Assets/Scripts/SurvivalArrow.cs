using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Gravity-arced 3D Survival Bow arrow projectile with wildlife hit detection and embed behavior.
    /// </summary>
    public class SurvivalArrow : MonoBehaviour
    {
        public float damage = 45f;
        public float gravity = -15f;
        public float maxLifetime = 7f;

        Vector3 _velocity;
        bool _stuck;
        float _age;

        public void Launch(Vector3 velocity)
        {
            _velocity = velocity;
            if (_velocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(_velocity.normalized, Vector3.up);
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= maxLifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (_stuck) return;

            _velocity.y += gravity * Time.deltaTime;
            Vector3 step = _velocity * Time.deltaTime;
            float dist = step.magnitude;

            // Check wildlife proximity first (reliable for non-collider multi-segment snakes/crocs/jaguars)
            for (int i = 0; i < WildlifeHealth.All.Count; i++)
            {
                var w = WildlifeHealth.All[i];
                if (w == null || !w.IsAlive) continue;
                Vector3 center = w.transform.position + Vector3.up * 0.65f;
                if (Vector3.Distance(transform.position + step * 0.5f, center) < 1.55f)
                {
                    w.TakeDamage(damage, _velocity.normalized);
                    Destroy(gameObject);
                    return;
                }
            }

            // Terrain or obstacle impact
            if (dist > 0.001f && Physics.Raycast(transform.position, step.normalized, out RaycastHit hit, dist + 0.15f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && (PlayerSurvival.Instance == null || !hit.collider.transform.IsChildOf(PlayerSurvival.Instance.transform)))
                {
                    transform.position = hit.point;
                    _stuck = true;
                    SurvivalAudio.Instance?.PlayChop();
                    SurvivalVFX.Instance?.EmitBuildSnap(hit.point);
                    return;
                }
            }

            transform.position += step;
            float groundY = AmazonTerrainHeight.GetHeight(transform.position.x, transform.position.z);
            if (transform.position.y <= groundY + 0.05f)
            {
                Vector3 p = transform.position;
                p.y = groundY + 0.05f;
                transform.position = p;
                _stuck = true;
                SurvivalVFX.Instance?.EmitFootstep(p);
                return;
            }

            if (_velocity.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.LookRotation(_velocity.normalized, Vector3.up);
        }
    }
}
