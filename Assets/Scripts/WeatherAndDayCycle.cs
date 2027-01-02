using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Dynamic Amazon rainforest day/night cycle and periodic tropical rainstorms.
    /// Shifts sunlight, fog, ambient light, and triggers rain particles + chill pressure.
    /// </summary>
    public class WeatherAndDayCycle : MonoBehaviour
    {
        public static WeatherAndDayCycle Instance { get; private set; }

        public Light sunLight;
        public float cycleSeconds = 180f;

        [Range(0f, 1f)] public float timeOfDay = 0.28f; // Warm golden morning start
        public float RainIntensity { get; private set; }
        public bool IsStorming => RainIntensity > 0.35f;
        public float NightChillFactor { get; private set; }
        public string WeatherLabel => IsStorming ? "TROPICAL STORM" : (NightChillFactor > 0.3f ? "JUNGLE NIGHT" : "SUNLIT CANOPY");

        float _stormTimer = 85f;
        float _stormDuration;
        bool _stormActive;
        bool _announcedStorm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
        }

        [Tooltip("Build legacy procedural models when GLB realistic models are not present.")]
        public bool enhancedModels = false;
        RainforestModels models;

        void OnDestroy()
        {
            models?.Dispose();
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (sunLight == null) sunLight = RenderSettings.sun;
            if (enhancedModels)
            {
                models = new RainforestModels();
                models.Install();
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            if (sunLight) sunLight.shadows = LightShadows.Hard;
            ApplyAtmosphere();
        }

        void Update()
        {
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Playing)
            {
                timeOfDay = (timeOfDay + Time.deltaTime / Mathf.Max(45f, cycleSeconds)) % 1f;

                if (_stormActive)
                {
                    _stormDuration -= Time.deltaTime;
                    if (_stormDuration <= 0f)
                    {
                        _stormActive = false;
                        _announcedStorm = false;
                        _stormTimer = UnityEngine.Random.Range(55f, 80f);
                        GameLoop.Instance?.PostToast("The tropical rainstorm is clearing.", Palette.SunWarm);
                    }
                }
                else
                {
                    _stormTimer -= Time.deltaTime;
                    if (_stormTimer <= 0f)
                    {
                        _stormActive = true;
                        _stormDuration = 34f;
                        if (!_announcedStorm)
                        {
                            _announcedStorm = true;
                            GameLoop.Instance?.PostToast("Tropical rainstorm incoming! Take shelter inside your house!", Palette.RiverFoam);
                        }
                    }
                }
            }

            float targetRain = _stormActive ? 1f : 0f;
            RainIntensity = Mathf.MoveTowards(RainIntensity, targetRain, Time.deltaTime * 0.25f);
            SurvivalVFX.Instance?.SetRainIntensity(RainIntensity);

            ApplyAtmosphere();
        }

        public void TriggerStormNow(float duration = 30f)
        {
            _stormActive = true;
            _stormDuration = duration;
        }

        public void ClearStormAndAdvanceMorning()
        {
            _stormActive = false;
            _announcedStorm = false;
            _stormTimer = 65f;
            RainIntensity = 0f;
            timeOfDay = 0.26f;
            SurvivalVFX.Instance?.SetRainIntensity(0f);
            ApplyAtmosphere();
        }

        void ApplyAtmosphere()
        {
            float phase = timeOfDay * Mathf.PI * 2f;
            float wave = Mathf.Sin(phase);
            float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.18f, .28f, wave));
            float high = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(wave));
            NightChillFactor = 1f - Mathf.Clamp01(wave * .65f + .55f);
            float rain = RainIntensity;
            if (sunLight)
            {
                float elevation = 8f + 57f * Mathf.Abs(wave);
                sunLight.transform.rotation = Quaternion.Euler(elevation, timeOfDay * 360f - 128f, 0);
                Color direct = Color.Lerp(new Color(1f,.64f,.38f), new Color(1f,.956f,.84f), high);
                direct = Color.Lerp(new Color(.49f,.65f,.93f), direct, day);
                sunLight.color = Color.Lerp(direct, new Color(.75f,.84f,.89f), rain*.63f);
                sunLight.intensity = Mathf.Lerp(.29f, .82f+high*.84f, day) * (1f-.65f*rain);
                sunLight.shadowStrength = Mathf.Lerp(.38f,.76f,day) * (1f-.58f*rain);
            }

            Color horizon = Color.Lerp(new Color(.82f,.63f,.47f), new Color(.65f,.77f,.74f), high);
            Color mist = Color.Lerp(new Color(.082f,.125f,.19f), horizon, day);
            RenderSettings.fogColor = Color.Lerp(mist, new Color(.48f,.58f,.61f)*(.3f+.7f*day),rain);
            // Fade the far plane into the mist even at the 80 m clip distance.
            float distance = CameraRigController.Instance && CameraRigController.Instance.gameplayCam
                ? CameraRigController.Instance.gameplayCam.Lens.FarClipPlane : 300f;
            float mistFloor = 1.65f / Mathf.Max(1, distance);
            RenderSettings.fogDensity = Mathf.Max(mistFloor, .007f + .0025f*(1f-high)) + .006f*rain;
            // A cool canopy bounce keeps the shaded ground distinct from the sunlit horizon.
            Color bounce = Color.Lerp(new Color(.075f,.105f,.145f),new Color(.42f,.51f,.39f),day);
            bounce *= 1-.32f*rain;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(.14f,.19f,.29f), new Color(.68f,.78f,.89f),day)*(1f-.22f*rain);
            RenderSettings.ambientEquatorColor = Color.Lerp(bounce,horizon,.18f*day);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(.06f,.075f,.065f), new Color(.26f,.29f,.20f),day);
        }
    }
}
