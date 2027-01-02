# Unity setup

1. Install and activate Unity 6000.7.1f1 (revision d6f3d73be958) through Unity Hub. Add Windows Build Support for Windows builds. Use the PC standalone target.
2. Add the project folder containing Assets, Packages and ProjectSettings. Wait for package resolution and compilation. Check Console for errors. The existing manifest requests Cinemachine 3.1.8 and the lock records 6.7.0 built-in. Check the resolved package in Package Manager before changing either file.
3. Open Assets/Scenes/AmazonSurvival.unity. Press Play and press any key at the title. Walk with WASD, orbit with right drag, jump with Space, interact with E, switch view with V and pause with Esc. Check that the camera follows on slopes and inside shelter. Try each graphics preset in pause and resume to inspect F3.
4. Stop Play Mode. Under Tools > Amazon, run Validate Project, Validate Assets and Run Performance Test. The benchmark opens its own entry scene. Leave input idle. Inspect Console for results and reopen AmazonSurvival after the run.
5. Use Build Windows Game for Builds/AmazonSurvival.exe. The benchmark is excluded from that build.

## Other Tools > Amazon commands

Setup Project restores a missing benchmark scene, validates and opens the main scene. Check Missing References inspects its hierarchy. Configure URP selects Forward and the SRP Batcher on the PC assets with Undo support. Configure Low-End Graphics selects Low for the next Play session. Generate Benchmark Scene preserves an existing scene. Generate Rainforest copies the playable scene and regenerates terrain heights from AmazonTerrainHeight into separate AmazonGenerated scene and terrain files. It keeps the current props and vegetation. Inspect ground contact before using this optional copy.

For an automated editor check, close the project and run from its root with UNITY_EDITOR set to the executable path.

```sh
"$UNITY_EDITOR" -batchmode -quit -projectPath "$PWD" -executeMethod AmazonSurvival.Editor.AmazonTools.Validate -logFile -
```

Require a zero exit code and the current run's “Amazon scene and frame checks passed” message. The check uses editor APIs directly and requires no test package.

## Phase 2 verification

Run Validate Project to check the river shader and normal map. Run Performance Test to check ground cell creation, vegetation levels and proxy triangle counts before the movement test. For visual checks, open AmazonSurvival, start a run and inspect RainforestFlora in the hierarchy. Approach both plant species and check their transitions. Walk east to the bridge near X 40, Z 0. Compare the riverbank with the centre of the channel. Check the sound fades inland and softens during pause. Move through shallow water away from the bridge on Medium or High. On High, wait for rain and inspect the surface rings. Check Console for shader errors and compare the same route on Low.
