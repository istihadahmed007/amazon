using UnityEngine;

namespace AmazonSurvival
{
    public enum WildlifeMotionStyle
    {
        Feline = 0,
        Crocodilian = 1,
        Serpent = 2,
        Primate = 3,
        SoaringBird = 4
    }

    /// <summary>
    /// Adds lifelike breathing, stride bob/banking, sinusoidal slither sway, terrain-normal alignment,
    /// and embedded glTF clip playback to realistic 3D wildlife models without needing external rigs.
    /// </summary>
    public class RealisticWildlifeAnimator : MonoBehaviour
    {
        public WildlifeMotionStyle style = WildlifeMotionStyle.Feline;
        public Transform modelRoot;
        public float baseYOffset = 0f;

        Vector3 _prevPos;
        Vector3 _baseLocalPos;
        Quaternion _baseLocalRot;
        float _phase;
        Animation _legacyAnim;

        void Start()
        {
            if (modelRoot == null) modelRoot = transform;
            _prevPos = transform.position;
            _baseLocalPos = modelRoot.localPosition;
            _baseLocalRot = modelRoot.localRotation;
            _phase = Random.Range(0f, Mathf.PI * 2f);

            _legacyAnim = GetComponentInChildren<Animation>();
            if (_legacyAnim != null)
            {
                _legacyAnim.wrapMode = WrapMode.Loop;
                foreach (AnimationState st in _legacyAnim)
                {
                    st.wrapMode = WrapMode.Loop;
                    st.speed = style == WildlifeMotionStyle.SoaringBird ? 1.35f : 1.0f;
                    _legacyAnim.Play(st.name);
                    break;
                }
            }
        }

        void LateUpdate()
        {
            if (modelRoot == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 delta = transform.position - _prevPos;
            delta.y = 0f;
            float speed = delta.magnitude / dt;
            _prevPos = transform.position;

            float moveFactor = Mathf.Clamp01(speed / 4.5f);
            _phase += dt * Mathf.Lerp(2.1f, style == WildlifeMotionStyle.Primate ? 11.5f : 8.2f, moveFactor);

            // Ground slope alignment for terrestrial wildlife
            Quaternion slopeRot = Quaternion.identity;
            if (style != WildlifeMotionStyle.SoaringBird)
            {
                Vector3 n = AmazonTerrainHeight.GetNormal(transform.position.x, transform.position.z);
                Vector3 localN = transform.InverseTransformDirection(n);
                slopeRot = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, localN, 0.65f));
            }

            float bobY = 0f;
            float pitch = 0f;
            float roll = 0f;
            float yawSway = 0f;
            Vector3 breathScale = Vector3.one;

            switch (style)
            {
                case WildlifeMotionStyle.Feline:
                    bobY = Mathf.Abs(Mathf.Sin(_phase)) * 0.14f * moveFactor;
                    pitch = Mathf.Cos(_phase) * 7.5f * moveFactor;
                    roll = Mathf.Sin(_phase * 0.5f) * 3.5f * moveFactor;
                    breathScale = new Vector3(1f, 1f + Mathf.Sin(Time.time * 2.2f) * 0.018f, 1f);
                    break;

                case WildlifeMotionStyle.Crocodilian:
                    yawSway = Mathf.Sin(_phase) * Mathf.Lerp(2.5f, 11f, moveFactor);
                    roll = Mathf.Cos(_phase) * 3.2f * moveFactor;
                    bobY = Mathf.Sin(_phase * 2f) * 0.03f * moveFactor;
                    break;

                case WildlifeMotionStyle.Serpent:
                    yawSway = Mathf.Sin(_phase * 1.25f) * Mathf.Lerp(5f, 18f, moveFactor);
                    bobY = Mathf.Sin(_phase * 0.9f) * 0.025f;
                    breathScale = new Vector3(1f + Mathf.Sin(_phase * 1.25f) * 0.04f, 1f, 1f - Mathf.Sin(_phase * 1.25f) * 0.03f);
                    break;

                case WildlifeMotionStyle.Primate:
                    bobY = Mathf.Abs(Mathf.Sin(_phase)) * 0.24f * moveFactor;
                    pitch = Mathf.Sin(_phase) * 10f * moveFactor + (1f - moveFactor) * Mathf.Sin(Time.time * 1.7f) * 4f;
                    roll = Mathf.Cos(_phase * 0.5f) * 5f * moveFactor;
                    break;

                case WildlifeMotionStyle.SoaringBird:
                    bobY = Mathf.Sin(_phase * 1.4f) * 0.16f;
                    roll = Mathf.Sin(_phase * 0.7f) * 12f;
                    break;
            }

            modelRoot.localPosition = _baseLocalPos + new Vector3(0f, baseYOffset + bobY, 0f);
            modelRoot.localRotation = slopeRot * Quaternion.Euler(pitch, yawSway, roll) * _baseLocalRot;
            modelRoot.localScale = Vector3.Scale(Vector3.one, breathScale);
        }
    }
}
