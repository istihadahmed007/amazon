using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AmazonSurvival
{
    // This component lives only in the benchmark entry scene.
    public sealed class AmazonBenchmark : MonoBehaviour
    {
        public static bool Running { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Running = false;

        static bool CheckJungle()
        {
            var forest = GameObject.Find("RainforestFlora");
            var river = GameObject.Find("AmazonRiverSurface")?.GetComponent<Renderer>();
            if (!forest || !river || !river.sharedMaterial ||
                river.sharedMaterial.shader.name != "Amazon/River Current" ||
                !river.sharedMaterial.shader.isSupported) return false;
            var floor = forest.transform.Find("Spawn forest floor");
            if (!floor || floor.childCount != 25) return false;
            int plants = 0, trees = 0;
            foreach (Transform root in forest.transform)
            {
                bool plant = root.name.StartsWith("TropicalPlant_");
                if (!plant && !root.name.StartsWith("HeroTree_")) continue;
                if (!root.TryGetComponent<LODGroup>(out var group) || group.lodCount != 2) return false;
                var levels = group.GetLODs();
                if (levels[0].screenRelativeTransitionHeight <= levels[1].screenRelativeTransitionHeight ||
                    levels[1].renderers.Length == 0 || !levels[1].renderers[0]) return false;
                if (plant)
                {
                    var mesh = levels[1].renderers[0].GetComponent<MeshFilter>().sharedMesh;
                    if (mesh.GetIndexCount(0) > 300 * 3 || mesh.vertexCount == 0) return false;
                    plants++;
                }
                else trees++;
            }
            Debug.Log($"Jungle checks: {trees} trees, {plants} plants, {floor.childCount} ground cells.");
            return trees > 0 && plants > 0;
        }

        static bool CheckWildlife(PlayerSurvival player, PerformanceScaler scaler)
        {
            var explorer = player.GetComponent<ExplorerModelController>();
            if (!explorer || !explorer.HasRig || !explorer.HasAvatar || !explorer.Hand)
            {
                Debug.LogError("Explorer skin, right hand or Humanoid avatar missing");
                return false;
            }
            int cats = 0, caimans = 0;
            foreach (var animal in FindObjectsByType<RealisticWildlifeAnimator>())
            {
                if (!animal.Articulated) continue;
                if (animal.style == WildlifeMotionStyle.Feline) cats++;
                if (animal.style == WildlifeMotionStyle.Crocodilian) caimans++;
            }
            var herd = FindObjectsByType<Capybara>();
            foreach (var member in herd)
                if (!member.head || !member.trunk || !member.health || member.family.Length != 3 ||
                    !WildlifeHealth.All.Contains(member.health)) return false;
            Debug.Log($"Wildlife: {cats} articulated jaguars, {caimans} articulated caimans, " +
                $"{AmazonMacaw.All.Count} macaws, {herd.Length} capybaras.");
            return cats == 7 && caimans == 7 && AmazonMacaw.All.Count == 10 &&
                herd.Length == 6 && scaler.WildlifeCount == 48;
        }

        IEnumerator Start()
        {
            Running = true;
            DontDestroyOnLoad(gameObject);
            yield return SceneManager.LoadSceneAsync("AmazonSurvival");
            yield return null;
            var loop = GameLoop.Instance;
            var player = PlayerSurvival.Instance;
            var rig = CameraRigController.Instance;
            var camera = Camera.main;
            var scaler = PerformanceScaler.Instance;
            if (!loop || !player || !rig || !rig.cameraPivot || !camera || !scaler)
            {
                Debug.LogError("Benchmark failed: missing scene dependencies.");
                yield break;
            }
            if (!CheckJungle())
            {
                Debug.LogError("Benchmark failed: check river shader, ground cells and foliage LODs.");
                yield break;
            }
            if (!CheckWildlife(player,scaler))
            {
                Debug.LogError("Benchmark failed: verify model read access and wildlife population.");
                yield break;
            }
            scaler.ShowFpsCounter = false;
            loop.StartRun();
            player.SetDebugInput(Vector2.zero);
            yield return new WaitForSecondsRealtime(4);
            var start = player.transform.position;
            var eye = camera.transform.position;
            var frames = new FrameWindow(8192);
            WildlifeClock.BeginSample();
            float elapsed = 0, travel = 0, cameraTravel = 0;
            bool grounded = false;
            var controller = player.GetComponent<CharacterController>();
            while (elapsed < 20 && loop.State == RunState.Playing)
            {
                rig.SetCameraAngles(22 + elapsed * 18, 16);
                player.SetDebugInput(elapsed % 4 < 2 ? Vector2.up : Vector2.down);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                frames.Add(Time.unscaledDeltaTime);
                var delta = player.transform.position - start;
                delta.y = 0;
                travel = Mathf.Max(travel, delta.magnitude);
                cameraTravel = Mathf.Max(cameraTravel, Vector3.Distance(eye, camera.transform.position));
                grounded |= controller && controller.isGrounded;
            }
            player.ClearDebugInput();
            frames.Measure();
            Debug.Log($"Wildlife AI ticks {WildlifeClock.Decisions}/{WildlifeClock.Requested} over {elapsed:F2}s");
            if (WildlifeClock.Decisions == 0 || WildlifeClock.Decisions >= WildlifeClock.Requested ||
                elapsed < 20 || frames.Count < 2 || travel < .5f || !grounded ||
                cameraTravel < 1 || rig.GetConfiguredCameraDistance() <= 0 ||
                Vector3.Distance(rig.cameraPivot.position, player.transform.position) > 3)
                Debug.LogError($"Benchmark failed after {elapsed:F1}s: player {travel:F2}m, grounded {grounded}, camera {cameraTravel:F2}m.");
            else
                Debug.Log($"Amazon benchmark: {scaler.GpuSummary}, {scaler.CurrentPreset}, {Screen.width}x{Screen.height}, " +
                    $"{frames.Count} frames, {frames.MeanMs:F2} ms, {1000 / frames.MeanMs:F1} FPS, 1% low {frames.LowFps:F1} FPS. Movement and camera passed.");
            if (loop.State == RunState.Playing) loop.TogglePause();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
