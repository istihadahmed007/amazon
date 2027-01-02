# Amazon asset inventory

Phase 1 reuses the terrain, river material, vegetation and wildlife from the existing AmazonSurvival scene. No third-party art was added. The benchmark loads this scene at runtime.

## Existing models in Assets/Models/CC0

The folder labels these models CC0. Author, source URL and license evidence are unverified for each item. Confirm provenance before redistribution. Counts describe source mesh primitives once each, before Unity import, instancing or LOD selection. Direct references use the model GUID in the scene YAML. Indirect usage requires the Editor.

| Asset | Source triangles | Direct scene references | Optimization |
| --- | ---: | ---: | --- |
| Animal_BlackCaiman.glb | 19,464 | 119 | Unchanged |
| Animal_CapuchinMonkey.glb | 19,458 | 170 | Unchanged |
| Animal_GreenSnake.glb | 19,500 | 136 | Unchanged |
| Animal_Jaguar.glb | 19,002 | 119 | Unchanged |
| Animal_ScarletMacaw.glb | 19,700 | 68 | Unchanged |
| Explorer_Archaeologist.glb | 19,110 | 16 | Unchanged |
| Gear_CompoundBow.glb | 19,826 | 1 | Unchanged |
| Gear_Spear.glb | 19,620 | 1 | Unchanged |
| Gear_Torch.glb | 18,760 | 1 | Unchanged |
| Macaw_Animated.glb | 626 | 150 | Unchanged |
| Plant_Banana.glb | 18,614 | 1520 | Unchanged |
| Plant_TreeFern.glb | 19,844 | 3481 | Unchanged |
| Prop_AztecPyramid.glb | 19,930 | 16 | Unchanged |
| Prop_BushPlane.glb | 19,406 | 16 | Unchanged |
| Prop_CampTent.glb | 19,900 | 32 | Unchanged |
| Prop_CampfirePot.glb | 19,352 | 16 | Unchanged |
| Prop_CaveEntrance.glb | 19,750 | 16 | Unchanged |
| Prop_FallenLog.glb | 19,070 | 908 | Unchanged |
| Prop_GraniteCliff.glb | 19,614 | 1566 | Unchanged |
| Prop_JungleRuins.glb | 18,952 | 16 | Unchanged |
| Prop_RockyWaterfall.glb | 18,900 | 16 | Unchanged |
| Tree_Banyan.glb | 19,024 | 1906 | Unchanged |
| Tree_CoconutPalm.glb | 19,606 | 11146 | Unchanged |
| Tree_Kapok.glb | 18,746 | 3240 | Unchanged |

## Phase 2 rendering integration

- The original `Assets/Materials/RiverCurrent.shader` and `Mat_RiverCurrent.mat` use the existing damp sand normal map on AmazonRiverSurface. PlungePoolSurface keeps Mat_AmazonRiver.
- The existing forest floor, leafy grass, mossy cliff and river sand layers use their original textures with new scale, offset, tint and smoothness settings.
- The imported banana and tree fern retain their near meshes. RainforestGround generates two shared mid-distance meshes using the existing procedural atlas and frond builder. Tree collision and the original distant canopy cards are preserved.
- The spawn ground cells, their roots, small fronds, rocks and fallen leaves are generated in code. SurvivalAudio synthesizes the water noise loop. No external assets were imported in Phase 2.
