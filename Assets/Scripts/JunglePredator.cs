using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Stylized Amazon Jaguar predator assembled from primitives with procedural prowling motion.
    /// Patrols jungle zones, chases exposed players, and retreats from built shelters & campfires.
    /// </summary>
    public class JunglePredator : MonoBehaviour
    {
        public float patrolRadius = 12f;
        public float patrolSpeed = 2.8f;
        public float chaseSpeed = 5.4f;
        public float detectRange = 14f;
        public float attackRange = 2.0f;
        public float attackDamage = 18f;

        public Transform bodyTransform;
        public Transform tailTransform;
        public Transform[] legs;

        Vector3 _homePos;
        Vector3 _patrolTarget;
        float _retargetTimer;
        float _gaitPhase;

        WildlifeHealth _health;

        void Start()
        {
            _health = GetComponent<WildlifeHealth>();
            _homePos = transform.position;
            PickNewPatrolTarget();
        }

        void Update()
        {
            if (_health != null && !_health.IsAlive) return;
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing)
            {
                AnimateIdle();
                return;
            }

            var player = PlayerSurvival.Instance;
            if (player == null) return;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distPlayer = toPlayer.magnitude;

            bool torchLit = PlayerCombat.Instance != null && PlayerCombat.Instance.IsTorchLit;
            bool playerProtected = player.IsSheltered || player.IsNearCampfire || torchLit ||
                (ShelterBuilder.Instance != null && ShelterBuilder.Instance.IsPointNearShelterOrFire(transform.position, 7.5f));

            Vector3 moveDir;
            float speed;

            if (playerProtected && distPlayer < detectRange + 3f)
            {
                // Retreat away from built shelter / firelight!
                Vector3 away = (transform.position - player.transform.position);
                away.y = 0f;
                moveDir = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                speed = patrolSpeed * 1.2f;
            }
            else if (!playerProtected && distPlayer < detectRange && Vector3.Distance(transform.position, _homePos) < patrolRadius * 2.2f)
            {
                moveDir = toPlayer.normalized;
                speed = chaseSpeed;
                if (distPlayer <= attackRange)
                {
                    player.TakeDamage(attackDamage, "Ambushed by an Amazon Jaguar! Take refuge in your shelter or near fire.", moveDir);
                }
            }
            else
            {
                _retargetTimer -= Time.deltaTime;
                Vector3 toTarget = _patrolTarget - transform.position;
                toTarget.y = 0f;
                if (_retargetTimer <= 0f || toTarget.magnitude < 1.5f)
                {
                    PickNewPatrolTarget();
                    toTarget = _patrolTarget - transform.position;
                    toTarget.y = 0f;
                }
                moveDir = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : Vector3.zero;
                speed = patrolSpeed;
            }

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Vector3 nextPos = transform.position + moveDir * (speed * Time.deltaTime);
                if (!AmazonTerrainHeight.IsInRiver(nextPos.x, nextPos.z))
                {
                    nextPos.y = AmazonTerrainHeight.GetHeight(nextPos.x, nextPos.z);
                    transform.position = nextPos;
                }
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 7f * Time.deltaTime);
            }

            AnimateProwl(speed / chaseSpeed);
        }

        void PickNewPatrolTarget()
        {
            _retargetTimer = Random.Range(3.5f, 7f);
            Vector2 rnd = Random.insideUnitCircle * patrolRadius;
            Vector3 candidate = _homePos + new Vector3(rnd.x, 0f, rnd.y);
            if (!AmazonTerrainHeight.IsInRiver(candidate.x, candidate.z))
                _patrolTarget = candidate;
            else
                _patrolTarget = _homePos;
        }

        void AnimateIdle()
        {
            if (bodyTransform != null)
            {
                Vector3 p = bodyTransform.localPosition;
                p.y = 0.62f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.02f;
                bodyTransform.localPosition = p;
            }
            if (tailTransform != null)
                tailTransform.localRotation = Quaternion.Euler(35f, Mathf.Sin(Time.unscaledTime * 1.8f) * 14f, 0f);
        }

        void AnimateProwl(float normSpeed)
        {
            _gaitPhase += Time.deltaTime * Mathf.Lerp(2f, 5.2f, normSpeed) * 2f * Mathf.PI;
            if (bodyTransform != null)
            {
                Vector3 p = bodyTransform.localPosition;
                p.y = 0.62f + Mathf.Abs(Mathf.Sin(_gaitPhase)) * 0.06f;
                bodyTransform.localPosition = p;
            }
            if (legs != null)
            {
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    float phaseOffset = (i % 2 == 0) ? 0f : Mathf.PI;
                    legs[i].localRotation = Quaternion.Euler(Mathf.Sin(_gaitPhase + phaseOffset) * 26f, 0f, 0f);
                }
            }
            if (tailTransform != null)
                tailTransform.localRotation = Quaternion.Euler(32f, Mathf.Sin(_gaitPhase * 0.5f) * 18f, 0f);
        }
    }
}
