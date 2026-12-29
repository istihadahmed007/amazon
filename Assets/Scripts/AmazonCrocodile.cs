using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Armored 3D Amazon Black Caiman / Crocodile patrolling riverbanks & the waterfall plunge pool.
    /// Features snapping animated jaws, sprawling gait, 5-segment sweeping tail, and riverbank ambush AI.
    /// </summary>
    public class AmazonCrocodile : MonoBehaviour
    {
        public float patrolRadius = 11f;
        public float swimSpeed = 2.4f;
        public float ambushSpeed = 5.2f;
        public float detectRange = 13f;
        public float biteRange = 2.5f;
        public float biteDamage = 24f;

        public Transform lowerJaw;
        public Transform[] tailSegments;
        public Transform[] legs;

        Vector3 _homePos;
        Vector3 _targetPos;
        float _retargetTimer;
        float _recovery;
        float _swimPhase;
        float _jawSnapTimer;

        WildlifeHealth _health;

        void Start()
        {
            _health = GetComponent<WildlifeHealth>();
            _homePos = transform.position;
            PickWaterPatrol();
        }

        void Update()
        {
            if (_health != null && !_health.IsAlive) return;
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing)
            {
                AnimateCroc(0.25f, false);
                return;
            }

            _recovery = Mathf.Max(0f, _recovery - Time.deltaTime);
            var player = PlayerSurvival.Instance;
            if (player == null) return;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            bool safe = player.IsSheltered || player.IsNearCampfire ||
                        (ShelterBuilder.Instance != null && ShelterBuilder.Instance.IsPointNearShelterOrFire(transform.position, 7.5f));

            bool playerNearWater = AmazonTerrainHeight.GetRiverSignedDistance(player.transform.position.x, player.transform.position.z) < 10f ||
                                   Vector2.Distance(new Vector2(player.transform.position.x, player.transform.position.z), new Vector2(52f, 58f)) < 18f;

            Vector3 dir;
            float speed;
            bool lunging = false;

            if (!safe && playerNearWater && dist < detectRange && Vector3.Distance(transform.position, _homePos) < 24f)
            {
                dir = toPlayer.normalized;
                speed = ambushSpeed;
                lunging = _recovery <= 0f;
                if (_recovery > 0f)
                    speed = 0f;
                else if (dist <= biteRange && Mathf.Abs(player.transform.position.y - transform.position.y) < 1.6f)
                {
                    _recovery = 1.9f;
                    speed = 0f;
                    _jawSnapTimer = 0.45f;
                    player.TakeDamage(biteDamage, "Bitten by a giant Amazon Crocodile! Use log bridges to cross the river!", dir);
                }
            }
            else
            {
                _retargetTimer -= Time.deltaTime;
                Vector3 toT = _targetPos - transform.position;
                toT.y = 0f;
                if (_retargetTimer <= 0f || toT.magnitude < 1.8f)
                {
                    PickWaterPatrol();
                    toT = _targetPos - transform.position;
                    toT.y = 0f;
                }
                dir = toT.sqrMagnitude > 0.01f ? toT.normalized : Vector3.forward;
                speed = swimSpeed;
            }

            Vector3 next = transform.position + dir * (speed * Time.deltaTime);
            float groundY = AmazonTerrainHeight.GetHeight(next.x, next.z);
            next.y = Mathf.Max(groundY + 0.22f, AmazonTerrainHeight.WaterLevel - 0.06f);
            transform.position = next;

            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, 5.5f * Time.deltaTime);
            }

            AnimateCroc(speed / ambushSpeed, lunging);
        }

        void AnimateCroc(float normSpeed, bool lunging)
        {
            _swimPhase += Time.unscaledDeltaTime * Mathf.Lerp(2.4f, 6.8f, normSpeed);

            if (tailSegments != null)
            {
                for (int i = 0; i < tailSegments.Length; i++)
                {
                    if (tailSegments[i] == null) continue;
                    float amp = (7f + i * 3f) * Mathf.Lerp(0.18f, 1f, normSpeed);
                    float yaw = Mathf.Sin(_swimPhase - i * 0.65f) * amp;
                    tailSegments[i].localRotation = Quaternion.Euler(0f, yaw, 0f);
                }
            }

            if (legs != null)
            {
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    float p = (i % 2 == 0) ? 0f : Mathf.PI;
                    float swing = Mathf.Sin(_swimPhase + p) * 20f * normSpeed;
                    legs[i].localRotation = Quaternion.Euler(swing, 0f, (i % 2 == 0 ? 1f : -1f) * 28f);
                }
            }

            if (lowerJaw != null)
            {
                if (_jawSnapTimer > 0f) _jawSnapTimer -= Time.deltaTime;
                float openAngle = _jawSnapTimer > 0f
                    ? 26f * Mathf.Sin(Mathf.PI * _jawSnapTimer / 0.45f)
                    : (lunging ? 14f + Mathf.Sin(_swimPhase * 2f) * 6f : 2.5f + Mathf.Sin(_swimPhase * 0.5f) * 2f);
                lowerJaw.localRotation = Quaternion.Euler(openAngle, 0f, 0f);
            }
        }

        void PickWaterPatrol()
        {
            _retargetTimer = Random.Range(4f, 8f);
            float z = _homePos.z + Random.Range(-patrolRadius, patrolRadius);
            float rx = AmazonTerrainHeight.GetRiverCenterX(z);
            float xOffset = Random.Range(-5.2f, 5.2f);
            _targetPos = new Vector3(rx + xOffset, AmazonTerrainHeight.WaterLevel, z);
        }
    }
}
