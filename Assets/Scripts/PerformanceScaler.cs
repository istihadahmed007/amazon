using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;
using Unity.Profiling;

namespace AmazonSurvival
{
    public enum GraphicsPreset { Low, Medium, High }

    public class PerformanceScaler : MonoBehaviour
    {
        public static PerformanceScaler Instance { get; private set; }
        public GraphicsPreset CurrentPreset { get; private set; }
        public bool ShowFpsCounter { get; set; }
        public float SmoothedFps { get; private set; }
        public string GpuSummary { get; private set; }
        public string Report { get; private set; } = "Sampling...";
        public string PresetDisplayName => CurrentPreset switch
        {
            GraphicsPreset.Low => "LOW",
            GraphicsPreset.Medium => "MEDIUM",
            _ => "HIGH"
        };

        readonly FrameWindow window = new FrameWindow(300);
        readonly FrameTiming[] timings = new FrameTiming[1];
        ProfilerRecorder draws, batches, triangles, gc, graphics;
        float refresh, overload, cooldown;
        bool adaptive;
        UniversalRenderPipelineAsset pipeline;
        RenderPipelineAsset previous;
        Renderer river;
        MaterialPropertyBlock water;
        RainforestModels jungle;
        readonly System.Collections.Generic.List<(Renderer[] meshes, int rank)> plants = new();
        RealisticWildlifeAnimator[] animals;
        Capybara[] herd;
        public int WildlifeCount => animals.Length + (herd?.Length ?? 0);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            if (Instance && Instance != this) { enabled = false; return; }
            Instance = this;
            string gpu = SystemInfo.graphicsDeviceName ?? "Unknown";
            int memory = SystemInfo.graphicsMemorySize;
            GpuSummary = $"{gpu} ({memory}MB)";
            bool basic = memory <= 1536 || gpu.IndexOf("Intel", System.StringComparison.OrdinalIgnoreCase) >= 0;
            CurrentPreset = (GraphicsPreset)Mathf.Clamp(PlayerPrefs.GetInt("Amazon_GraphicsPreset", basic ? 0 : 1), 0, 2);
            adaptive = PlayerPrefs.GetInt("Amazon_Adaptive", 0) != 0;
        }

        void Start()
        {
            previous = QualitySettings.renderPipeline;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset source)
            {
                pipeline = Instantiate(source);
                QualitySettings.renderPipeline = pipeline;
            }
            animals = FindObjectsByType<RealisticWildlifeAnimator>();
            const string prefix = "TropicalPlant_";
            var forest = GameObject.Find("RainforestFlora");
            if (forest)
            {
                jungle = new RainforestModels();
                jungle.InstallJungle(forest.transform, Terrain.activeTerrain);
                herd = jungle.PopulateBanks(forest.transform);
                foreach (Transform plant in forest.transform)
                {
                    string name = plant.name;
                    if (name.StartsWith(prefix, System.StringComparison.Ordinal) &&
                        int.TryParse(name.Substring(prefix.Length), out int id))
                        plants.Add((plant.GetComponentsInChildren<Renderer>(true), id));
                }
                // Stable ordering gives nested tiers without altering colliders.
                plants.Sort((a, b) => ((a.rank * 37) % 241).CompareTo((b.rank * 37) % 241));
            }
            river = GameObject.Find("AmazonRiverSurface")?.GetComponent<Renderer>();
            if (river && river.sharedMaterial && river.sharedMaterial.HasProperty("_WaterTier"))
            {
                water = new MaterialPropertyBlock();
                river.GetPropertyBlock(water);
            }
            ApplyPreset(CurrentPreset, false);
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            jungle?.Dispose();
            if (pipeline && QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = previous;
            if (pipeline) Destroy(pipeline);
            Instance = null;
        }

        void OnEnable()
        {
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            graphics = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");
        }

        void OnDisable()
        {
            draws.Dispose();
            batches.Dispose();
            triangles.Dispose();
            gc.Dispose();
            graphics.Dispose();
        }

