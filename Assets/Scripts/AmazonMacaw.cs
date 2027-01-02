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
        bool _isFlying, landing;
        public bool Flying => _isFlying;
        WildlifeClock clock;
        float awayTime;
        AnimationState flapClip;
        SkinnedMeshRenderer wings;
        int lastFrame, nextFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            _homeCenter = transform.position;
            _orbitAngle = Random.Range(0f, Mathf.PI * 2f);
            _isFlying = !startsPerched;
            var clip = GetComponentInChildren<Animation>();
            if (clip)
                foreach (AnimationState state in clip) { flapClip = state; break; }
            wings = GetComponentInChildren<SkinnedMeshRenderer>();
        }

        void Update()
        {
            if (!clock.Tick(transform,out float dt)) return;
            if (flapClip != null) flapClip.speed = _isFlying ? 1.35f : 0;
            else if (wings && wings.sharedMesh && wings.sharedMesh.blendShapeCount == 12)
            {
                float frame = _isFlying ? Mathf.Repeat(Time.time*30,12) : 0;
                wings.SetBlendShapeWeight(lastFrame,0);
                wings.SetBlendShapeWeight(nextFrame,0);
                lastFrame = (int)frame;
                nextFrame = (lastFrame+1)%12;
                wings.SetBlendShapeWeight(lastFrame,100*(1-frame+lastFrame));
                wings.SetBlendShapeWeight(nextFrame,100*(frame-lastFrame));
            }
            float distance = Vector3.Distance(PlayerSurvival.Instance.transform.position,_homeCenter);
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
                    awayTime = 0;
                    landing = false;
                }
                return;
            }

            awayTime += dt;
            _orbitAngle += (flightSpeed / Mathf.Max(6f, orbitRadius)) * dt;
            float targetX = _homeCenter.x + Mathf.Cos(_orbitAngle) * orbitRadius;
            float targetZ = _homeCenter.z + Mathf.Sin(_orbitAngle) * orbitRadius;
            float groundY = AmazonTerrainHeight.GetHeight(targetX, targetZ);
            float targetY = groundY + flightHeight + Mathf.Sin(_orbitAngle * 2f) * 2.2f;

            Vector3 nextPos = new Vector3(targetX, targetY, targetZ);
            if (distance < 9) landing = false;
            if (startsPerched && awayTime > 16 && distance > 13) landing = true;
            bool returning = landing;
            if (returning)
            {
                nextPos = _homeCenter;
                if (Vector3.Distance(transform.position,_homeCenter) < .22f)
                {
                    transform.position = _homeCenter;
                    transform.rotation = Quaternion.Euler(0,transform.eulerAngles.y,0);
                    _isFlying = false;
                    return;
                }
            }
            Vector3 moveDir = nextPos - transform.position;
            float speed = returning ? Mathf.Clamp(moveDir.magnitude*1.7f,1.2f,flightSpeed) : flightSpeed;
            Vector3 next = Vector3.MoveTowards(transform.position,nextPos,speed*dt);
            float clearance = returning ? Mathf.Clamp01(moveDir.magnitude/4) : 1;
            next.y = Mathf.Max(next.y,AmazonTerrainHeight.GetHeight(next.x,next.z)+clearance*.85f);
            transform.position = next;

            if (moveDir.sqrMagnitude > 0.001f)
            {
                float horizontal = Mathf.Sqrt(moveDir.x*moveDir.x+moveDir.z*moveDir.z);
                moveDir.y = Mathf.Clamp(moveDir.y,-horizontal*.65f,horizontal*.85f);
                if (moveDir.sqrMagnitude < .001f) return;
                Quaternion rot = Quaternion.LookRotation(moveDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot * Quaternion.Euler(0f, 0f, returning ? 0 : -14f), 4f * dt);
            }

            _flapPhase += dt * 11f;
            float flap = Mathf.Sin(_flapPhase) * 38f;
            if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 0f, flap);
            if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }
}
