using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AmazonSurvival
{
    [Serializable]
    public class SavedShelterPiece
    {
        public int type;
        public Vector3 pos;
        public float yaw;
    }

    [Serializable]
    public class FullWorldSave
    {
        public Vector3 playerPos;
        public float playerYaw;
        public float health, hunger, thirst, stamina, warmth;
        public int wood, stone, berries, signalParts, arrows;
        public bool hasSpear, hasBow, hasTorch;
        public float timeOfDay;
        public List<SavedShelterPiece> shelterPieces = new List<SavedShelterPiece>();
    }

    /// <summary>
    /// Full persistent local + Cloud Save system preserving player vitals, position,
    /// inventory, crafted gear, and all modular multi-room shelter pieces ([F5] Save / [F9] Load).
    /// </summary>
    public class PersistentSaveSystem : MonoBehaviour
    {
        public static PersistentSaveSystem Instance { get; private set; }

        static string SavePath => Path.Combine(Application.persistentDataPath, "amazon_frontier_save.json");
        public bool HasSavedGame => File.Exists(SavePath);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f5Key.wasPressedThisFrame) SaveWorld();
            if (kb.f9Key.wasPressedThisFrame) LoadWorld();
        }

        public bool SaveWorld()
        {
            if (AmazonBenchmark.Running) return false;
            var p = PlayerSurvival.Instance;
            if (p == null) return false;

            try
            {
                var data = new FullWorldSave
                {
                    playerPos = p.transform.position,
                    playerYaw = p.transform.eulerAngles.y,
                    health = p.health,
                    hunger = p.hunger,
                    thirst = p.thirst,
                    stamina = p.stamina,
                    warmth = p.warmth,
                    wood = p.wood,
                    stone = p.stone,
                    berries = p.berries,
                    signalParts = p.signalParts,
                    arrows = PlayerCombat.Instance != null ? PlayerCombat.Instance.arrows : 6,
                    hasSpear = PlayerCombat.Instance != null && PlayerCombat.Instance.hasSpear,
                    hasBow = PlayerCombat.Instance != null && PlayerCombat.Instance.hasBow,
                    hasTorch = PlayerCombat.Instance != null && PlayerCombat.Instance.hasTorch,
                    timeOfDay = WeatherAndDayCycle.Instance != null ? WeatherAndDayCycle.Instance.timeOfDay : 0.28f
                };

                if (ShelterBuilder.Instance != null)
                    ShelterBuilder.Instance.ExportPieces(data.shelterPieces);

                File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
                _ = GameLoop.Instance?.SaveProgressAsync(isWin: false);
                SurvivalAudio.Instance?.PlayUIClick();
                GameLoop.Instance?.PostToast($"Game Saved! ({data.shelterPieces.Count} shelter pieces preserved) [F9 Load]", Palette.AccentBeacon);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"SaveWorld failed: {e.Message}");
                return false;
            }
        }

        public bool LoadWorld()
        {
            if (AmazonBenchmark.Running) return false;
            if (!File.Exists(SavePath) || PlayerSurvival.Instance == null)
            {
                GameLoop.Instance?.PostToast("No saved expedition found yet. Press [F5] to save first.", Palette.AccentFire);
                return false;
            }

            try
            {
                var data = JsonUtility.FromJson<FullWorldSave>(File.ReadAllText(SavePath));
                if (data == null) return false;

                var p = PlayerSurvival.Instance;
                var cc = p.GetComponent<CharacterController>();
                cc.enabled = false;
                p.transform.position = data.playerPos;
                p.transform.rotation = Quaternion.Euler(0f, data.playerYaw, 0f);
                cc.enabled = true;

                p.health = data.health;
                p.hunger = data.hunger;
                p.thirst = data.thirst;
                p.stamina = data.stamina;
                p.warmth = data.warmth;
                p.wood = data.wood;
                p.stone = data.stone;
                p.berries = data.berries;
                p.signalParts = data.signalParts;

                if (PlayerCombat.Instance != null)
                {
                    PlayerCombat.Instance.hasSpear = data.hasSpear;
                    PlayerCombat.Instance.hasBow = data.hasBow;
                    PlayerCombat.Instance.hasTorch = data.hasTorch;
                    PlayerCombat.Instance.arrows = data.arrows;
                }

                if (WeatherAndDayCycle.Instance != null)
                    WeatherAndDayCycle.Instance.timeOfDay = data.timeOfDay;

                if (ShelterBuilder.Instance != null)
                    ShelterBuilder.Instance.ImportPieces(data.shelterPieces);

                SurvivalAudio.Instance?.PlayPickup();
                GameLoop.Instance?.PostToast($"Loaded Saved Expedition! ({data.shelterPieces.Count} shelter pieces restored)", Palette.AccentBeacon);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"LoadWorld failed: {e.Message}");
                return false;
            }
        }
    }
}
