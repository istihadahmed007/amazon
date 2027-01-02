using System;
using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Procedural synthesized audio system with Music/SFX gain layer (bound to Settings sliders),
    /// pause ducking (-6 dB), rainforest ambient bed, tropical rain bed, and gameplay SFX.
    /// </summary>
    public class SurvivalAudio : MonoBehaviour
    {
        public static SurvivalAudio Instance { get; private set; }

        [Range(0f, 1f)] public float musicVolume = 0.65f;
        [Range(0f, 1f)] public float sfxVolume = 0.8f;

        AudioSource _ambientSource;
        AudioSource _rainSource;
        AudioSource _riverSource;
        float _riverGain;
        AudioSource _sfxSource;
        AudioSource _uiSource;

        AudioClip _ambientClip;
        AudioClip _rainClip;
        AudioClip _pickupClip;
        AudioClip _chopClip;
        AudioClip _buildClip;
        AudioClip _footstepClip;
        AudioClip _hurtClip;
        AudioClip _milestoneClip;
        AudioClip _uiClickClip;

        float _rainIntensity;
        bool _isPaused;
        bool _isSheltered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _ambientSource = CreateSource("AmbientBed", loop: true, spatial: false);
            _rainSource = CreateSource("RainBed", loop: true, spatial: false);
            _sfxSource = CreateSource("GameplaySFX", loop: false, spatial: false);
            _uiSource = CreateSource("UISFX", loop: false, spatial: false);

            _riverSource = CreateSource("River current", loop: true, spatial: false);
            _riverSource.clip = CreateCurrent();
            _riverSource.Play();
            SynthesizeClips();
            _ambientSource.clip = _ambientClip;
            _ambientSource.Play();

            _rainSource.clip = _rainClip;
            _rainSource.Play();

            ApplyVolumes();
        }

        void OnEnable()
        {
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged += OnStateChanged;
        }

        void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
                GameLoop.Instance.StateChanged += OnStateChanged;
            }
        }

        void OnDestroy()
        {
            if (_riverSource && _riverSource.clip) Destroy(_riverSource.clip);
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged -= OnStateChanged;
        }

        void OnStateChanged(RunState s)
        {
            _isPaused = s == RunState.Paused;
            ApplyVolumes();
        }

        public void SetMusicVolume(float v)
        {
            musicVolume = Mathf.Clamp01(v);
            ApplyVolumes();
        }

        public void SetSfxVolume(float v)
        {
            sfxVolume = Mathf.Clamp01(v);
            ApplyVolumes();
        }

        public void SetEnvironmentState(float rainIntensity, bool sheltered)
        {
            _rainIntensity = Mathf.Clamp01(rainIntensity);
            _isSheltered = sheltered;
            if (PlayerSurvival.Instance)
            {
                Vector3 p = PlayerSurvival.Instance.transform.position;
                float bank = AmazonTerrainHeight.GetRiverSignedDistance(p.x,p.z);
                float gain = Mathf.InverseLerp(28,0,bank);
                _riverGain = Mathf.MoveTowards(_riverGain, gain*gain, Time.deltaTime);
            }
            ApplyVolumes();
        }

        public float EffectiveAmbientVolume => _ambientSource != null ? _ambientSource.volume : 0f;
        public float EffectiveSfxVolume => _sfxSource != null ? _sfxSource.volume : 0f;

        void ApplyVolumes()
        {
            float duck = _isPaused ? 0.5f : 1f; // -6 dB duck on pause
            float shelterMuffle = _isSheltered ? 0.55f : 1f;
            if (_ambientSource != null)
                _ambientSource.volume = 0.24f * musicVolume * duck * shelterMuffle;
            if (_riverSource)
                _riverSource.volume = _riverGain * sfxVolume * duck * shelterMuffle;
            if (_rainSource != null)
                _rainSource.volume = 0.30f * musicVolume * duck * _rainIntensity * (_isSheltered ? 0.45f : 1f);
            if (_sfxSource != null)
                _sfxSource.volume = 0.72f * sfxVolume;
            if (_uiSource != null)
                _uiSource.volume = 0.65f * sfxVolume;
        }

        public void PlayPickup()
        {
            if (_sfxSource == null || _pickupClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            _sfxSource.PlayOneShot(_pickupClip, 0.75f * sfxVolume);
        }

        public void PlayChop()
        {
            if (_sfxSource == null || _chopClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.88f, 1.12f);
            _sfxSource.PlayOneShot(_chopClip, 0.85f * sfxVolume);
        }

        public void PlayBuildSnap()
        {
            if (_sfxSource == null || _buildClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.95f, 1.06f);
            _sfxSource.PlayOneShot(_buildClip, 0.9f * sfxVolume);
        }

        public void PlayFootstep()
        {
            if (_sfxSource == null || _footstepClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.85f, 1.15f);
            _sfxSource.PlayOneShot(_footstepClip, 0.32f * sfxVolume);
        }

        public void PlayHurt()
        {
            if (_sfxSource == null || _hurtClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_hurtClip, 0.9f * sfxVolume);
        }

        public void PlayMilestone()
        {
            if (_uiSource == null || _milestoneClip == null) return;
            _uiSource.pitch = 1f;
            _uiSource.PlayOneShot(_milestoneClip, 0.85f * sfxVolume);
        }

        public void PlayUIClick()
        {
            if (_uiSource == null || _uiClickClip == null) return;
            _uiSource.pitch = UnityEngine.Random.Range(0.96f, 1.04f);
            _uiSource.PlayOneShot(_uiClickClip, 0.55f * sfxVolume);
        }

        AudioSource CreateSource(string label, bool loop, bool spatial)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = spatial ? 1f : 0f;
            return src;
        }

        void SynthesizeClips()
        {
            const int sr = 22050;
            _ambientClip = CreateRainforestBed(sr, 5.5f);
            _rainClip = CreateRainLoop(sr, 4.0f);
            _pickupClip = CreatePickupBlip(sr);
            _chopClip = CreateWoodThud(sr, 0.14f, 145f);
            _buildClip = CreateWoodThud(sr, 0.18f, 210f);
            _footstepClip = CreateWoodThud(sr, 0.07f, 95f);
            _hurtClip = CreateHurtThud(sr);
            _milestoneClip = CreateMilestoneTriad(sr);
            _uiClickClip = CreateUIClick(sr);
        }

        static AudioClip CreateRainforestBed(int sr, float dur)
        {
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            var rng = new System.Random(42);
            float brown = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.985f + white * 0.045f, -0.6f, 0.6f);
                float swell = 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI / dur);
                // Soft warm rainforest hum + gentle cicada harmonic shimmer
                float hum = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.035f * swell;
                float canopy = Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.012f * Mathf.Max(0f, Mathf.Sin(t * 3.1f));
                data[i] = (brown * 0.55f + hum + canopy) * LoopEnvelope(i, n, sr / 10);
            }
            var clip = AudioClip.Create("RainforestBed", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip CreateCurrent()
        {
            const int rate = 22050, count = rate * 6;
            var samples = new float[count];
            var rng = new System.Random(521);
            float rush = 0, undertow = 0;
            for (int i = 0; i < count; i++)
            {
                float noise = (float)rng.NextDouble()*2 - 1;
                rush += .23f*(noise-rush);
                undertow += .026f*(rush-undertow);
                float phase = 2*Mathf.PI*i/count;
                samples[i] = (undertow*1.25f + rush*(.27f+.09f*Mathf.Sin(phase*3))) *
                    LoopEnvelope(i,count,rate/60);
            }
            var clip = AudioClip.Create("River current",count,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        static AudioClip CreateRainLoop(int sr, float dur)
        {
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            var rng = new System.Random(99);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.82f + white * 0.18f;
                data[i] = lp * 0.65f * LoopEnvelope(i, n, sr / 12);
            }
            var clip = AudioClip.Create("RainLoop", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip CreatePickupBlip(int sr)
        {
            float dur = 0.11f;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float freq = Mathf.Lerp(880f, 1320f, p);
                phase += 2f * Mathf.PI * freq / sr;
                float env = FadeEnvelope(i, n, sr) * (1f - p * 0.7f);
                data[i] = Mathf.Sin(phase) * 0.5f * env;
            }
            var clip = AudioClip.Create("PickupBlip", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip CreateWoodThud(int sr, float dur, float baseFreq)
        {
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            var rng = new System.Random((int)baseFreq);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float p = (float)i / n;
                float freq = Mathf.Lerp(baseFreq * 1.4f, baseFreq * 0.55f, p);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * (1f - p);
                float env = FadeEnvelope(i, n, sr) * Mathf.Exp(-p * 5.2f);
                data[i] = (tone * 0.7f + noise * 0.3f) * 0.65f * env;
            }
            var clip = AudioClip.Create("WoodThud_" + baseFreq, n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip CreateHurtThud(int sr)
        {
            float dur = 0.22f;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float p = (float)i / n;
                float freq = Mathf.Lerp(180f, 68f, p);
                float env = FadeEnvelope(i, n, sr) * Mathf.Exp(-p * 3.5f);
                data[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * freq * t) * 1.3f, -1f, 1f) * 0.65f * env;
            }
            var clip = AudioClip.Create("HurtThud", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip CreateMilestoneTriad(int sr)
        {
            float dur = 0.52f;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            float[] notes = { 523.25f, 659.25f, 783.99f };
            float noteStep = 0.12f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float sample = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float local = t - k * noteStep;
                    if (local >= 0f && local < 0.28f)
                    {
                        float env = Mathf.Sin(Mathf.Clamp01(local / 0.015f) * Mathf.PI * 0.5f) * Mathf.Exp(-local * 5.5f);
                        sample += (Mathf.Sin(2f * Mathf.PI * notes[k] * local) * 0.75f +
                                   Mathf.Sin(4f * Mathf.PI * notes[k] * local) * 0.25f) * env;
                    }
                }
                data[i] = Mathf.Clamp(sample * 0.45f, -0.95f, 0.95f) * FadeEnvelope(i, n, sr);
            }
            var clip = AudioClip.Create("MilestoneTriad", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip CreateUIClick(int sr)
        {
            int n = Mathf.RoundToInt(sr * 0.024f);
            var data = new float[n];
            var rng = new System.Random(7);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.55f + white * 0.45f;
                float env = FadeEnvelope(i, n, sr) * (1f - p);
                data[i] = lp * 0.5f * env;
            }
            var clip = AudioClip.Create("UIClick", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float FadeEnvelope(int i, int total, int sr)
        {
            int fade = Mathf.Max(1, Mathf.RoundToInt(sr * 0.005f));
            if (i < fade) return (float)i / fade;
            if (i > total - fade) return (float)(total - i) / fade;
            return 1f;
        }

        static float LoopEnvelope(int i, int total, int fade)
        {
            if (i < fade) return (float)i / fade;
            if (i > total - fade) return (float)(total - i) / fade;
            return 1f;
        }
    }
}
