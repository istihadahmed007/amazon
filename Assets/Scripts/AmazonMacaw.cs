using System.Collections.Generic;
using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Vibrant Scarlet Macaw parrot soaring above the Amazon canopy & perching near landmarks,
    /// with smooth articulated wing flapping and take-off flight when players approach.
    /// </summary>
    public class AmazonMacaw : MonoBehaviour
    {
        public static readonly List<AmazonMacaw> All = new List<AmazonMacaw>();

        public bool startsPerched = false;
        public float orbitRadius = 18f;
        public float flightHeight = 14f;
        public float flightSpeed = 7.5f;

        public Transform leftWing;
        public Transform rightWing;
        public Transform headTransform;

        Vector3 _homeCenter;
        float _orbitAngle;
        float _flapPhase;
        bool _isFlying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            _homeCenter = transform.position;
            _orbitAngle = Random.Range(0f, Mathf.PI * 2f);
            _isFlying = !startsPerched;
        }

        void Update()
        {
            if (!_isFlying)
            {
                // Perched idle head look + take off if player walks within 7m
                if (headTransform != null)
                    headTransform.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.9f) * 28f, 0f);
                if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 0f, -68f);
                if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, 0f, 68f);

                if (PlayerSurvival.Instance != null &&
                    Vector3.Distance(PlayerSurvival.Instance.transform.position, transform.position) < 7.5f)
                {
                    _isFlying = true;
                    SurvivalAudio.Instance?.PlayPickup();
                }
                return;
            }

            float dt = Time.deltaTime;
            _orbitAngle += (flightSpeed / Mathf.Max(6f, orbitRadius)) * dt;
            float targetX = _homeCenter.x + Mathf.Cos(_orbitAngle) * orbitRadius;
            float targetZ = _homeCenter.z + Mathf.Sin(_orbitAngle) * orbitRadius;
            float groundY = AmazonTerrainHeight.GetHeight(targetX, targetZ);
            float targetY = groundY + flightHeight + Mathf.Sin(_orbitAngle * 2f) * 2.2f;

            Vector3 nextPos = new Vector3(targetX, targetY, targetZ);
            Vector3 moveDir = nextPos - transform.position;
            transform.position = Vector3.Lerp(transform.position, nextPos, 1f - Mathf.Exp(-3.5f * dt));

            if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion rot = Quaternion.LookRotation(moveDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot * Quaternion.Euler(0f, 0f, -14f), 4f * dt);
            }

            _flapPhase += dt * 11f;
            float flap = Mathf.Sin(_flapPhase) * 38f;
            if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 0f, flap);
            if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }
}
