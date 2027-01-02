using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AmazonSurvival.Editor
{
    public static class AmazonTools
    {
        const string Game = "Assets/Scenes/AmazonSurvival.unity";
        const string Benchmark = "Assets/Scenes/AmazonBenchmark.unity";
        const string Menu = "Tools/Amazon/";

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        [MenuItem(Menu + "Setup Project")]
        public static void Setup()
        {
            GenerateBenchmark();
            Validate();
            if (!Application.isBatchMode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Game);
        }

        [MenuItem(Menu + "Generate Benchmark Scene")]
        public static void GenerateBenchmark()
        {
            if (File.Exists(Benchmark)) return;
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                new GameObject("Amazon Benchmark").AddComponent<AmazonBenchmark>();
                Require(EditorSceneManager.SaveScene(scene, Benchmark), "Cannot save benchmark");
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [MenuItem(Menu + "Run Performance Test")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            GenerateBenchmark();
            Validate();
            EditorSceneManager.OpenScene(Benchmark);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem(Menu + "Configure Low-End Graphics")]
        public static void Low()
        {
            PlayerPrefs.SetInt("Amazon_GraphicsPreset", 0);
            PlayerPrefs.Save();
            Debug.Log("Low selected for the next run.");
        }

        [MenuItem(Menu + "Configure URP")]
        public static void Configure()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            Require(data && asset, "Missing PC renderer or pipeline");
            Undo.RecordObjects(new UnityEngine.Object[] { data, asset }, "Configure Amazon Forward");
            data.renderingMode = RenderingMode.Forward;
            asset.useSRPBatcher = true;
            EditorUtility.SetDirty(data);
            EditorUtility.SetDirty(asset);
        }

        [MenuItem(Menu + "Generate Rainforest")]
        public static void Generate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(Game);
            var terrain = Terrain.activeTerrain;
            Require(terrain && terrain.terrainData, "Missing Amazon terrain");
            // Generate a separate height field to preserve the authored terrain and its layers.
            var copy = UnityEngine.Object.Instantiate(terrain.terrainData);
            int n = copy.heightmapResolution;
            var heights = new float[n,n];
            Vector3 origin = terrain.transform.position;
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
                heights[z,x] = Mathf.Clamp01((AmazonTerrainHeight.GetHeight(
                    origin.x + x * copy.size.x / (n-1), origin.z + z * copy.size.z / (n-1)) - origin.y) / copy.size.y);
            copy.SetHeights(0, 0, heights);
            const string path = "Assets/Terrain/AmazonGenerated.asset";
            if (File.Exists(path) || File.Exists("Assets/Scenes/AmazonGenerated.unity"))
            {
                UnityEngine.Object.DestroyImmediate(copy);
                Debug.Log("Keeping existing generated rainforest files.");
                return;
            }
            AssetDatabase.CreateAsset(copy, path);
            var collider = terrain.GetComponent<TerrainCollider>();
            var original = terrain.terrainData;
            var collision = collider ? collider.terrainData : null;
            try
            {
                terrain.terrainData = copy;
                if (collider) collider.terrainData = copy;
                Require(EditorSceneManager.SaveScene(scene, "Assets/Scenes/AmazonGenerated.unity", true), "Cannot save rainforest copy");
            }
            finally
            {
                terrain.terrainData = original;
                if (collider) collider.terrainData = collision;
            }
        }

        [MenuItem(Menu + "Validate Project")]
        public static void Validate()
        {
            Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset, "Select URP");
            Require(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == Game), "Enable AmazonSurvival in build settings");
            var sample = new FrameWindow(100);
            sample.Add(1);
            for (int i = 0; i < 99; i++) sample.Add(.01f);
            sample.Add(.1f);
            Require(sample.Count == 100, "Sample capacity");
            sample.Measure();
            Require(Mathf.Abs(sample.MeanMs - 10.9f) < .001f && Mathf.Abs(sample.LowFps - 10) < .001f, "Frame statistics");
            var river = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_RiverCurrent.mat");
            Require(river && river.shader && river.shader.name == "Amazon/River Current" &&
                !ShaderUtil.ShaderHasError(river.shader) && river.GetTexture("_BumpMap"),
                "Check the river shader and its ripple map");
            Inspect(Game);
            Inspect(Benchmark);
            Debug.Log("Amazon scene and frame checks passed");
        }

        [MenuItem(Menu + "Check Missing References")]
        public static void References() => Inspect(Game);

        static void Inspect(string path)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
                foreach (var root in roots) CheckHierarchy(root);
                if (path == Benchmark) { One<AmazonBenchmark>(); return; }
                One<GameLoop>();
                One<PerformanceScaler>();
                One<SurvivalHUD>();
                var player = One<PlayerSurvival>();
                var rig = One<CameraRigController>();
                Require(player.GetComponent<CharacterController>() && rig.playerTarget && rig.cameraPivot &&
                    rig.gameplayCam && rig.titleCam && rig.gameplayCam.GetComponent<Unity.Cinemachine.CinemachineThirdPersonFollow>(),
                    "Player or camera wiring incomplete");
                var terrain = One<Terrain>();
                Require(terrain.terrainData && terrain.GetComponent<TerrainCollider>() &&
                    terrain.GetComponent<TerrainCollider>().terrainData == terrain.terrainData, "Terrain collision mismatch");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        static void CheckHierarchy(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, "Missing script on " + t.name);
                Require(PrefabUtility.GetPrefabInstanceStatus(t.gameObject) != PrefabInstanceStatus.MissingAsset, "Missing prefab " + t.name);
                foreach (var renderer in t.GetComponents<Renderer>())
                    foreach (var mat in renderer.sharedMaterials)
                        Require(mat && mat.shader && mat.shader.name != "Hidden/InternalErrorShader", "Missing material or shader on " + t.name);
            }
        }

        [MenuItem(Menu + "Validate Assets")]
        public static void AssetsCheck()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
                CheckHierarchy(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                Require(mat && mat.shader && mat.shader.isSupported && mat.shader.name != "Hidden/InternalErrorShader", path);
            }
            Debug.Log("Amazon asset checks passed");
        }

        [MenuItem(Menu + "Build Windows Game")]
        public static void Build()
        {
            Validate();
            Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64), "Install Windows Build Support");
            var report = BuildPipeline.BuildPlayer(new[] { Game }, "Builds/AmazonSurvival.exe",
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            Require(report.summary.result == BuildResult.Succeeded, report.summary.result.ToString());
        }
    }
}
