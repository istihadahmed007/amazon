# Phase 1 status

The baseline includes a 1 km square terrain, CharacterController, Cinemachine rig, Input System, URP, sky and weather, river, audio, building, saves and wildlife. The existing gameplay scene remains the build entry. The older canopy generator expects CanopyTree names while the scene uses HeroTree roots. It remains unused.

The PC renderer now uses Forward with existing SRP batching and screen-space ambient occlusion disabled. Runtime changes use a cloned pipeline. Presets update both Cinemachine lenses and the output camera. Decorative plant selection preserves tree collision. See [performance targets](PERFORMANCE_REPORT.md) and [asset inventory](ASSET_MANIFEST.md).

Static checks covered C# parsing, local file IDs in all three scenes, duplicate asset GUIDs, terrain and collider data IDs, plant hierarchy, model headers and Git whitespace. No Git LFS entries were listed. These checks cannot resolve package scripts, imported subassets or compiled shaders.

Unity was unavailable and its download returned HTTP 403. Pending checks include Cinemachine resolution, editor compilation, scene import, material and prefab validation, movement, interaction, saves, visual quality, profiling and Windows build. Use the [setup guide](UNITY_SETUP_GUIDE.md) before accepting Phase 1.

## Phase 2 implementation

The playable scene now uses the River Current shader. PerformanceScaler installs the vegetation levels and ground cells before applying density settings. The legacy character replacement remains disabled. Ground detail covers a 100 m square centred on the spawn clearing at X −8, Z −4. Terrain materials, lighting, river effects and vegetation LOD changes apply across the map.

Static inspection found 850 HeroTree groups, 80 banana groups and 160 fern groups. Forty tree roots and 28 tropical plant groups lie in the spawn square. All four layer GUIDs occur in the terrain data. All 682 ribbon vertices follow the expected UV layout. C# and the embedded HLSL parsed successfully with URP declaration macros substituted for the HLSL syntax check. The shader includes, Unity API bindings and runtime results require Unity validation.

Before Phase 3, inspect the LOD transitions, terrain contact, river transparency and frame timings in the editor and Windows player. The next planned work covers character and wildlife animation.
