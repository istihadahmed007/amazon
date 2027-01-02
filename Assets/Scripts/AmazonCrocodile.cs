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
        bool pool;
        float bask;
        public float Bite => Mathf.Sin(Mathf.PI * Mathf.Clamp01(_jawSnapTimer/.45f));
        public bool Swimming { get; private set; }

        void Start()
        {
            _health = GetComponent<WildlifeHealth>();
            _homePos = transform.position;
            pool = AmazonTerrainHeight.IsInWaterfallPool(_homePos.x,_homePos.z);
            PickWaterPatrol();
        }

        WildlifeClock clock;
        float step;

        void Update()
        {
            if (!clock.Tick(transform, out step)) return;
            if (_health != null && !_health.IsAlive) return;
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing)
            {
                AnimateCroc(0.25f, false);
                return;
            }

            _recovery = Mathf.Max(0f, _recovery - step);
            var player = PlayerSurvival.Instance;
            if (player == null) return;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            bool safe = player.IsSheltered || player.IsNearCampfire ||
                        (dist < detectRange && ShelterBuilder.Instance != null && ShelterBuilder.Instance.IsPointNearShelterOrFire(transform.position, 7.5f));

            var pos = player.transform.position;
            float edge = pool ? Vector2.Distance(new Vector2(pos.x,pos.z),AmazonTerrainHeight.WaterfallPoolCenter)-15.5f
                : AmazonTerrainHeight.GetRiverSignedDistance(pos.x,pos.z);
            bool playerNearWater = edge < 5 && !AmazonTerrainHeight.IsOnLogBridge(pos.x,pos.z);
            _jawSnapTimer = Mathf.Max(0,_jawSnapTimer-step);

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
                _retargetTimer -= step;
                Vector3 toT = _targetPos - transform.position;
                toT.y = 0f;
                if (_retargetTimer <= 0f || toT.magnitude < 1.8f)
                {
                    if (toT.sqrMagnitude < 3.24f) bask = Random.Range(1f,4f);
                    PickWaterPatrol();
                    toT = _targetPos - transform.position;
                    toT.y = 0f;
                }
                dir = toT.sqrMagnitude > 0.01f ? toT.normalized : Vector3.forward;

                speed = bask > 0 ? 0 : swimSpeed;
                bask = Mathf.Max(0,bask-step);
            }

            Vector3 next = transform.position + dir * (speed * step);
            float groundY = AmazonTerrainHeight.GetHeight(next.x, next.z);
            Swimming = groundY < AmazonTerrainHeight.WaterLevel-.32f;
            next.y = Mathf.Max(groundY, AmazonTerrainHeight.WaterLevel-.52f);
            transform.position = next;

            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, 5.5f * step);
            }

            AnimateCroc(speed / ambushSpeed, lunging);
        }

        void AnimateCroc(float normSpeed, bool lunging)
        {
            _swimPhase += step * Mathf.Lerp(2.4f, 6.8f, normSpeed);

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

                float openAngle = _jawSnapTimer > 0f
                    ? 26f * Mathf.Sin(Mathf.PI * _jawSnapTimer / 0.45f)
                    : (lunging ? 14f + Mathf.Sin(_swimPhase * 2f) * 6f : 2.5f + Mathf.Sin(_swimPhase * 0.5f) * 2f);
                lowerJaw.localRotation = Quaternion.Euler(openAngle, 0f, 0f);
            }
        }

        void PickWaterPatrol()
        {
            _retargetTimer = Random.Range(4f, 8f);
            if (pool)
            {
                var point = AmazonTerrainHeight.WaterfallPoolCenter + Random.insideUnitCircle*11;
                _targetPos = new Vector3(point.x,AmazonTerrainHeight.WaterLevel,point.y);
                return;
            }
            float z = _homePos.z + Random.Range(-patrolRadius, patrolRadius);
            float rx = AmazonTerrainHeight.GetRiverCenterX(z);
            float xOffset = Random.Range(-1f,1f)*AmazonTerrainHeight.GetRiverHalfWidth(z);
            _targetPos = new Vector3(rx + xOffset, AmazonTerrainHeight.WaterLevel, z);
        }
    }
}
