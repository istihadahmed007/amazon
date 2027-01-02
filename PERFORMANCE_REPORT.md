# Performance targets and measurement

No Unity timings or Windows benchmarks were available on the setup machine.

| Preset | Windows window | FPS cap | Far plane | Plant groups | Shadow distance | AA |
|---|---|---:|---:|---:|---:|---|
| Low | 960×540 | 30 | 80 m | 60/240 | 0 m | Off |
| Medium | 1280×720 | 30 | 150 m | 144/240 | 45 m | FXAA |
| High | 1920×1080 | 60 | 300 m | 240/240 | 100 m | 4x MSAA |

The editor retains its Game view size. Set it manually to the target resolution. F4 enables optional scale reductions of 10 percentage points after sustained overload, with an eight-second cooldown and a 70% floor. Disable it to restore full scale before comparing presets.

F3 reports up to 300 visible gameplay frames, refreshed twice per second. FPS is the reciprocal of mean frame duration. The 1% low uses the reciprocal of the mean duration of the slowest 1%, rounded up to whole frames. Profiler counters represent individual frames. Memory values cover Unity allocation and graphics use, not total system RAM. Unsupported counters show n/a. Wildlife counts enabled animators found at startup. Active GameObject and chunk counts are unavailable. The world uses one authored terrain.

The benchmark warms up for four seconds, then moves back and forth while orbiting for 20 seconds in the main scene. It checks ground contact, movement, pivot proximity and camera travel. It suppresses world saves and starts with F3 hidden. Record GPU, resolution, preset, mean ms, FPS and 1% low from Console. Compare against 33.3 ms at 30 FPS or 16.7 ms at 60 FPS. Confirm separately in a Windows player with the Profiler and Frame Debugger.

The source banana and fern exceed 18,000 triangles each. Measure their visible costs first. Density reduction does not reduce model storage or loaded mesh memory.

## Phase 2 budgets

Each plant proxy submits 226 triangles by construction (nine double-sided fronds at 24 triangles each and a ten-triangle stem). Near plants switch at 17% relative screen height and proxies cull at 4.5%, before global LOD bias. Tree cards start at 24% instead of 14.5%. Both tiers retain source meshes in memory.

The spawn area uses 25 independently culled 20 m cells, each sharing the procedural surface material. Generation happens at startup. Measure this cost separately because benchmark warm-up excludes it. Low samples one moving normal and estimates depth from UVs. Higher tiers sample scene depth and a second normal. No planar reflection camera is used. These are design budgets. There are no measured GPU or FPS results yet.
