using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Territorial jaguar with intermittent sight checks and a short memory for sounds.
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
        float _recovery;
        float _gaitPhase;
        float _stalkBlend;
        float _strideBlend;

        WildlifeHealth _health;
        public float Stalk => _stalkBlend;
        public float Bite => Mathf.Clamp01((_recovery-1.05f)*2.5f);
        Vector3 lastSeen;
        float senseDelay, memory, rest, steerTimer;
        Vector3 avoidance;
        bool detected, imported;

        bool Sense(PlayerSurvival player, Vector3 delta, float distance)
        {
            float hearing = player.Sneaking ? 3 : player.NormalizedSpeed > .7f ? 21 : 9;
            if (player.NormalizedSpeed > .05f && distance < hearing)
            {
                lastSeen = player.transform.position;
                memory = 4;
            }
            if (distance > detectRange * (player.Sneaking ? .58f : 1) ||
                (distance > 4 && Vector3.Dot(transform.forward,delta.normalized) < -.15f)) return false;
            Vector3 eye = transform.position + Vector3.up*.88f;
            Vector3 chest = player.transform.position + Vector3.up;
            return !Physics.Linecast(eye,chest,out var hit,~0,QueryTriggerInteraction.Ignore)
                || hit.transform.IsChildOf(player.transform);
        }

        void Start()
        {
            _health = GetComponent<WildlifeHealth>();
            imported = GetComponent<RealisticWildlifeAnimator>() != null;
            _homePos = transform.position;
            PickNewPatrolTarget();
        }

        WildlifeClock clock;
        float step;

        void Update()
        {
            if (!clock.Tick(transform, out step)) return;
            if (_health != null && !_health.IsAlive) return;
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing)
            {
                AnimateIdle();
                return;
            }

            _recovery = Mathf.Max(0f, _recovery - step);
            var player = PlayerSurvival.Instance;
            if (player == null) return;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distPlayer = toPlayer.magnitude;

            bool torchLit = PlayerCombat.Instance != null && PlayerCombat.Instance.IsTorchLit;
            bool playerProtected = player.IsSheltered || player.IsNearCampfire || torchLit ||
                (distPlayer < detectRange + 3 && ShelterBuilder.Instance != null && ShelterBuilder.Instance.IsPointNearShelterOrFire(transform.position, 7.5f));

            memory = Mathf.Max(0,memory-step);
            senseDelay -= step;
            if (senseDelay <= 0 || distPlayer <= attackRange)
            {
                senseDelay = .18f;
                detected = !playerProtected && Sense(player,toPlayer,distPlayer);
                if (detected) { memory = 3; lastSeen = player.transform.position; }
            }
            if (playerProtected) memory = 0;
            bool stalking = false;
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
            else if (!playerProtected && detected && distPlayer < detectRange && Vector3.Distance(transform.position, _homePos) < patrolRadius * 2.2f)
            {
                moveDir = toPlayer.normalized;
                stalking = distPlayer > detectRange * 0.55f && _recovery <= 0f;
                speed = stalking ? patrolSpeed * 0.6f : chaseSpeed;
                if (_recovery > 0f)
                    speed = 0f;
                else if (distPlayer <= attackRange && Mathf.Abs(player.transform.position.y - transform.position.y) < 1.6f)
                {
                    _recovery = 1.45f;
                    speed = 0f;
                    player.TakeDamage(attackDamage, "Ambushed by an Amazon Jaguar! Take refuge in your shelter or near fire.", moveDir);
                }
            }
            else if (memory > 0 && (lastSeen-_homePos).sqrMagnitude < patrolRadius*patrolRadius*5)
            {
                moveDir = Vector3.ProjectOnPlane(lastSeen-transform.position,Vector3.up);
                speed = moveDir.sqrMagnitude > 1 ? patrolSpeed*.8f : 0;
                moveDir.Normalize();
                stalking = true;
            }
            else if (rest > 0)
            {
                rest -= step;
                moveDir = Vector3.zero;
                speed = 0;
            }
            else
            {
                _retargetTimer -= step;
                Vector3 toTarget = _patrolTarget - transform.position;
                toTarget.y = 0f;
                if (_retargetTimer <= 0f || toTarget.magnitude < 1.5f)
                {
                    if (Random.value < .32f) rest = Random.Range(2f,6f);
                    PickNewPatrolTarget();
                    toTarget = _patrolTarget - transform.position;
                    toTarget.y = 0f;
                }
                moveDir = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : Vector3.zero;
                speed = patrolSpeed;
            }

            _stalkBlend = Mathf.MoveTowards(_stalkBlend, stalking ? 1f : 0f, step * 3f);
            float travelled = 0f;
            if (moveDir.sqrMagnitude > 0.01f)
            {
                steerTimer -= step;
                if (speed > 0 && steerTimer <= 0)
                {
                    steerTimer = .14f;
                    avoidance = Vector3.zero;
                    Vector3 origin = transform.position + Vector3.up*.55f;
                    if (Physics.SphereCast(origin,.23f,moveDir,out var block,.65f+speed*.14f,
                        ~0,QueryTriggerInteraction.Ignore) && !block.transform.IsChildOf(player.transform) &&
                        !block.transform.IsChildOf(transform) && block.normal.y < .65f)
                    {
                        Vector3 tangent = Vector3.Cross(Vector3.up,block.normal).normalized;
                        avoidance = tangent*(Vector3.Dot(tangent,moveDir)<0 ? -1 : 1);
                    }
                }
                if (avoidance.sqrMagnitude > .01f) moveDir = avoidance;
                Vector3 nextPos = transform.position + moveDir * (speed * step);
                if (!AmazonTerrainHeight.IsInRiver(nextPos.x, nextPos.z))
                {
                    nextPos.y = AmazonTerrainHeight.GetHeight(nextPos.x, nextPos.z);
                    travelled = speed * step;
                    transform.position = nextPos;
                }
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 7f * step);
            }

            AnimateProwl(travelled, travelled > 0f ? speed / Mathf.Max(chaseSpeed, 0.01f) : 0f);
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
            if (!imported && bodyTransform != null)
            {
                Vector3 p = bodyTransform.localPosition;
                p.y = 0.62f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.02f;
                bodyTransform.localPosition = p;
            }
            if (tailTransform != null)
                tailTransform.localRotation = Quaternion.Euler(35f, Mathf.Sin(Time.unscaledTime * 1.8f) * 14f, 0f);
        }

        void AnimateProwl(float travelled, float normSpeed)
        {
            _strideBlend = Mathf.MoveTowards(_strideBlend, Mathf.Clamp01(normSpeed * 1.8f), 6f * step);
            float strideLength = Mathf.Lerp(1.1f, 2.3f, normSpeed);
            _gaitPhase = Mathf.Repeat(_gaitPhase + travelled * 2f * Mathf.PI / strideLength, 2f * Mathf.PI);
            if (!imported && bodyTransform != null)
            {
                Vector3 p = bodyTransform.localPosition;
                p.y = 0.62f - 0.065f * _stalkBlend + Mathf.Abs(Mathf.Sin(_gaitPhase)) * 0.035f * _strideBlend;
                bodyTransform.localPosition = p;
            }
            if (legs != null)
            {
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    // Opposite front and rear paws advance together at a trot.
                    Vector3 anchor = legs[i].localPosition;
                    float phaseOffset = anchor.x * anchor.z < 0f ? 0f : Mathf.PI;
                    if (anchor.z < 0f) phaseOffset += _stalkBlend * 1.1f;
                    legs[i].localRotation = Quaternion.Euler(Mathf.Sin(_gaitPhase + phaseOffset) * 26f * _strideBlend, 0f, 0f);
                }
            }
            if (tailTransform != null)
                tailTransform.localRotation = Quaternion.Euler(32f, Mathf.Sin(Time.time * 2.2f) * 9f + Mathf.Sin(_gaitPhase) * 6f * _strideBlend, 0f);
        }
    }
}
