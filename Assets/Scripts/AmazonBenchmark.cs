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
            scaler.ShowFpsCounter = false;
            loop.StartRun();
            player.SetDebugInput(Vector2.zero);
            yield return new WaitForSecondsRealtime(4);
            var start = player.transform.position;
            var eye = camera.transform.position;
            var frames = new FrameWindow(8192);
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
            if (elapsed < 20 || frames.Count < 2 || travel < .5f || !grounded ||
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
