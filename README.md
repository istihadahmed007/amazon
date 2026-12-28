# Amazon Survival (`WildHorizon`)

An open-world 3D Amazon Rainforest survival game built with **Unity 6 (`6000.7.1f1` LTS)** and the **Universal Render Pipeline (URP)**.

Stranded deep inside the Amazon jungle after a plane crash, you must survive harsh wildlife, tropical rainstorms, and terrain obstacles—gather resources, construct a modular **multi-room shelter ("ঘরের ভেতর ঘর")**, explore caves and waterfalls, collect 3 Crashed-Plane Signal Parts, and activate the ridge Rescue Beacon.

## Features (Phase 1 + Phase 2)

- **320m × 320m Open-World Amazon Valley:** Rolling rainforest terrain, a winding Amazon river with 3 wooden log bridges, 175+ canopy trees & tropical palms, ancient stone ruins, crashed plane landmark, mud bogs, and dynamic Day/Night & Tropical Rainstorm cycles.
- **Modular Multi-Room Shelter Building (`B`):** Live snap-grid ghost preview for Foundations, Exterior Log Walls, Walk-through Doorways, **Interior Room Partitions (rooms inside rooms)**, Palm-Thatch Roofs, Campfire Hearths, and Beds—with real indoor shelter detection, storm/predator protection, and smooth indoor camera wall-clamping.
- **Articulated 3D Human Explorer:** Smooth-shaded procedural anatomical human mesh with multi-joint knee & elbow animation, backpack, utility belt, and procedural gait/idle breathing.
- **3D Amazon Waterfall & Walk-In Cave:**
  - **Northeast Waterfall (`X: 54, Z: 60`):** 18m mossy cliff, scrolling animated water & foam curtains, turquoise plunge pool, soft rising mist VFX, and 3D spatialized roar audio.
  - **Northwest Walk-In Cave (`X: -64, Z: 44`):** Vaulted stone cavern with stalactites, stalagmites, bioluminescent crystal lights, natural storm shelter (`IN JUNGLE CAVE • SHELTERED`), and hidden loot.
- **Amazon Wildlife & Obstacles:** 6 articulated 16-segment undulating 3D Anacondas, 5 armored 3D Crocodiles (snapping jaws & 5-segment tail) patrolling riverbanks & waterfall pool, 4 prowling Amazon Jaguars, venomous thorn thickets, and mud bogs.
- **AI PBR Textures + 3D Normal Maps:** High-resolution rainforest ground, mahogany bark, wet cave rock, and reptile scale textures with generated normal maps (`_BumpMap`).
- **Procedural Audio, UI Shell & Live Services:** Synthesized rainforest/rain/SFX audio with Pause volume sliders, uGUI survival HUD & compass, and Unity Gaming Services Anonymous Auth, Cloud Save, and Remote Config (`liveops_enabled`).

## Controls

| Key | Action |
|---|---|
| `WASD` / Arrow Keys | Move |
| `Shift` | Sprint |
| `Space` | Jump |
| `Right-Click Drag` / `Q` / `C` | Orbit Camera |
| `E` | Gather Wood/Stone/Berries, Drink River/Waterfall Water, Rest in Bed, Activate Beacon |
| `F` | Eat Wild Berry |
| `B` | Toggle Modular Shelter Build Mode |
| `1` – `7` / Scroll | Select Build Piece (`1` Floor, `2` Wall, `3` Door, `4` Inner Room, `5` Roof, `6` Campfire, `7` Bed) |
| `R` | Rotate Build Piece (90°) |
| `Left-Click` / `Enter` | Place Build Piece |
| `Right-Click` / `X` | Dismantle Piece & Refund Materials |
| `Esc` | Pause / Audio Settings |

## Opening & Building Locally

1. Install **Unity `6000.7.1f1` LTS** (or use Unity CLI: `unity open .`).
2. Open the main scene: `Assets/Scenes/AmazonSurvival.unity`.
3. Press **Play** in the Editor, or build for Windows 64-bit:
   ```bash
   unity build . --target StandaloneWindows64 --output ./Builds/AmazonSurvival.exe
   ```
