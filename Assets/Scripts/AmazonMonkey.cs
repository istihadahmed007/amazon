using System.Collections.Generic;
using UnityEngine;

namespace AmazonSurvival
{
    public enum MonkeyAIState { Patrol, Forage, Rest, Flee }

    /// <summary>
    /// Agile Amazon Capuchin Monkey with multi-state wildlife behavior (Patrol, Forage, Rest, Flee)
    /// and articulated quadrupedal scampering animation.
    /// </summary>
    public class AmazonMonkey : MonoBehaviour
    {
        public static readonly List<AmazonMonkey> All = new List<AmazonMonkey>();

        public float patrolRadius = 14f;
        public float walkSpeed = 3.2f;
        public float fleeSpeed = 6.8f;

        public Transform bodyTransform;
        public Transform headTransform;
        public Transform tailTransform;
        public Transform[] limbs;

        public MonkeyAIState State { get; private set; } = MonkeyAIState.Patrol;

        Vector3 _homePos;
        Vector3 _targetPos;
        float _stateTimer;
        float _gaitPhase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        bool imported;
        void Start()
        {
            imported = GetComponent<RealisticWildlifeAnimator>() != null;
            _homePos = transform.position;
            PickNextGoal();
        }

        WildlifeClock clock;
        float step;

        void Update()
        {
            if (!clock.Tick(transform, out step)) return;
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing)
            {
                AnimateMonkey(0f);
                return;
            }

            // Environmental & threat awareness: flee from sprinting player or nearby jaguars
            Vector3 threatPos = Vector3.zero;
            bool threatened = false;

            if (PlayerSurvival.Instance != null)
            {
                float dp = Vector3.Distance(transform.position, PlayerSurvival.Instance.transform.position);
                if (dp < (PlayerSurvival.Instance.NormalizedSpeed > 0.7f ? 11f : 6.5f))
                {
                    threatPos = PlayerSurvival.Instance.transform.position;
                    threatened = true;
                }
            }

            if (threatened)
            {
                State = MonkeyAIState.Flee;
                Vector3 away = transform.position - threatPos;
                away.y = 0f;
                Vector3 dir = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                MoveAlong(dir, fleeSpeed);
                AnimateMonkey(1f);
                return;
            }

            _stateTimer -= step;
            if (State == MonkeyAIState.Flee || _stateTimer <= 0f)
            {
                float roll = Random.value;
                if (roll < 0.55f)
                {
                    State = MonkeyAIState.Patrol;
                    PickNextGoal();
                }
                else if (roll < 0.82f)
                {
                    State = MonkeyAIState.Forage;
                    _stateTimer = Random.Range(2.5f, 4.5f);
                }
                else
                {
                    State = MonkeyAIState.Rest;
                    _stateTimer = Random.Range(3f, 5f);
                }
            }

            if (State == MonkeyAIState.Patrol)
            {
                Vector3 toTarget = _targetPos - transform.position;
                toTarget.y = 0f;
                if (toTarget.magnitude < 1.3f)
                {
                    State = MonkeyAIState.Forage;
                    _stateTimer = 3f;
                    AnimateMonkey(0f);
                }
                else
                {
                    MoveAlong(toTarget.normalized, walkSpeed);
                    AnimateMonkey(0.55f);
                }
            }
            else
            {
                AnimateMonkey(0f);
            }
        }

        void MoveAlong(Vector3 dir, float speed)
        {
            Vector3 next = transform.position + dir * (speed * step);
            if (!AmazonTerrainHeight.IsInRiver(next.x, next.z))
            {
                next.y = AmazonTerrainHeight.GetHeight(next.x, next.z);
                transform.position = next;
            }
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 9f * step);
        }

        void AnimateMonkey(float normSpeed)
        {
            _gaitPhase += step * Mathf.Lerp(2.4f, 8.5f, normSpeed) * 2f * Mathf.PI;
            if (bodyTransform != null && !imported)
            {
                float forageDip = State == MonkeyAIState.Forage ? -0.08f + Mathf.Sin(Time.time * 4f) * 0.04f : 0f;
                float hop = Mathf.Abs(Mathf.Sin(_gaitPhase)) * 0.08f * normSpeed;
                bodyTransform.localPosition = new Vector3(0f, 0.56f + hop + forageDip, 0f);
            }
            if (headTransform != null)
            {
                float lookYaw = State == MonkeyAIState.Forage ? Mathf.Sin(Time.time * 3f) * 24f : Mathf.Sin(Time.time * 1.4f) * 10f;
                headTransform.localRotation = Quaternion.Euler(State == MonkeyAIState.Forage ? 22f : 0f, lookYaw, 0f);
            }
            if (tailTransform != null)
            {
                tailTransform.localRotation = Quaternion.Euler(48f, Mathf.Sin(Time.time * 3.2f) * 18f, 0f);
            }
            if (limbs != null)
            {
                for (int i = 0; i < limbs.Length; i++)
                {
                    if (limbs[i] == null) continue;
                    float phase = (i % 2 == 0) ? 0f : Mathf.PI;
                    limbs[i].localRotation = Quaternion.Euler(Mathf.Sin(_gaitPhase + phase) * 32f * normSpeed, 0f, 0f);
                }
            }
        }

        void PickNextGoal()
        {
            _stateTimer = Random.Range(4f, 8f);
            Vector2 rnd = Random.insideUnitCircle * patrolRadius;
            Vector3 c = _homePos + new Vector3(rnd.x, 0f, rnd.y);
            _targetPos = !AmazonTerrainHeight.IsInRiver(c.x, c.z) ? c : _homePos;
        }
    }
}
