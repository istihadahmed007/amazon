using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Articulated 16-segment 3D Amazon Anaconda.
    /// Uses sinusoidal S-curve spine slithering, coils and lunges when the player gets close,
    /// and respects roofed shelters & burning campfires.
    /// </summary>
    public class AmazonSnake : MonoBehaviour
    {
        public float patrolRadius = 9f;
        public float slitherSpeed = 2.6f;
        public float lungeSpeed = 5.0f;
        public float detectRange = 9.5f;
        public float strikeRange = 1.9f;
        public float biteDamage = 15f;

        public Transform headTransform;
        public Transform tongueTransform;
        public Transform[] spineSegments;

        Vector3 _homePos;
        Vector3 _targetPos;
        float _retargetTimer;
        float _recovery;
        float _slitherPhase;
        Vector3[] _trailPositions;

        WildlifeHealth _health;

        void Start()
        {
            _health = GetComponent<WildlifeHealth>();
            _homePos = transform.position;
            PickTarget();
            int count = spineSegments != null ? spineSegments.Length : 0;
            _trailPositions = new Vector3[count + 1];
            for (int i = 0; i < _trailPositions.Length; i++)
                _trailPositions[i] = transform.position - transform.forward * (i * 0.28f);
        }

        WildlifeClock clock;
        float step;

        void Update()
        {
            if (!clock.Tick(transform, out step)) return;
            if (_health != null && !_health.IsAlive)
            {
                SetSegmentsVisible(false);
                return;
            }
            SetSegmentsVisible(true);
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing)
            {
                AnimateIdleCoil();
                return;
            }

            _recovery = Mathf.Max(0f, _recovery - step);
            var player = PlayerSurvival.Instance;
            if (player == null) return;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            bool torchLit = PlayerCombat.Instance != null && PlayerCombat.Instance.IsTorchLit;
            bool safe = player.IsSheltered || player.IsNearCampfire || torchLit ||
                        (ShelterBuilder.Instance != null && ShelterBuilder.Instance.IsPointNearShelterOrFire(transform.position, 6.5f));

            Vector3 dir;
            float speed;

            if (safe && dist < detectRange)
            {
                dir = (transform.position - player.transform.position);
                dir.y = 0f;
                dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                speed = slitherSpeed;
            }
            else if (!safe && dist < detectRange && Vector3.Distance(transform.position, _homePos) < patrolRadius * 1.9f)
            {
                dir = toPlayer.normalized;
                speed = dist < strikeRange * 2f ? lungeSpeed : slitherSpeed;
                if (_recovery > 0f)
                    speed = 0f;
                else if (dist <= strikeRange && Mathf.Abs(player.transform.position.y - transform.position.y) < 1.6f)
                {
                    _recovery = 1.65f;
                    speed = 0f;
                    player.TakeDamage(biteDamage, "Bitten by a large Amazon Anaconda! Watch the undergrowth!", dir);
                }
            }
            else
            {
                _retargetTimer -= step;
                Vector3 toT = _targetPos - transform.position;
                toT.y = 0f;
                if (_retargetTimer <= 0f || toT.magnitude < 1.2f)
                {
                    PickTarget();
                    toT = _targetPos - transform.position;
                    toT.y = 0f;
                }
                dir = toT.sqrMagnitude > 0.01f ? toT.normalized : Vector3.forward;
                speed = slitherSpeed;
            }

            _slitherPhase += step * Mathf.Lerp(4.2f, 8.2f, speed / lungeSpeed);
            Vector3 swayRight = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 moveVec = (dir + swayRight * Mathf.Sin(_slitherPhase) * (speed > slitherSpeed ? 0.08f : 0.42f)).normalized;

            Vector3 next = transform.position + moveVec * (speed * step);
            next.y = AmazonTerrainHeight.GetHeight(next.x, next.z) + 0.14f;
            transform.position = next;

            if (moveVec.sqrMagnitude > 0.001f)
            {
                Quaternion rot = Quaternion.LookRotation(moveVec, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, 8f * step);
            }

            UpdateSpineChain();
            AnimateTongue();
        }

        void UpdateSpineChain()
        {
            if (spineSegments == null || _trailPositions == null) return;
            _trailPositions[0] = transform.position;

            const float segSpacing = 0.26f;
            for (int i = 0; i < spineSegments.Length; i++)
            {
                Vector3 prev = _trailPositions[i];
                Vector3 cur = _trailPositions[i + 1];
                Vector3 delta = cur - prev;
                if (delta.sqrMagnitude > 0.0001f)
                {
                    cur = prev + delta.normalized * segSpacing;
                }
                else
                {
                    cur = prev - transform.forward * segSpacing;
                }
                cur.y = AmazonTerrainHeight.GetHeight(cur.x, cur.z) + 0.12f;
                _trailPositions[i + 1] = cur;

                if (spineSegments[i] != null)
                {
                    spineSegments[i].position = cur;
                    Vector3 look = prev - cur;
                    if (look.sqrMagnitude > 0.0001f)
                        spineSegments[i].rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                }
            }
        }

        void AnimateIdleCoil()
        {
            _slitherPhase += step * 2.5f;
            if (headTransform != null)
                headTransform.localRotation = Quaternion.Euler(0f, Mathf.Sin(_slitherPhase) * 18f, 0f);
            AnimateTongue();
        }

        void AnimateTongue()
        {
            if (tongueTransform == null) return;
            float flick = Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 7.5f));
            tongueTransform.localScale = new Vector3(1f, 1f, 0.25f + flick * 1.15f);
        }

        void SetSegmentsVisible(bool vis)
        {
            if (spineSegments == null) return;
            for (int i = 0; i < spineSegments.Length; i++)
            {
                if (spineSegments[i] != null && spineSegments[i].gameObject.activeSelf != vis)
                    spineSegments[i].gameObject.SetActive(vis);
            }
        }

        void PickTarget()
        {
            _retargetTimer = Random.Range(3f, 6.5f);
            Vector2 r = Random.insideUnitCircle * patrolRadius;
            _targetPos = _homePos + new Vector3(r.x, 0f, r.y);
        }
    }
}
