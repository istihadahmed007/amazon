using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AmazonSurvival
{
    public enum GraphicsPreset
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    /// <summary>
    /// Low-end PC performance controller & scalable graphics preset manager.
    /// Automatically detects integrated GPUs (e.g., Intel HD Graphics) and selects an optimized
    /// preset to maintain responsive frame rates while allowing live Low/Medium/High switching.
    /// </summary>
    public class PerformanceScaler : MonoBehaviour
    {
        public static PerformanceScaler Instance { get; private set; }

        public GraphicsPreset CurrentPreset { get; private set; } = GraphicsPreset.Medium;
        public bool ShowFpsCounter { get; set; } = true;
        public float SmoothedFps { get; private set; } = 60f;
        public string GpuSummary { get; private set; } = "";

        float _fpsAccum;
        int _fpsFrames;
        float _fpsTimer;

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

            string gpu = SystemInfo.graphicsDeviceName ?? "Unknown GPU";
            int vram = SystemInfo.graphicsMemorySize;
            GpuSummary = $"{gpu} ({vram}MB)";

            bool isLowEndGpu = gpu.IndexOf("Intel", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                               gpu.IndexOf("HD Graphics", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                               gpu.IndexOf("UHD", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                               vram <= 1536;

            int savedPreset = PlayerPrefs.GetInt("Amazon_GraphicsPreset", isLowEndGpu ? 0 : 1);
            ApplyPreset((GraphicsPreset)Mathf.Clamp(savedPreset, 0, 2), savePref: false);
        }

        void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.f3Key.wasPressedThisFrame)
            {
                ShowFpsCounter = !ShowFpsCounter;
            }

            _fpsAccum += Time.unscaledDeltaTime;
            _fpsFrames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.35f)
            {
                SmoothedFps = _fpsAccum > 0.0001f ? _fpsFrames / _fpsAccum : 60f;
                _fpsAccum = 0f;
                _fpsFrames = 0;
                _fpsTimer = 0f;
            }
        }

        public void CyclePreset()
        {
            int next = ((int)CurrentPreset + 1) % 3;
            ApplyPreset((GraphicsPreset)next, savePref: true);
        }

        public void ApplyPreset(GraphicsPreset preset, bool savePref = true)
        {
            CurrentPreset = preset;
            if (savePref)
            {
                PlayerPrefs.SetInt("Amazon_GraphicsPreset", (int)preset);
                PlayerPrefs.Save();
            }

            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var cam = Camera.main;
            var sun = RenderSettings.sun;

            switch (preset)
            {
                case GraphicsPreset.Low:
                    QualitySettings.lodBias = 0.72f;
                    QualitySettings.shadowCascades = 1;
                    if (urp != null)
                    {
                        urp.renderScale = 0.85f;
                        urp.shadowDistance = 52f;
                        urp.msaaSampleCount = 1;
                    }
                    if (cam != null) cam.farClipPlane = 260f;
                    if (sun != null) sun.shadows = LightShadows.Hard;
                    break;

                case GraphicsPreset.Medium:
                    QualitySettings.lodBias = 1.0f;
                    QualitySettings.shadowCascades = 2;
                    if (urp != null)
                    {
                        urp.renderScale = 0.92f;
                        urp.shadowDistance = 95f;
                        urp.msaaSampleCount = 2;
                    }
                    if (cam != null) cam.farClipPlane = 380f;
                    if (sun != null) sun.shadows = LightShadows.Soft;
                    break;

                case GraphicsPreset.High:
                    QualitySettings.lodBias = 1.4f;
                    QualitySettings.shadowCascades = 4;
                    if (urp != null)
                    {
                        urp.renderScale = 1.0f;
                        urp.shadowDistance = 150f;
                        urp.msaaSampleCount = 4;
                    }
                    if (cam != null) cam.farClipPlane = 550f;
                    if (sun != null) sun.shadows = LightShadows.Soft;
                    break;
            }
        }

        public string PresetDisplayName => CurrentPreset switch
        {
            GraphicsPreset.Low => "LOW (iGPU 60 FPS)",
            GraphicsPreset.Medium => "MEDIUM (BALANCED)",
            _ => "HIGH (FULL DETAIL)"
        };
    }
}
