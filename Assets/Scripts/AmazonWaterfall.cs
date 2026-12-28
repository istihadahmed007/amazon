using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// 3D Amazon Waterfall controller: scrolls cascading water foam texture down the waterfall mesh,
    /// animates plunge pool foam ripples, drives rising mist particles, and plays spatialized 3D roar audio.
    /// </summary>
    public class AmazonWaterfall : MonoBehaviour
    {
        public Renderer waterfallRenderer;
        public Renderer foamCurtainRenderer;
        public Transform poolRippleRing;
        public float flowSpeed = 1.65f;

        Material _waterMatInstance;
        Material _foamMatInstance;
        AudioSource _roarSource;

        void Start()
        {
            if (waterfallRenderer != null) _waterMatInstance = waterfallRenderer.material;
            if (foamCurtainRenderer != null) _foamMatInstance = foamCurtainRenderer.material;

            CreateWaterfallAudio();
        }

        void Update()
        {
            float offset = (Time.time * flowSpeed) % 10f;
            if (_waterMatInstance != null && _waterMatInstance.HasProperty("_BaseMap"))
                _waterMatInstance.SetTextureOffset("_BaseMap", new Vector2(0f, offset));
            if (_foamMatInstance != null && _foamMatInstance.HasProperty("_BaseMap"))
                _foamMatInstance.SetTextureOffset("_BaseMap", new Vector2(Mathf.Sin(Time.time) * 0.04f, offset * 1.35f));

            if (poolRippleRing != null)
            {
                float s = 1f + Mathf.Sin(Time.time * 2.4f) * 0.08f;
                poolRippleRing.localScale = new Vector3(11.5f * s, 0.06f, 11.5f * s);
            }

            if (_roarSource != null && SurvivalAudio.Instance != null)
            {
                _roarSource.volume = 0.45f * SurvivalAudio.Instance.musicVolume;
            }
        }

        void CreateWaterfallAudio()
        {
            const int sr = 22050;
            int n = sr * 4;
            var data = new float[n];
            var rng = new System.Random(777);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 = lp1 * 0.88f + white * 0.12f;
                lp2 = lp2 * 0.96f + lp1 * 0.04f;
                float fade = 1f;
                int fLen = sr / 10;
                if (i < fLen) fade = (float)i / fLen;
                else if (i > n - fLen) fade = (float)(n - i) / fLen;
                data[i] = (lp1 * 0.45f + lp2 * 0.75f) * fade;
            }

            var clip = AudioClip.Create("WaterfallRoar", n, 1, sr, false);
            clip.SetData(data, 0);

            _roarSource = gameObject.AddComponent<AudioSource>();
            _roarSource.clip = clip;
            _roarSource.loop = true;
            _roarSource.spatialBlend = 1f;
            _roarSource.minDistance = 8f;
            _roarSource.maxDistance = 58f;
            _roarSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _roarSource.volume = 0.35f;
            _roarSource.Play();
        }
    }
}
