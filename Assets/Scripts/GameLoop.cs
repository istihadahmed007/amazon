using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AmazonSurvival
{
    public enum RunState
    {
        Title,
        Playing,
        Paused,
        Won,
        Lost
    }

    [Serializable]
    public class SurvivalSaveData
    {
        public int bestDaysSurvived;
        public int bestShelterPieces;
        public int totalRescues;
        public float bestRescueSeconds;
    }

    /// <summary>
    /// Single owner of game state (Title, Playing, Paused, Won, Lost), run progress,
    /// milestone hooks, and Unity Gaming Services LiveOps + Cloud Save integration.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Goal Configuration")]
        public int requiredSignalParts = 3;
        public float dayLengthSeconds = 120f;

        public RunState State { get; private set; } = RunState.Title;
        public int SignalPartsCollected { get; private set; }
        public int ShelterPiecesBuilt { get; private set; }
        public int ShelterRoomsCount { get; private set; }
        public bool HasRoofedShelter { get; private set; }
        public bool HasCampfire { get; private set; }
        public bool HasMultiRoomShelter => HasRoofedShelter && ShelterRoomsCount >= 2;
        public float ElapsedSeconds { get; private set; }
        public int DayNumber => Mathf.Max(1, 1 + Mathf.FloorToInt(ElapsedSeconds / Mathf.Max(30f, dayLengthSeconds)));
        public string EndReason { get; private set; } = "";
        public bool LiveOpsEnabled { get; private set; } = true;
        public string CloudSaveStatus { get; private set; } = "Connecting...";
        public SurvivalSaveData SaveData { get; private set; } = new SurvivalSaveData();

        public event Action<RunState> StateChanged;
        public event Action ProgressChanged;
        public event Action<string, Color> ToastPosted;
        public event Action<string, string> MilestoneTriggered;

        float _liveOpsRefreshTimer;
        bool _shelterMilestoneFired;
        bool _multiRoomMilestoneFired;
        bool _allPartsMilestoneFired;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            Time.timeScale = 1f;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
            State = RunState.Title;
        }

        void Start()
        {
            if (!AmazonBenchmark.Running) _ = InitLiveFloorAsync();
        }

        void Update()
        {
            if (State == RunState.Playing)
            {
                ElapsedSeconds += Time.deltaTime;
                _liveOpsRefreshTimer += Time.unscaledDeltaTime;
                if (_liveOpsRefreshTimer >= 90f)
                {
                    _liveOpsRefreshTimer = 0f;
                    _ = RefreshLiveOpsFlagAsync();
                }
            }
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!AmazonBenchmark.Running && hasFocus && Application.isPlaying)
            {
                _ = RefreshLiveOpsFlagAsync();
            }
        }

        void OnApplicationQuit()
        {
            if (State == RunState.Playing || State == RunState.Won)
            {
                _ = SaveProgressAsync();
            }
        }

        public void StartRun()
        {
            if (State != RunState.Title && State != RunState.Paused) return;
            Time.timeScale = 1f;
            SetState(RunState.Playing);
            PostToast("Stranded in the Amazon! Build a multi-room shelter [B] & collect 3 Signal Parts.", Palette.AccentFire);
        }

        public void TogglePause()
        {
            if (State == RunState.Playing)
            {
                Time.timeScale = 0f;
                SetState(RunState.Paused);
            }
            else if (State == RunState.Paused)
            {
                Time.timeScale = 1f;
                SetState(RunState.Playing);
            }
        }

        public void ResumeRun()
        {
            if (State == RunState.Paused)
            {
                Time.timeScale = 1f;
                SetState(RunState.Playing);
            }
        }

        public void RegisterSignalPart(int total)
        {
            SignalPartsCollected = total;
            ProgressChanged?.Invoke();
            if (SignalPartsCollected >= requiredSignalParts && !_allPartsMilestoneFired)
            {
                _allPartsMilestoneFired = true;
                TriggerMilestone("ALL SIGNAL PARTS FOUND", "Reach the Rescue Beacon on the ridge!");
            }
            _ = SaveProgressAsync();
        }

        public void UpdateShelterStats(int pieces, int rooms, bool hasRoof, bool hasFire)
        {
            ShelterPiecesBuilt = pieces;
            ShelterRoomsCount = rooms;
            HasRoofedShelter = hasRoof;
            HasCampfire = hasFire;
            ProgressChanged?.Invoke();

            if (HasRoofedShelter && !_shelterMilestoneFired)
            {
                _shelterMilestoneFired = true;
                TriggerMilestone("SHELTER BUILT", "Step inside to stay safe from storms & predators!");
            }

            if (HasMultiRoomShelter && !_multiRoomMilestoneFired)
            {
                _multiRoomMilestoneFired = true;
                TriggerMilestone("MULTI-ROOM SHELTER!", "Inner room constructed inside your cabin!");
            }
        }

        public void Win(string reason = "Rescue Beacon Activated! Extraction chopper inbound.")
        {
            if (State != RunState.Playing) return;
            EndReason = reason;
            Time.timeScale = 1f;
            SetState(RunState.Won);
            TriggerMilestone("RESCUED FROM THE AMAZON!", reason);
            _ = SaveProgressAsync(isWin: true);
        }

        public void Lose(string reason = "The Amazon jungle claimed you.")
        {
            if (State != RunState.Playing) return;
            EndReason = reason;
            Time.timeScale = 1f;
            SetState(RunState.Lost);
            _ = SaveProgressAsync(isWin: false);
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            var active = SceneManager.GetActiveScene();
            SceneManager.LoadScene(active.buildIndex >= 0 ? active.buildIndex : 0);
        }

        public void ReturnToTitle()
        {
            RestartRun();
        }

        public void PostToast(string message, Color color)
        {
            ToastPosted?.Invoke(message, color);
        }

        public void TriggerMilestone(string title, string subtitle)
        {
            MilestoneTriggered?.Invoke(title, subtitle);
        }

        void SetState(RunState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(State);
        }

        async Task InitLiveFloorAsync()
        {
            try
            {
                await RefreshLiveOpsFlagAsync();
                if (!LiveOpsEnabled)
                {
                    CloudSaveStatus = "LiveOps Paused";
                    return;
                }

                var loaded = await PlayerSave.LoadAsync<SurvivalSaveData>(null);
                if (loaded != null)
                {
                    SaveData = loaded;
                    CloudSaveStatus = $"Cloud Synced (Rescues: {SaveData.totalRescues})";
                }
                else
                {
                    CloudSaveStatus = "Cloud Ready (New Survivor)";
                }
                ProgressChanged?.Invoke();
            }
            catch
            {
                CloudSaveStatus = "Local Mode (Offline)";
            }
        }

        public async Task RefreshLiveOpsFlagAsync()
        {
            try
            {
                LiveOpsEnabled = await LiveOps.IsEnabledAsync();
            }
            catch
            {
                LiveOpsEnabled = true;
            }
        }

        public async Task<bool> SaveProgressAsync(bool isWin = false)
        {
            if (AmazonBenchmark.Running || !LiveOpsEnabled) return false;
            try
            {
                if (DayNumber > SaveData.bestDaysSurvived) SaveData.bestDaysSurvived = DayNumber;
                if (ShelterPiecesBuilt > SaveData.bestShelterPieces) SaveData.bestShelterPieces = ShelterPiecesBuilt;
                if (isWin)
                {
                    SaveData.totalRescues++;
                    if (SaveData.bestRescueSeconds <= 0f || ElapsedSeconds < SaveData.bestRescueSeconds)
                        SaveData.bestRescueSeconds = ElapsedSeconds;
                }

                bool ok = await PlayerSave.SaveAsync(SaveData);
                CloudSaveStatus = ok ? $"Saved (Rescues: {SaveData.totalRescues})" : "Local Only";
                ProgressChanged?.Invoke();
                return ok;
            }
            catch
            {
                CloudSaveStatus = "Local Only";
                return false;
            }
        }
    }
}
