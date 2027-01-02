# Amazon Survival (`WildHorizon`)

An open-world 3D Amazon Rainforest survival game built with **Unity 6 (`6000.7.1f1`)** and the **Universal Render Pipeline (URP)**.

Stranded deep inside the Amazon jungle after a plane crash, you must survive harsh wildlife, tropical rainstorms, and terrain obstacles—gather resources, construct a modular **multi-room shelter ("ঘরের ভেতর ঘর")**, explore caves and waterfalls, collect 3 Crashed-Plane Signal Parts, and activate the ridge Rescue Beacon.

## Features (Phase 1 + Phase 2)

- **1 km × 1 km Open-World Amazon Valley:** Rolling rainforest terrain, a winding Amazon river with five bridge crossings, 850 tree groups, ancient stone ruins, crashed plane landmark, mud bogs, and dynamic Day/Night & Tropical Rainstorm cycles.
- **Modular Multi-Room Shelter Building (`B`):** Live snap-grid ghost preview for Foundations, Exterior Log Walls, Walk-through Doorways, **Interior Room Partitions (rooms inside rooms)**, Palm-Thatch Roofs, Campfire Hearths, and Beds—with real indoor shelter detection, storm/predator protection, and smooth indoor camera wall-clamping.
- **Articulated 3D Human Explorer:** Smooth-shaded procedural anatomical human mesh with multi-joint knee & elbow animation, backpack, utility belt, and procedural gait/idle breathing.
- **3D Amazon Waterfall & Walk-In Cave:**
  - **Northeast Waterfall (`X: 96, Z: 114`):** 18m mossy cliff, scrolling animated water & foam curtains, turquoise plunge pool, soft rising mist VFX, and 3D spatialized roar audio.
  - **Northwest Walk-In Cave (`X: -126, Z: 84`):** Vaulted stone cavern with stalactites, stalagmites, bioluminescent crystal lights, natural storm shelter (`IN JUNGLE CAVE • SHELTERED`), and hidden loot.
- **Amazon Wildlife & Obstacles:** 8 articulated 16-segment undulating 3D Anacondas, 7 armored 3D Crocodiles (snapping jaws & 5-segment tail) patrolling riverbanks & waterfall pool, 7 prowling Amazon Jaguars, venomous thorn thickets, and mud bogs.
- **AI PBR Textures + 3D Normal Maps:** High-resolution rainforest ground, mahogany bark, wet cave rock, and reptile scale textures with generated normal maps (`_BumpMap`).
- **Procedural Audio, UI Shell & Live Services:** Synthesized rainforest/rain/SFX audio with Pause volume sliders, uGUI survival HUD & compass, and Unity Gaming Services Anonymous Auth, Cloud Save, and Remote Config (`liveops_enabled`).

## Phase 2 jungle

The first 100 × 100 m around spawn has clustered understory, roots, rocks and leaf litter. Follow the river east of spawn to hear the current. Medium and High add depth shading and movement ripples. High adds rain rings during storms. Use [the setup guide](UNITY_SETUP_GUIDE.md) to test these changes in Unity.

## Controls

| Key | Action |
|---|---|
| `WASD` / Arrow Keys | Move |
| `Shift` | Sprint |
| `Left Ctrl` | Sneak quietly to approach wildlife |
| `Space` | Jump |
| `Right-Click Drag` / `Q` / `C` | Orbit Camera |
| `E` | Gather Wood/Stone/Berries, Drink River/Waterfall Water, Rest in Bed, Activate Beacon |
| `F` | Eat Wild Berry |
| `B` | Toggle Modular Shelter Build Mode |
| `1` – `7` / Scroll | Select Build Piece (`1` Floor, `2` Wall, `3` Door, `4` Inner Room, `5` Roof, `6` Campfire, `7` Bed) |
| `R` | Rotate Build Piece (90°) |
| `Left-Click` / `Enter` | Place Build Piece |
| `Right-Click` / `X` | Dismantle Piece & Refund Materials |
| `Esc` | Pause / Audio and graphics settings |
| `F3` | Toggle frame statistics |
| `F4` | Toggle adaptive render scale |

## Opening and building

Open the repository in Unity **6000.7.1f1**, load `Assets/Scenes/AmazonSurvival.unity`, press Play and press any key. See the [Unity setup guide](UNITY_SETUP_GUIDE.md) for validation, benchmark and Windows build steps. [Development status](DEVELOPMENT_STATUS.md) separates existing gameplay from static verification and pending runtime checks.