        static string Counter(ProfilerRecorder r, long unit = 1) =>
            r.Valid && r.Count > 0 ? (r.LastValue / unit).ToString() : "n/a";

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame)
            {
                ShowFpsCounter = !ShowFpsCounter;
                window.Reset();
            }
            if (kb != null && kb.f4Key.wasPressedThisFrame && pipeline)
            {
                adaptive = !adaptive;
                PlayerPrefs.SetInt("Amazon_Adaptive", adaptive ? 1 : 0);
                pipeline.renderScale = 1;
                overload = 0;
                ShowFpsCounter = true;
            }
            if (river && water != null && CurrentPreset != GraphicsPreset.Low)
            {
                var weather = WeatherAndDayCycle.Instance;
                var player = PlayerSurvival.Instance;
                water.SetFloat("_Rain", weather ? weather.RainIntensity : 0);
                if (player)
                {
                    Vector3 p = player.transform.position;
                    bool wading = AmazonTerrainHeight.IsInRiver(p.x, p.z) && p.y < AmazonTerrainHeight.WaterLevel + .4f;
                    water.SetVector("_Wader", new Vector4(p.x, p.z, wading ? player.NormalizedSpeed : 0, 0));
                }
                river.SetPropertyBlock(water);
            }
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            float dt = Time.unscaledDeltaTime;
            if (adaptive && pipeline)
            {
                float budget = 1f / Application.targetFrameRate;
                cooldown -= dt;
                if (dt > budget * 1.12f) overload += Mathf.Min(dt, .1f);
                else if (dt < budget * 1.05f) overload = Mathf.Max(0, overload - dt);
                if (overload >= 3 && cooldown <= 0 && pipeline.renderScale > .7f)
                {
                    pipeline.renderScale = Mathf.Max(.7f, pipeline.renderScale - .1f);
                    overload = 0;
                    cooldown = 8;
                }
            }
            if (!ShowFpsCounter) return;
            FrameTimingManager.CaptureFrameTimings();
            window.Add(dt);
            refresh += dt;
            if (refresh < .5f) return;
            refresh = 0;
            window.Measure();
            SmoothedFps = 1000f / window.MeanMs;
            bool timed = FrameTimingManager.GetLatestTimings(1, timings) > 0;
            string Timing(double ms) => timed && ms > 0 ? ms.ToString("F1") : "n/a";
            long ram = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20;
            int active = 0;
            foreach (var animal in animals)
                if (animal && animal.Active) active++;
            if (herd != null)
                foreach (var animal in herd)
                    if (animal && animal.isActiveAndEnabled && animal.health.IsAlive) active++;
            Report = $"{PresetDisplayName}  {SmoothedFps:F1} FPS   {window.MeanMs:F1} ms   1% {window.LowFps:F1} FPS\n" +
                $"CPU {Timing(timings[0].cpuFrameTime)}   GPU {Timing(timings[0].gpuFrameTime)} ms\n" +
                $"Unity {ram} MB   Gfx {Counter(graphics,1048576)} MB\n" +
                $"Draws {Counter(draws)}   Batches {Counter(batches)}\n" +
                $"Tris {Counter(triangles)}   GC {Counter(gc)} B\n" +
                $"Wildlife {active}   F4 Auto {(adaptive ? "ON" : "OFF")}   Scale {(pipeline ? pipeline.renderScale : 1):P0}";
        }

        public void CyclePreset() => ApplyPreset((GraphicsPreset)(((int)CurrentPreset + 1) % 3));

        public void ApplyPreset(GraphicsPreset preset, bool savePref = true)
        {
            CurrentPreset = preset;
            if (savePref)
            {
                PlayerPrefs.SetInt("Amazon_GraphicsPreset", (int)preset);
                PlayerPrefs.Save();
            }
            bool low = preset == GraphicsPreset.Low, high = preset == GraphicsPreset.High;
            int height = low ? 540 : high ? 1080 : 720;
            float distance = low ? 80 : high ? 300 : 150;
            float density = low ? .25f : high ? 1f : .6f;
            if (!Application.isEditor && Application.platform == RuntimePlatform.WindowsPlayer)
                Screen.SetResolution(height * 16 / 9, height, FullScreenMode.Windowed);
            Application.targetFrameRate = high ? 60 : 30;
            QualitySettings.vSyncCount = 0;
            QualitySettings.globalTextureMipmapLimit = 2 - (int)preset;
            QualitySettings.lodBias = low ? .65f : high ? 1.4f : 1;
            overload = cooldown = 0;
            if (pipeline)
            {
                pipeline.renderScale = 1;
                pipeline.shadowDistance = low ? 0 : high ? 100 : 45;
                pipeline.shadowCascadeCount = low ? 1 : high ? 4 : 2;
                pipeline.msaaSampleCount = high ? 4 : 1;
            }
            CameraRigController.Instance?.SetViewDistance(distance);
            var camera = Camera.main;
            if (camera)
            {
                camera.farClipPlane = distance;
                var data = camera.GetUniversalAdditionalCameraData();
                data.requiresDepthTexture = !low;
                data.renderPostProcessing = !low;
                data.antialiasing = preset == GraphicsPreset.Medium ?
                    AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            }
            var terrain = Terrain.activeTerrain;
            if (terrain)
            {
                terrain.drawInstanced = true;
                terrain.heightmapPixelError = low ? 12 : high ? 3 : 7;
                terrain.detailObjectDistance = distance * .5f;
                terrain.detailObjectDensity = density;
                terrain.basemapDistance = distance;
            }
            if (river && water != null)
            {
                water.SetFloat("_WaterTier", (int)preset);
                river.SetPropertyBlock(water);
            }
            window.Reset();
            int visible = Mathf.RoundToInt(plants.Count * density);
            for (int i = 0; i < plants.Count; i++)
            {
                foreach (var mesh in plants[i].meshes)
                    if (mesh) mesh.forceRenderingOff = i >= visible;
            }
        }
    }
}
