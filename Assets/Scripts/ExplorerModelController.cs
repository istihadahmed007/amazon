using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Drives grounded walking/sprinting/breathing motion (and optional Mecanim Animator)
    /// on the realistic 3D Explorer character without double-transforming the root controller.
    /// </summary>
    public class ExplorerModelController : MonoBehaviour
    {
        public Transform modelRoot;

        Animator _animator;
        Vector3 _basePos;
        Quaternion _baseRot;
        float _stridePhase;
        float _blend;

        JungleRig rig;
        float crouch, airborne, reach, thrust;
        readonly float[] footLift = new float[2];
        public bool HasAvatar => rig != null && rig.Humanoid;
        public bool HasRig => rig != null;
        public Transform Hand => rig?.RightHand;
        public void Reach() => reach = .62f;

        void OnDestroy() => rig?.Release();

        void Awake()
        {
            if (modelRoot == null) modelRoot = transform;
            _basePos = modelRoot.localPosition;
            _baseRot = modelRoot.localRotation;
            _animator = modelRoot.GetComponentInChildren<Animator>();
            if (modelRoot != transform && (!_animator || !_animator.runtimeAnimatorController))
                rig = JungleRig.Bind(modelRoot, JungleRig.Species.Explorer);
        }

        void LateUpdate()
        {
            var p = PlayerSurvival.Instance;
            if (p == null || modelRoot == null) return;

            float normSpeed = p.NormalizedSpeed;
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetFloat("Speed", normSpeed, 0.12f, Time.deltaTime);
                return;
            }

            float targetBlend = normSpeed > 0.06f ? 1f : 0f;
            _blend = Mathf.MoveTowards(_blend, targetBlend, Time.deltaTime * 5f);
            float dt = Time.deltaTime;
            _stridePhase = p.StridePhase;
            if (rig != null)
            {
                Pose(p,dt);
                return;
            }

            float idleBreathe = Mathf.Sin(Time.time * 2.1f) * 0.012f * (1f - _blend);
            float stepBob = Mathf.Abs(Mathf.Sin(_stridePhase)) * 0.075f * normSpeed * _blend;
            float roll = Mathf.Sin(_stridePhase) * 2.8f * normSpeed * _blend;
            float lean = 7.5f * normSpeed * _blend;
            float yawTwist = Mathf.Cos(_stridePhase) * 3.8f * normSpeed * _blend;

            modelRoot.localPosition = _basePos + new Vector3(0f, idleBreathe + stepBob, 0f);
            modelRoot.localRotation = Quaternion.Euler(lean, yawTwist, roll) * _baseRot;
        }

        void Pose(PlayerSurvival p, float dt)
        {
            crouch = Mathf.MoveTowards(crouch,p.Sneaking ? 1 : 0,dt*5);
            airborne = Mathf.MoveTowards(airborne,p.Grounded || !GameLoop.Instance || GameLoop.Instance.State != RunState.Playing ? 0 : 1,dt*8);
            reach = Mathf.Max(0,reach-dt);
            float action = Mathf.Sin(reach/.62f*Mathf.PI);
            var combat = PlayerCombat.Instance;
            thrust = Mathf.MoveTowards(thrust,combat && combat.Attacking ? 1 : 0,dt*10);
            float fatigue = 1-Mathf.Clamp01(p.stamina/28);
            float breath = Mathf.Sin(Time.time*(2.1f+fatigue*1.7f));
            float phase = _stridePhase;
            float stride = _blend*(1-airborne);
            float swing = Mathf.Cos(phase)*stride;
            float bend = crouch*.86f + p.Landing*.54f + action*.3f;
            float lean = p.NormalizedSpeed*10 + bend*18 + fatigue*6 + action*14;
            float bob = Mathf.Abs(Mathf.Sin(phase))*stride*.035f;
            modelRoot.localPosition = _basePos + Vector3.up*(bob-.18f*bend-.008f*stride);
            modelRoot.localRotation = _baseRot;
            rig.Rotate(0,0,5*swing, p.health<30 ? 4*stride : 0);
            rig.Rotate(1,lean+breath*(1+fatigue),-10*swing,-2*swing);
            rig.Rotate(2,-lean*.55f);
            rig.Rotate(3,action*12,Mathf.Sin(Time.time*.72f)*6*(1-stride));
            float slope = 0;
            if (p.Grounded)
            {
                var pos = transform.position;
                var normal = AmazonTerrainHeight.GetNormal(pos.x,pos.z);
                slope = Mathf.Clamp(Vector3.Dot(normal,transform.forward)*57,-22,22);
            }
            for (int i=0; i<2; i++)
            {
                int k = 4+i*6;
                float side = i==0 ? 1 : -1;
                float lift = Mathf.Max(0,-side*Mathf.Sin(phase))*stride;
                float thigh = -side*swing*(20+18*p.NormalizedSpeed)-bend*35-lift*18-airborne*(i==0 ? 44 : 12);
                float knee = bend*72 + lift*(34+34*p.NormalizedSpeed) + airborne*47;
                // Shorten the leg on the uphill side. Ignore gaps and steep drop-offs.
                float rise = 0;
                if (p.Grounded)
                {
                    var foot = transform.TransformPoint(-side*.16f,0,side*swing*.35f);
                    float height = AmazonTerrainHeight.GetHeight(foot.x,foot.z)-transform.position.y;
                    if (height > 0 && height < .24f)
                        rise = Mathf.Acos(1-height/.71f)*Mathf.Rad2Deg*(1-lift);
                }
                footLift[i] = Mathf.MoveTowards(footLift[i],rise,dt*195);
                thigh -= footLift[i];
                knee += 2*footLift[i];
                rig.Rotate(k,thigh);
                rig.Rotate(k+1,knee);
                rig.Rotate(k+2,slope-thigh-knee+lift*18);
            }
            rig.Rotate(7,25*swing-35*action-15*airborne,0,-7);
            rig.Rotate(8,-12-40*action-18*stride);
            rig.Rotate(13,-13-6*swing-48*thrust,0,-6);
            rig.Rotate(14,-49+27*thrust);
            rig.Rotate(15,62+6*swing+21*thrust-lean,0,6);
        }
    }
}
