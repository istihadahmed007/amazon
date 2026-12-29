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

        void Start()
        {
            if (modelRoot == null) modelRoot = transform;
            _basePos = modelRoot.localPosition;
            _baseRot = modelRoot.localRotation;
            _animator = GetComponentInChildren<Animator>();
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
            _stridePhase += dt * Mathf.Lerp(2.2f, 10.5f, normSpeed);

            float idleBreathe = Mathf.Sin(Time.time * 2.1f) * 0.012f * (1f - _blend);
            float stepBob = Mathf.Abs(Mathf.Sin(_stridePhase)) * 0.075f * normSpeed * _blend;
            float roll = Mathf.Sin(_stridePhase) * 2.8f * normSpeed * _blend;
            float lean = 7.5f * normSpeed * _blend;
            float yawTwist = Mathf.Cos(_stridePhase) * 3.8f * normSpeed * _blend;

            modelRoot.localPosition = _basePos + new Vector3(0f, idleBreathe + stepBob, 0f);
            modelRoot.localRotation = Quaternion.Euler(lean, yawTwist, roll) * _baseRot;
        }
    }
}
