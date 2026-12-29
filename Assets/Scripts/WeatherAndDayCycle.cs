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

        void Start()
        {
            if (sunLight == null) sunLight = RenderSettings.sun;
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
            // Keep lighting rich and legible even at dusk/night (stylized rainforest twilight, never pitch black)
            float sunWave = Mathf.Sin(timeOfDay * Mathf.PI * 2f); // +1 noon, -1 midnight
            float dayFactor = Mathf.Clamp01(sunWave * 0.65f + 0.55f);
            NightChillFactor = Mathf.Clamp01(1f - dayFactor);

            if (sunLight != null)
            {
                float elev = Mathf.Lerp(24f, 54f, dayFactor);
                float azimuth = Mathf.Lerp(-65f, 45f, timeOfDay);
                sunLight.transform.rotation = Quaternion.Euler(elev, azimuth, 0f);

                Color clearCol = Color.Lerp(Palette.SkyZenith, Palette.SunWarm, dayFactor);
                Color stormCol = Color.Lerp(clearCol, Palette.FogStorm, 0.55f);
                sunLight.color = Color.Lerp(clearCol, stormCol, RainIntensity);
                sunLight.intensity = Mathf.Lerp(0.85f, 1.55f, dayFactor) * Mathf.Lerp(1f, 0.65f, RainIntensity);
            }

            RenderSettings.fogColor = Color.Lerp(
                Color.Lerp(Palette.ShadowDeep, Palette.FogMist, dayFactor),
                Palette.FogStorm,
                RainIntensity * 0.72f);
            RenderSettings.fogDensity = Mathf.Lerp(0.0065f, 0.0145f, RainIntensity);

            RenderSettings.ambientSkyColor = Color.Lerp(Palette.ShadowDeep, Palette.SkyHorizon, 0.45f + dayFactor * 0.50f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Palette.ShadowDeep, Palette.FogMist, 0.48f + dayFactor * 0.42f);
            RenderSettings.ambientGroundColor = Color.Lerp(Palette.ShadowDeep, Palette.JungleFloor, 0.45f + dayFactor * 0.35f);
        }
    }
}
