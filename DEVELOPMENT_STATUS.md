# Phase 1 status

The baseline includes a 1 km square terrain, CharacterController, Cinemachine rig, Input System, URP, sky and weather, river, audio, building, saves and wildlife. The existing gameplay scene remains the build entry. The older canopy generator expects CanopyTree names while the scene uses HeroTree roots. It remains unused.

The PC renderer now uses Forward with existing SRP batching and screen-space ambient occlusion disabled. Runtime changes use a cloned pipeline. Presets update both Cinemachine lenses and the output camera. Decorative plant selection preserves tree collision. See [performance targets](PERFORMANCE_REPORT.md) and [asset inventory](ASSET_MANIFEST.md).

Static checks covered C# parsing, local file IDs in all three scenes, duplicate asset GUIDs, terrain and collider data IDs, plant hierarchy, model headers and Git whitespace. No Git LFS entries were listed. These checks cannot resolve package scripts, imported subassets or compiled shaders.

Unity was unavailable and its download returned HTTP 403. Pending checks include Cinemachine resolution, editor compilation, scene import, material and prefab validation, movement, interaction, saves, visual quality, profiling and Windows build. Use the [setup guide](UNITY_SETUP_GUIDE.md) before accepting Phase 1.

Phase 2 focuses on foliage LODs, terrain transitions and river shading once the baseline runs on target hardware.
