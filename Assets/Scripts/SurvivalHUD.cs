using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AmazonSurvival
{
    /// <summary>
    /// Complete palette-styled uGUI Game Shell & Survival HUD:
    /// Title Screen (live canopy backdrop + pulsing prompt), Gameplay HUD (animated filled bars,
    /// compass/objective tracker, resources, Shelter status badge, modular Build Mode hotbar,
    /// floating feedback popups, milestone banner), Pause & Settings menu (Music/SFX sliders),
    /// and Win/Lose end screens with clean 0.3s unscaled fades.
    /// </summary>
    public class SurvivalHUD : MonoBehaviour
    {
        public static SurvivalHUD Instance { get; private set; }

        Canvas _canvas;
        CanvasGroup _titleGroup;
        CanvasGroup _hudGroup;
        CanvasGroup _pauseGroup;
        CanvasGroup _endGroup;
        Image _fadeOverlay;
        Image _flashOverlay;

        // Title
        TMP_Text _titlePromptText;

        // Animated survival bars
        Image _healthFill;
        Image _hungerFill;
        Image _thirstFill;
        Image _staminaFill;
        Image _warmthFill;

        // HUD labels
        TMP_Text _objectiveText;
        TMP_Text _compassText;
        TMP_Text _weatherDayText;
        TMP_Text _shelterBadgeText;
        Image _shelterBadgeBg;
        TMP_Text _woodText;
        TMP_Text _stoneText;
        TMP_Text _berryText;
        TMP_Text _signalText;
        TMP_Text _promptText;
        GameObject _promptPanel;
        TMP_Text _toastText;
        CanvasGroup _toastGroup;

        // Build hotbar
        GameObject _buildBarPanel;
        readonly Image[] _slotBgs = new Image[7];
        readonly TMP_Text[] _slotTexts = new TMP_Text[7];
        TMP_Text _buildHelpText;

        // Milestone banner
        RectTransform _milestoneBanner;
        TMP_Text _milestoneTitle;
        TMP_Text _milestoneSub;

        // Pause / End
        Slider _musicSlider;
        Slider _sfxSlider;
        TMP_Text _qualityBtnText;
        TMP_Text _endTitleText;
        TMP_Text _endReasonText;
        TMP_Text _endStatsText;

        // Milestone 3: Circular Radar Minimap, Gear Strip, Crosshair, FPS Counter
        RectTransform _radarRoot;
        RectTransform _radarNorthPin;
        readonly List<RectTransform> _radarPredatorBlips = new List<RectTransform>();
        readonly List<RectTransform> _radarSignalBlips = new List<RectTransform>();
        RectTransform _radarWaterfallBlip;
        RectTransform _radarCaveBlip;
        RectTransform _radarBeaconBlip;
        TMP_Text _gearStatusText;
        TMP_Text _fpsText;
        GameObject _crosshairDot;

        // Smooth bar animation targets
        float _dispHealth = 1f, _dispHunger = 1f, _dispThirst = 1f, _dispStamina = 1f, _dispWarmth = 0.88f;
        float _toastHideTime;
        bool _isTransitioning;

        public float HealthBarFill => _healthFill != null ? _healthFill.fillAmount : 0f;
        public bool IsEndScreenActive => _endGroup != null && _endGroup.gameObject.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
            EnsureEventSystem();
            BuildCanvasHierarchy();
        }

        void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnStateChanged;
                GameLoop.Instance.ToastPosted += ShowToast;
                GameLoop.Instance.MilestoneTriggered += ShowMilestone;
            }
            if (PlayerSurvival.Instance != null)
            {
                PlayerSurvival.Instance.Damaged += OnPlayerDamaged;
                PlayerSurvival.Instance.FloatingTextRequested += SpawnFloatingText;
            }
            if (ShelterBuilder.Instance != null)
            {
                ShelterBuilder.Instance.BuildStateChanged += RefreshBuildHotbar;
            }
            if (PlayerCombat.Instance != null)
            {
                PlayerCombat.Instance.GearChanged += RefreshGearStatus;
            }

            ApplyStateInstant(GameLoop.Instance != null ? GameLoop.Instance.State : RunState.Title);
            RefreshBuildHotbar();
            RefreshGearStatus();
        }

        void OnDestroy()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
                GameLoop.Instance.ToastPosted -= ShowToast;
                GameLoop.Instance.MilestoneTriggered -= ShowMilestone;
            }
            if (PlayerSurvival.Instance != null)
            {
                PlayerSurvival.Instance.Damaged -= OnPlayerDamaged;
                PlayerSurvival.Instance.FloatingTextRequested -= SpawnFloatingText;
            }
            if (ShelterBuilder.Instance != null)
            {
                ShelterBuilder.Instance.BuildStateChanged -= RefreshBuildHotbar;
            }
            if (PlayerCombat.Instance != null)
            {
                PlayerCombat.Instance.GearChanged -= RefreshGearStatus;
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var loop = GameLoop.Instance;
            if (loop == null) return;

            if (loop.State == RunState.Title)
            {
                if (_titlePromptText != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f);
                    _titlePromptText.color = Palette.WithAlpha(Palette.UITextLight, Mathf.Lerp(0.45f, 1f, pulse));
                }

                bool anyKey = (kb != null && kb.anyKey.wasPressedThisFrame) ||
                              (mouse != null && mouse.leftButton.wasPressedThisFrame);
                if (anyKey && !_isTransitioning)
                {
                    SurvivalAudio.Instance?.PlayUIClick();
                    loop.StartRun();
                }
            }
            else if (loop.State == RunState.Playing || loop.State == RunState.Paused)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    SurvivalAudio.Instance?.PlayUIClick();
                    loop.TogglePause();
                }
            }
            else if (loop.State == RunState.Won || loop.State == RunState.Lost)
            {
                if (kb != null && (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                {
                    SurvivalAudio.Instance?.PlayUIClick();
                    loop.RestartRun();
                }
            }

            if (loop.State == RunState.Playing)
            {
                UpdateHUDValues();
            }

            if (_toastGroup != null && _toastGroup.alpha > 0f && Time.unscaledTime > _toastHideTime)
            {
                _toastGroup.alpha = Mathf.MoveTowards(_toastGroup.alpha, 0f, Time.unscaledDeltaTime * 2f);
            }
        }

        void UpdateHUDValues()
        {
            var p = PlayerSurvival.Instance;
            var loop = GameLoop.Instance;
            if (p == null || loop == null) return;

            float lerpRate = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            _dispHealth = Mathf.Lerp(_dispHealth, p.health / 100f, lerpRate);
            _dispHunger = Mathf.Lerp(_dispHunger, p.hunger / 100f, lerpRate);
            _dispThirst = Mathf.Lerp(_dispThirst, p.thirst / 100f, lerpRate);
            _dispStamina = Mathf.Lerp(_dispStamina, p.stamina / 100f, lerpRate);
            _dispWarmth = Mathf.Lerp(_dispWarmth, p.warmth / 100f, lerpRate);

            if (_healthFill != null) _healthFill.fillAmount = _dispHealth;
            if (_hungerFill != null) _hungerFill.fillAmount = _dispHunger;
            if (_thirstFill != null) _thirstFill.fillAmount = _dispThirst;
            if (_staminaFill != null) _staminaFill.fillAmount = _dispStamina;
            if (_warmthFill != null) _warmthFill.fillAmount = _dispWarmth;

            if (_woodText != null) _woodText.text = $"WOOD  {p.wood}";
            if (_stoneText != null) _stoneText.text = $"STONE  {p.stone}";
            if (_berryText != null) _berryText.text = $"BERRIES  {p.berries} [F]";
            if (_signalText != null) _signalText.text = $"PARTS  {p.signalParts}/{loop.requiredSignalParts}";

            if (_shelterBadgeText != null)
            {
                string roomsInfo = loop.ShelterRoomsCount > 0 ? $" • {loop.ShelterRoomsCount} ROOM(S)" : "";
                _shelterBadgeText.text = p.ShelterLabel + roomsInfo;
            }
            if (_shelterBadgeBg != null)
            {
                _shelterBadgeBg.color = p.IsSheltered
                    ? Palette.WithAlpha(Palette.FoliageCanopy, 0.88f)
                    : (p.IsNearCampfire ? Palette.WithAlpha(Palette.AccentFire, 0.85f) : Palette.WithAlpha(Palette.UIPanelDark, 0.82f));
            }

            if (_weatherDayText != null)
            {
                string w = WeatherAndDayCycle.Instance != null ? WeatherAndDayCycle.Instance.WeatherLabel : "SUNLIT CANOPY";
                _weatherDayText.text = $"DAY {loop.DayNumber}  •  {w}";
            }

            if (_objectiveText != null)
            {
                if (p.signalParts >= loop.requiredSignalParts)
                    _objectiveText.text = "GOAL: ACTIVATE THE RESCUE BEACON ON THE NW RIDGE!";
                else if (!loop.HasMultiRoomShelter)
                    _objectiveText.text = $"GOAL: BUILD MULTI-ROOM SHELTER ({loop.ShelterRoomsCount}/2 ROOMS) & FIND {loop.requiredSignalParts - p.signalParts} SIGNAL PARTS";
                else
                    _objectiveText.text = $"GOAL: COLLECT SIGNAL PARTS ({p.signalParts}/{loop.requiredSignalParts}) & REACH RESCUE BEACON";
            }

            if (_compassText != null)
            {
                _compassText.text = ComputeCompassLine(p.transform.position);
            }

            if (_promptPanel != null && _promptText != null)
            {
                bool showPrompt = !string.IsNullOrEmpty(p.CurrentPrompt);
                _promptPanel.SetActive(showPrompt);
                if (showPrompt) _promptText.text = p.CurrentPrompt;
            }

            UpdateRadarMinimap(p.transform.position);
            UpdateFpsAndCrosshair();
        }

        void UpdateFpsAndCrosshair()
        {
            if (_fpsText != null && PerformanceScaler.Instance != null)
            {
                bool show = PerformanceScaler.Instance.ShowFpsCounter;
                var panel = _fpsText.transform.parent.gameObject;
                if (panel.activeSelf != show) panel.SetActive(show);
                if (show && _fpsText.text != PerformanceScaler.Instance.Report)
                    _fpsText.text = PerformanceScaler.Instance.Report;
            }

            if (_crosshairDot != null)
            {
                bool fp = CameraRigController.Instance != null && CameraRigController.Instance.IsFirstPerson;
                bool bow = PlayerCombat.Instance != null && PlayerCombat.Instance.ActiveGear == EquippedGear.SurvivalBow;
                bool build = ShelterBuilder.Instance != null && ShelterBuilder.Instance.BuildModeActive;
                _crosshairDot.SetActive((fp || bow) && !build);
            }
        }

        void RefreshGearStatus()
        {
            if (_gearStatusText == null || PlayerCombat.Instance == null) return;
            var c = PlayerCombat.Instance;
            string gear = c.ActiveGear switch
            {
                EquippedGear.HuntingSpear => "SPEAR",
                EquippedGear.SurvivalBow => $"BOW ({c.arrows} ARR)",
                EquippedGear.JungleTorch => "TORCH (LIT)",
                _ => "HANDS"
            };
            string bowHint = c.hasBow ? $"[2] BOW({c.arrows})" : "[G] CRAFT BOW(3W 1S)";
            _gearStatusText.text = $"GEAR: {gear}  •  [1] SPEAR  •  {bowHint}  •  [T] TORCH  •  [V] CAM  •  [F5] SAVE";
        }

        void UpdateRadarMinimap(Vector3 playerPos)
        {
            if (_radarRoot == null) return;
            const float radarRadiusPx = 68f;
            const float radarRangeWorld = 72f;
            float camYaw = CameraRigController.Instance != null ? CameraRigController.Instance.CurrentYaw : 0f;
            float yawRad = camYaw * Mathf.Deg2Rad;
            float cos = Mathf.Cos(yawRad);
            float sin = Mathf.Sin(yawRad);

            Vector2 WorldToRadar(Vector3 worldPos, bool clampEdge)
            {
                float dx = worldPos.x - playerPos.x;
                float dz = worldPos.z - playerPos.z;
                // Rotate into camera-up space
                float rx = dx * cos - dz * sin;
                float ry = dx * sin + dz * cos;
                Vector2 v = new Vector2(rx, ry) / radarRangeWorld * radarRadiusPx;
                if (clampEdge && v.magnitude > radarRadiusPx - 5f)
                    v = v.normalized * (radarRadiusPx - 5f);
                return v;
            }

            if (_radarNorthPin != null)
            {
                Vector2 nDir = new Vector2(-sin, cos) * (radarRadiusPx - 6f);
                _radarNorthPin.anchoredPosition = nDir;
            }

            if (_radarWaterfallBlip != null)
                _radarWaterfallBlip.anchoredPosition = WorldToRadar(new Vector3(AmazonTerrainHeight.WaterfallPoolCenter.x, 0f, AmazonTerrainHeight.WaterfallPoolCenter.y), true);
            if (_radarCaveBlip != null)
                _radarCaveBlip.anchoredPosition = WorldToRadar(new Vector3(AmazonTerrainHeight.CaveEntranceCenter.x, 0f, AmazonTerrainHeight.CaveEntranceCenter.y), true);
            if (_radarBeaconBlip != null)
                _radarBeaconBlip.anchoredPosition = WorldToRadar(new Vector3(AmazonTerrainHeight.RescueBeaconCenter.x, 0f, AmazonTerrainHeight.RescueBeaconCenter.y), true);

            // Live red predator blips (Jaguars, Crocodiles, Anacondas)
            int pIdx = 0;
            for (int i = 0; i < WildlifeHealth.All.Count && pIdx < _radarPredatorBlips.Count; i++)
            {
                var w = WildlifeHealth.All[i];
                if (w == null || !w.IsAlive) continue;
                Vector3 delta = w.transform.position - playerPos;
                delta.y = 0f;
                if (delta.magnitude > radarRangeWorld) continue;
                _radarPredatorBlips[pIdx].gameObject.SetActive(true);
                _radarPredatorBlips[pIdx].anchoredPosition = WorldToRadar(w.transform.position, false);
                pIdx++;
            }
            for (; pIdx < _radarPredatorBlips.Count; pIdx++)
                _radarPredatorBlips[pIdx].gameObject.SetActive(false);

            // Cyan Signal Part blips
            int sIdx = 0;
            for (int i = 0; i < WorldResourceNode.All.Count && sIdx < _radarSignalBlips.Count; i++)
            {
                var n = WorldResourceNode.All[i];
                if (n == null || n.kind != ResourceKind.SignalPart || n.IsDepleted) continue;
                _radarSignalBlips[sIdx].gameObject.SetActive(true);
                _radarSignalBlips[sIdx].anchoredPosition = WorldToRadar(n.transform.position, true);
                sIdx++;
            }
            for (; sIdx < _radarSignalBlips.Count; sIdx++)
                _radarSignalBlips[sIdx].gameObject.SetActive(false);
        }

        string ComputeCompassLine(Vector3 playerPos)
        {
            // Point toward closest remaining Signal Part, or the Rescue Beacon once all parts are collected
            Vector3 targetPos = new Vector3(AmazonTerrainHeight.RescueBeaconCenter.x, 9f, AmazonTerrainHeight.RescueBeaconCenter.y);
            string targetName = "RESCUE BEACON";

            if (GameLoop.Instance != null && GameLoop.Instance.SignalPartsCollected < GameLoop.Instance.requiredSignalParts)
            {
                float best = float.MaxValue;
                var nodes = WorldResourceNode.All;
                for (int i = 0; i < nodes.Count; i++)
                {
                    if (nodes[i] != null && nodes[i].kind == ResourceKind.SignalPart && !nodes[i].IsDepleted)
                    {
                        float d = Vector3.Distance(playerPos, nodes[i].transform.position);
                        if (d < best)
                        {
                            best = d;
                            targetPos = nodes[i].transform.position;
                            targetName = "NEAREST SIGNAL PART";
                        }
                    }
                }
            }

            Vector3 delta = targetPos - playerPos;
            delta.y = 0f;
            float dist = delta.magnitude;
            string dir = CardinalDir(delta);
            return $"{targetName}: {dir} ({Mathf.RoundToInt(dist)}m)";
        }

        static string CardinalDir(Vector3 d)
        {
            float ang = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            if (ang < 0f) ang += 360f;
            if (ang < 22.5f || ang >= 337.5f) return "NORTH";
            if (ang < 67.5f) return "NE";
            if (ang < 112.5f) return "EAST";
            if (ang < 157.5f) return "SE";
            if (ang < 202.5f) return "SOUTH";
            if (ang < 247.5f) return "SW";
            if (ang < 292.5f) return "WEST";
            return "NW";
        }

        void RefreshBuildHotbar()
        {
            var sb = ShelterBuilder.Instance;
            bool active = sb != null && sb.BuildModeActive;
            if (_buildHelpText != null)
            {
                _buildHelpText.text = active
                    ? "[B] EXIT BUILD   •   [1-7] PIECE   •   [R] ROTATE   •   [CLICK/ENTER] PLACE   •   [X] REMOVE"
                    : "[WASD] MOVE  •  [SHIFT] SPRINT  •  [SPACE] JUMP  •  [E] INTERACT/DRINK  •  [F] EAT  •  [B] BUILD HOUSE  •  [ESC] PAUSE";
            }

            for (int i = 0; i < 7; i++)
            {
                if (_slotBgs[i] == null) continue;
                bool selected = active && sb != null && (int)sb.SelectedPiece == i;
                _slotBgs[i].color = selected
                    ? Palette.WithAlpha(Palette.AccentFire, 0.92f)
                    : (active ? Palette.WithAlpha(Palette.UIPanelMid, 0.90f) : Palette.WithAlpha(Palette.UIPanelDark, 0.72f));
                if (_slotTexts[i] != null)
                    _slotTexts[i].color = selected ? Palette.ShadowDeep : Palette.UITextLight;
            }
        }

        void OnStateChanged(RunState next)
        {
            StartCoroutine(TransitionToState(next));
        }

        IEnumerator TransitionToState(RunState next)
        {
            _isTransitioning = true;
            if (_fadeOverlay != null)
            {
                yield return Ease.Tween(0.15f, t =>
                {
                    _fadeOverlay.color = Palette.WithAlpha(Palette.ShadowDeep, t * 0.85f);
                }, Ease.OutCubic, unscaled: true);
            }

            ApplyStateInstant(next);

            if (_fadeOverlay != null)
            {
                yield return Ease.Tween(0.18f, t =>
                {
                    _fadeOverlay.color = Palette.WithAlpha(Palette.ShadowDeep, (1f - t) * 0.85f);
                }, Ease.OutCubic, unscaled: true);
            }
            _isTransitioning = false;
        }

        void ApplyStateInstant(RunState state)
        {
            SetGroup(_titleGroup, state == RunState.Title);
            SetGroup(_hudGroup, state == RunState.Playing || state == RunState.Paused);
            SetGroup(_pauseGroup, state == RunState.Paused);
            SetGroup(_endGroup, state == RunState.Won || state == RunState.Lost);

            if ((state == RunState.Won || state == RunState.Lost) && GameLoop.Instance != null)
            {
                bool won = state == RunState.Won;
                if (_endTitleText != null)
                {
                    _endTitleText.text = won ? "RESCUED FROM THE AMAZON!" : "LOST TO THE JUNGLE";
                    _endTitleText.color = won ? Palette.AccentBeacon : Palette.HazardCrimson;
                }
                if (_endReasonText != null)
                    _endReasonText.text = GameLoop.Instance.EndReason;
                if (_endStatsText != null)
                {
                    var l = GameLoop.Instance;
                    _endStatsText.text =
                        $"DAYS SURVIVED: {l.DayNumber}   •   TIME: {Mathf.FloorToInt(l.ElapsedSeconds)}s\n" +
                        $"SHELTER PIECES: {l.ShelterPiecesBuilt}   •   ROOMS BUILT: {l.ShelterRoomsCount}\n" +
                        $"SIGNAL PARTS: {l.SignalPartsCollected}/{l.requiredSignalParts}   •   SAVE: {l.CloudSaveStatus}";
                }
            }
        }

        static void SetGroup(CanvasGroup g, bool active)
        {
            if (g == null) return;
            g.gameObject.SetActive(active);
            g.alpha = active ? 1f : 0f;
            g.interactable = active;
            g.blocksRaycasts = active;
        }

        void ShowToast(string msg, Color color)
        {
            if (_toastText == null || _toastGroup == null) return;
            _toastText.text = msg;
            _toastText.color = color;
            _toastGroup.alpha = 1f;
            _toastHideTime = Time.unscaledTime + 4.2f;
        }

        void ShowMilestone(string title, string sub)
        {
            SurvivalAudio.Instance?.PlayMilestone();
            StartCoroutine(MilestoneRoutine(title, sub));
        }

        IEnumerator MilestoneRoutine(string title, string sub)
        {
            if (_flashOverlay != null)
            {
                StartCoroutine(Ease.Tween(0.14f, t =>
                {
                    _flashOverlay.color = Palette.WithAlpha(Palette.AccentFire, (1f - t) * 0.45f);
                }, Ease.OutCubic, unscaled: true));
            }

            if (_milestoneBanner != null && _milestoneTitle != null && _milestoneSub != null)
            {
                _milestoneTitle.text = title;
                _milestoneSub.text = sub;
                _milestoneBanner.gameObject.SetActive(true);
                yield return Ease.Tween(0.32f, t =>
                {
                    _milestoneBanner.localScale = Vector3.one * t;
                }, Ease.OutBack, unscaled: true);

                yield return new WaitForSecondsRealtime(2.0f);

                yield return Ease.Tween(0.22f, t =>
                {
                    _milestoneBanner.localScale = Vector3.one * (1f - t);
                }, Ease.OutCubic, unscaled: true);
                _milestoneBanner.gameObject.SetActive(false);
            }
        }

        void OnPlayerDamaged(float amt)
        {
            if (_flashOverlay == null) return;
            StartCoroutine(Ease.Tween(0.22f, t =>
            {
                _flashOverlay.color = Palette.WithAlpha(Palette.HazardCrimson, (1f - t) * 0.42f);
            }, Ease.OutCubic, unscaled: true));
        }

        void SpawnFloatingText(string text, Vector3 worldPos, Color color)
        {
            if (_hudGroup == null || Camera.main == null) return;
            var go = new GameObject("FloatingFeedback");
            go.transform.SetParent(_hudGroup.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360f, 44f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            StyleText(tmp, text, 24f, color, TextAlignmentOptions.Center);
            StartCoroutine(FloatRoutine(rt, tmp, worldPos));
        }

        IEnumerator FloatRoutine(RectTransform rt, TMP_Text tmp, Vector3 worldPos)
        {
            Color baseCol = tmp.color;
            yield return Ease.Tween(0.75f, t =>
            {
                if (rt == null || Camera.main == null) return;
                Vector3 wp = worldPos + Vector3.up * (t * 0.9f);
                Vector3 sp = Camera.main.WorldToScreenPoint(wp);
                if (sp.z > 0f)
                    rt.position = sp;
                tmp.color = Palette.WithAlpha(baseCol, 1f - t);
            }, Ease.OutCubic, unscaled: true);

            if (rt != null) Destroy(rt.gameObject);
        }

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        void BuildCanvasHierarchy()
        {
            var canvasGo = new GameObject("SurvivalCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            BuildHudLayer(canvasGo.transform);
            BuildTitleLayer(canvasGo.transform);
            BuildPauseLayer(canvasGo.transform);
            BuildEndLayer(canvasGo.transform);

            // Flash & Fade overlays on top
            _flashOverlay = CreateFullPanel(canvasGo.transform, "FlashOverlay", Palette.WithAlpha(Palette.AccentFire, 0f), raycast: false);
            _fadeOverlay = CreateFullPanel(canvasGo.transform, "FadeOverlay", Palette.WithAlpha(Palette.ShadowDeep, 0f), raycast: false);
        }

        void BuildTitleLayer(Transform parent)
        {
            var go = new GameObject("TitleScreen");
            go.transform.SetParent(parent, false);
            StretchFull(go.AddComponent<RectTransform>());
            _titleGroup = go.AddComponent<CanvasGroup>();

            // Subtle warm-dark rainforest scrim card behind text only so live 3D jungle shines through
            var card = CreateBoxPanel(go.transform, "TitleScrim", new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(920f, 220f), Palette.WithAlpha(Palette.UIPanelDark, 0.78f));
            var titleTmp = CreateText(card.transform, "GameTitle", "AMAZON SURVIVAL", 72f, Palette.AccentFire, TextAlignmentOptions.Center, new Vector2(0f, 32f), new Vector2(880f, 108f));
            titleTmp.characterSpacing = 5f;
            titleTmp.ForceMeshUpdate(true);
            var subTmp = CreateText(card.transform, "GameSubtitle", "LOST IN THE CANOPY  •  BUILD  •  SURVIVE  •  ESCAPE", 22f, Palette.UITextLight, TextAlignmentOptions.Center, new Vector2(0f, -48f), new Vector2(860f, 46f));
            subTmp.ForceMeshUpdate(true);

            var promptCard = CreateBoxPanel(go.transform, "PromptScrim", new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(620f, 64f), Palette.WithAlpha(Palette.UIPanelDark, 0.80f));
            _titlePromptText = CreateText(promptCard.transform, "StartPrompt", "PRESS ANY KEY OR CLICK TO SURVIVE", 22f, Palette.UITextLight, TextAlignmentOptions.Center, Vector2.zero, new Vector2(590f, 52f));
            _titlePromptText.characterSpacing = 3.5f;
            _titlePromptText.ForceMeshUpdate(true);
            Canvas.ForceUpdateCanvases();
        }

        void BuildHudLayer(Transform parent)
        {
            var go = new GameObject("GameplayHUD");
            go.transform.SetParent(parent, false);
            StretchFull(go.AddComponent<RectTransform>());
            _hudGroup = go.AddComponent<CanvasGroup>();

            // TOP-LEFT: Survival Vitals + Shelter Badge
            var vitalsCard = CreateBoxPanel(go.transform, "VitalsPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(185f, -155f), new Vector2(320f, 255f), Palette.WithAlpha(Palette.UIPanelDark, 0.80f));
            _healthFill = CreateStatBar(vitalsCard.transform, "Health", "heart", Palette.HazardCrimson, 86f);
            _hungerFill = CreateStatBar(vitalsCard.transform, "Hunger", "food", Palette.AccentBerry, 44f);
            _thirstFill = CreateStatBar(vitalsCard.transform, "Thirst", "water", Palette.RiverFoam, 2f);
            _staminaFill = CreateStatBar(vitalsCard.transform, "Stamina", "stamina", Palette.AccentBeacon, -40f);
            _warmthFill = CreateStatBar(vitalsCard.transform, "Warmth", "warmth", Palette.AccentFire, -82f);

            var badgeObj = CreateBoxPanel(go.transform, "ShelterBadge", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(185f, -310f), new Vector2(320f, 42f), Palette.WithAlpha(Palette.UIPanelDark, 0.82f));
            _shelterBadgeBg = badgeObj.GetComponent<Image>();
            var shelterIcon = CreateIcon(badgeObj.transform, "shelter", new Vector2(-132f, 0f), 26f, Palette.UITextLight);
            _shelterBadgeText = CreateText(badgeObj.transform, "ShelterBadgeText", "OUTDOORS", 16f, Palette.UITextLight, TextAlignmentOptions.Left, new Vector2(18f, 0f), new Vector2(260f, 34f));

            // TOP-CENTER: Objective + Compass + Weather/Day
            var objCard = CreateBoxPanel(go.transform, "ObjectivePanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(760f, 94f), Palette.WithAlpha(Palette.UIPanelDark, 0.78f));
            _weatherDayText = CreateText(objCard.transform, "WeatherDay", "DAY 1  •  SUNLIT CANOPY", 16f, Palette.SunWarm, TextAlignmentOptions.Center, new Vector2(0f, 26f), new Vector2(720f, 24f));
            _objectiveText = CreateText(objCard.transform, "ObjectiveText", "GOAL: BUILD MULTI-ROOM SHELTER & FIND 3 SIGNAL PARTS", 18f, Palette.UITextLight, TextAlignmentOptions.Center, new Vector2(0f, 0f), new Vector2(740f, 28f));
            _compassText = CreateText(objCard.transform, "CompassText", "NEAREST SIGNAL PART: NORTH (40m)", 15f, Palette.AccentBeacon, TextAlignmentOptions.Center, new Vector2(0f, -26f), new Vector2(720f, 24f));

            // TOP-RIGHT: Inventory Resources + FPS/Preset badge
            var invCard = CreateBoxPanel(go.transform, "InventoryPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-165f, -108f), new Vector2(280f, 168f), Palette.WithAlpha(Palette.UIPanelDark, 0.80f));
            _woodText = CreateResourceRow(invCard.transform, "wood", Palette.WoodPlank, "WOOD  10", 54f);
            _stoneText = CreateResourceRow(invCard.transform, "stone", Palette.StoneLight, "STONE  5", 18f);
            _berryText = CreateResourceRow(invCard.transform, "food", Palette.AccentBerry, "BERRIES  3 [F]", -18f);
            _signalText = CreateResourceRow(invCard.transform, "signal", Palette.AccentBeacon, "PARTS  0/3", -54f);

            var fpsCard = CreateBoxPanel(go.transform, "FpsPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-207f, -266f), new Vector2(364f, 136f), Palette.WithAlpha(Palette.UIPanelDark, 0.78f));
            _fpsText = CreateText(fpsCard.transform, "FpsText", "Sampling...", 16f, Palette.AccentBeacon, TextAlignmentOptions.Center, Vector2.zero, new Vector2(354f, 130f));

            // BOTTOM-LEFT: Far Cry–style Circular Jungle Radar Minimap
            BuildRadarMinimap(go.transform);

            // CENTER CROSSHAIR (First-Person / Bow Aim)
            _crosshairDot = CreateBoxPanel(go.transform, "AimCrosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f), Palette.WithAlpha(Palette.AccentFire, 0.90f));
            _crosshairDot.SetActive(false);

            // EQUIPPED GEAR & CRAFTING STRIP (above Build Hotbar)
            var gearStrip = CreateBoxPanel(go.transform, "GearStrip", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(980f, 30f), Palette.WithAlpha(Palette.UIPanelDark, 0.76f));
            _gearStatusText = CreateText(gearStrip.transform, "GearText", "GEAR: SPEAR  •  [1] SPEAR  •  [G] CRAFT BOW(3W 1S)  •  [T] TORCH  •  [V] CAM  •  [F5] SAVE", 13f, Palette.SunWarm, TextAlignmentOptions.Center, Vector2.zero, new Vector2(960f, 26f));

            // CONTEXT INTERACTION PROMPT
            _promptPanel = CreateBoxPanel(go.transform, "InteractPrompt", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 168f), new Vector2(540f, 44f), Palette.WithAlpha(Palette.UIPanelMid, 0.90f));
            _promptText = CreateText(_promptPanel.transform, "PromptText", "[E] Gather", 19f, Palette.SunWarm, TextAlignmentOptions.Center, Vector2.zero, new Vector2(520f, 40f));
            _promptPanel.SetActive(false);

            // TOAST MESSAGE
            var toastObj = CreateBoxPanel(go.transform, "ToastBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(740f, 42f), Palette.WithAlpha(Palette.UIPanelDark, 0.82f));
            _toastGroup = toastObj.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastText = CreateText(toastObj.transform, "ToastText", "", 17f, Palette.AccentFire, TextAlignmentOptions.Center, Vector2.zero, new Vector2(710f, 36f));

            // BOTTOM-CENTER: Modular Shelter Build Hotbar ("Ghor-er bhitor ghor")
            _buildBarPanel = CreateBoxPanel(go.transform, "BuildHotbar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 58f), new Vector2(1240f, 94f), Palette.WithAlpha(Palette.UIPanelDark, 0.84f));
            _buildHelpText = CreateText(_buildBarPanel.transform, "BuildHelp", "", 15f, Palette.UITextMuted, TextAlignmentOptions.Center, new Vector2(0f, 28f), new Vector2(1200f, 24f));

            float slotWidth = 166f;
            float startX = -slotWidth * 3f - 18f;
            for (int i = 0; i < 7; i++)
            {
                var slot = CreateBoxPanel(_buildBarPanel.transform, $"Slot_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(startX + i * (slotWidth + 6f), -14f), new Vector2(slotWidth, 42f), Palette.WithAlpha(Palette.UIPanelMid, 0.85f));
                _slotBgs[i] = slot.GetComponent<Image>();
                _slotTexts[i] = CreateText(slot.transform, $"SlotTxt_{i}", ShelterBuilder.GetPieceLabel((BuildPieceType)i), 14f, Palette.UITextLight, TextAlignmentOptions.Center, Vector2.zero, new Vector2(slotWidth - 8f, 36f));
            }

            // MILESTONE BANNER
            var mileObj = CreateBoxPanel(go.transform, "MilestoneBanner", new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(680f, 118f), Palette.WithAlpha(Palette.UIPanelDark, 0.90f));
            _milestoneBanner = mileObj.GetComponent<RectTransform>();
            _milestoneTitle = CreateText(mileObj.transform, "MilestoneTitle", "MILESTONE", 34f, Palette.AccentFire, TextAlignmentOptions.Center, new Vector2(0f, 20f), new Vector2(640f, 48f));
            _milestoneSub = CreateText(mileObj.transform, "MilestoneSub", "", 18f, Palette.UITextLight, TextAlignmentOptions.Center, new Vector2(0f, -24f), new Vector2(640f, 34f));
            mileObj.SetActive(false);
        }

        void BuildPauseLayer(Transform parent)
        {
            var go = new GameObject("PauseScreen");
            go.transform.SetParent(parent, false);
            StretchFull(go.AddComponent<RectTransform>());
            _pauseGroup = go.AddComponent<CanvasGroup>();
            CreateFullPanel(go.transform, "PauseDim", Palette.WithAlpha(Palette.ShadowDeep, 0.72f), raycast: true);

            var card = CreateBoxPanel(go.transform, "PauseCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 600f), Palette.WithAlpha(Palette.UIPanelDark, 0.95f));
            CreateText(card.transform, "PauseTitle", "PAUSED", 40f, Palette.AccentFire, TextAlignmentOptions.Center, new Vector2(0f, 248f), new Vector2(440f, 52f));

            _musicSlider = CreateLabeledSlider(card.transform, "AMBIENT / RAIN VOLUME", 172f, SurvivalAudio.Instance != null ? SurvivalAudio.Instance.musicVolume : 0.65f,
                v => SurvivalAudio.Instance?.SetMusicVolume(v));
            _sfxSlider = CreateLabeledSlider(card.transform, "SFX VOLUME", 104f, SurvivalAudio.Instance != null ? SurvivalAudio.Instance.sfxVolume : 0.8f,
                v => SurvivalAudio.Instance?.SetSfxVolume(v));

            string presetLbl = PerformanceScaler.Instance != null ? "GRAPHICS: " + PerformanceScaler.Instance.PresetDisplayName : "GRAPHICS: LOW";
            var qualBtnObj = CreateBoxPanel(card.transform, "QualityBtn", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(380f, 48f), Palette.UIPanelMid);
            var qBtn = qualBtnObj.AddComponent<Button>();
            qBtn.targetGraphic = qualBtnObj.GetComponent<Image>();
            _qualityBtnText = CreateText(qualBtnObj.transform, "QualityBtnLbl", presetLbl, 17f, Palette.AccentBeacon, TextAlignmentOptions.Center, Vector2.zero, new Vector2(364f, 40f));
            qBtn.onClick.AddListener(() =>
            {
                SurvivalAudio.Instance?.PlayUIClick();
                PerformanceScaler.Instance?.CyclePreset();
                if (_qualityBtnText != null && PerformanceScaler.Instance != null)
                    _qualityBtnText.text = "GRAPHICS: " + PerformanceScaler.Instance.PresetDisplayName;
            });

            CreateButton(card.transform, "SaveBtn", "SAVE [F5]", new Vector2(-98f, -38f), Palette.FoliageDeep, () =>
            {
                PersistentSaveSystem.Instance?.SaveWorld();
            }, 182f);
            CreateButton(card.transform, "LoadBtn", "LOAD [F9]", new Vector2(98f, -38f), Palette.UIPanelMid, () =>
            {
                PersistentSaveSystem.Instance?.LoadWorld();
                GameLoop.Instance?.ResumeRun();
            }, 182f);

            CreateButton(card.transform, "ResumeBtn", "RESUME SURVIVAL", new Vector2(0f, -104f), Palette.FoliageCanopy, () =>
            {
                SurvivalAudio.Instance?.PlayUIClick();
                GameLoop.Instance?.ResumeRun();
            }, 380f);
            CreateButton(card.transform, "RestartBtn", "RESTART EXPEDITION", new Vector2(0f, -166f), Palette.UIPanelMid, () =>
            {
                SurvivalAudio.Instance?.PlayUIClick();
                GameLoop.Instance?.RestartRun();
            }, 380f);
            CreateButton(card.transform, "QuitBtn", "QUIT GAME", new Vector2(0f, -228f), Palette.HazardCrimson, () =>
            {
                SurvivalAudio.Instance?.PlayUIClick();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }, 380f);
        }

        void BuildRadarMinimap(Transform parent)
        {
            var discSprite = CreateCircleSprite(128, Palette.WithAlpha(Palette.UIPanelDark, 0.86f), Palette.WithAlpha(Palette.UIBorder, 0.95f));
            var go = new GameObject("RadarMinimap");
            go.transform.SetParent(parent, false);
            _radarRoot = go.AddComponent<RectTransform>();
            _radarRoot.anchorMin = new Vector2(0f, 0f);
            _radarRoot.anchorMax = new Vector2(0f, 0f);
            _radarRoot.anchoredPosition = new Vector2(104f, 104f);
            _radarRoot.sizeDelta = new Vector2(158f, 158f);
            var img = go.AddComponent<Image>();
            img.sprite = discSprite;
            img.color = Palette.UITextLight;
            img.raycastTarget = false;

            // Player center arrow
            var centerPin = CreateBoxPanel(go.transform, "PlayerPin", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), Palette.UITextLight);
            centerPin.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // Rotating North marker
            var nObj = CreateBoxPanel(go.transform, "NorthPin", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 62f), new Vector2(20f, 20f), Palette.ShadowDeep);
            _radarNorthPin = nObj.GetComponent<RectTransform>();
            CreateText(nObj.transform, "NLbl", "N", 12f, Palette.AccentFire, TextAlignmentOptions.Center, Vector2.zero, new Vector2(18f, 18f));

            // Landmark pins (Waterfall = Blue, Cave = Tan, Beacon = Gold)
            _radarWaterfallBlip = CreateRadarDot(go.transform, "WaterfallPin", Palette.RiverFoam, 9f);
            _radarCaveBlip = CreateRadarDot(go.transform, "CavePin", Palette.ThatchRoof, 9f);
            _radarBeaconBlip = CreateRadarDot(go.transform, "BeaconPin", Palette.AccentFire, 10f);

            for (int i = 0; i < 10; i++)
            {
                var p = CreateRadarDot(go.transform, $"PredPin_{i}", Palette.HazardCrimson, 7f);
                p.gameObject.SetActive(false);
                _radarPredatorBlips.Add(p);
            }
            for (int i = 0; i < 3; i++)
            {
                var s = CreateRadarDot(go.transform, $"SigPin_{i}", Palette.AccentBeacon, 8f);
                s.gameObject.SetActive(false);
                _radarSignalBlips.Add(s);
            }
        }

        static RectTransform CreateRadarDot(Transform parent, string name, Color col, float size)
        {
            var go = CreateBoxPanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), col);
            return go.GetComponent<RectTransform>();
        }

        static Sprite CreateCircleSprite(int size, Color fill, Color ring)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var cols = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.98f) cols[y * size + x] = Palette.WithAlpha(Palette.ShadowDeep, 0f);
                    else if (r > 0.91f) cols[y * size + x] = ring;
                    else if (Mathf.Abs(r - 0.52f) < 0.015f) cols[y * size + x] = Palette.WithAlpha(ring, 0.35f);
                    else cols[y * size + x] = fill;
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        void BuildEndLayer(Transform parent)
        {
            var go = new GameObject("EndScreen");
            go.transform.SetParent(parent, false);
            StretchFull(go.AddComponent<RectTransform>());
            _endGroup = go.AddComponent<CanvasGroup>();
            CreateFullPanel(go.transform, "EndDim", Palette.WithAlpha(Palette.ShadowDeep, 0.78f), raycast: true);

            var card = CreateBoxPanel(go.transform, "EndCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 440f), Palette.WithAlpha(Palette.UIPanelDark, 0.96f));
            _endTitleText = CreateText(card.transform, "EndTitle", "RESCUED!", 44f, Palette.AccentBeacon, TextAlignmentOptions.Center, new Vector2(0f, 145f), new Vector2(640f, 64f));
            _endReasonText = CreateText(card.transform, "EndReason", "", 20f, Palette.UITextLight, TextAlignmentOptions.Center, new Vector2(0f, 74f), new Vector2(620f, 54f));
            _endStatsText = CreateText(card.transform, "EndStats", "", 19f, Palette.UITextMuted, TextAlignmentOptions.Center, new Vector2(0f, -14f), new Vector2(620f, 110f));

            CreateButton(card.transform, "EndRestartBtn", "PLAY AGAIN [R]", new Vector2(-135f, -145f), Palette.FoliageCanopy, () =>
            {
                SurvivalAudio.Instance?.PlayUIClick();
                GameLoop.Instance?.RestartRun();
            }, 240f);
            CreateButton(card.transform, "EndTitleBtn", "TITLE SCREEN", new Vector2(135f, -145f), Palette.UIPanelMid, () =>
            {
                SurvivalAudio.Instance?.PlayUIClick();
                GameLoop.Instance?.ReturnToTitle();
            }, 240f);
        }

        Image CreateStatBar(Transform parent, string label, string iconName, Color barColor, float y)
        {
            CreateIcon(parent, iconName, new Vector2(-132f, y), 26f, barColor);
            CreateText(parent, label + "Lbl", label.ToUpperInvariant(), 13f, Palette.UITextLight, TextAlignmentOptions.Left, new Vector2(-46f, y + 14f), new Vector2(120f, 18f));

            var bg = CreateBoxPanel(parent, label + "Bg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, y - 6f), new Vector2(246f, 15f), Palette.ShadowDeep);
            var fillGo = new GameObject(label + "Fill");
            fillGo.transform.SetParent(bg.transform, false);
            var rt = fillGo.AddComponent<RectTransform>();
            StretchFull(rt);
            var img = fillGo.AddComponent<Image>();
            img.sprite = ProceduralAssets.SolidSprite;
            img.color = barColor;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            return img;
        }

        TMP_Text CreateResourceRow(Transform parent, string iconName, Color tint, string initial, float y)
        {
            CreateIcon(parent, iconName, new Vector2(-108f, y), 26f, tint);
            return CreateText(parent, "Res_" + iconName, initial, 18f, Palette.UITextLight, TextAlignmentOptions.Left, new Vector2(22f, y), new Vector2(215f, 30f));
        }

        Slider CreateLabeledSlider(Transform parent, string label, float y, float initial, UnityEngine.Events.UnityAction<float> onChanged)
        {
            CreateText(parent, label + "Txt", label, 16f, Palette.UITextLight, TextAlignmentOptions.Left, new Vector2(0f, y + 22f), new Vector2(380f, 24f));

            var sliderGo = new GameObject("Slider_" + label);
            sliderGo.transform.SetParent(parent, false);
            var rt = sliderGo.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, y - 6f);
            rt.sizeDelta = new Vector2(380f, 26f);

            var bg = CreateBoxPanel(sliderGo.transform, "Bg", new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero, Palette.ShadowDeep);
            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            StretchFull(fillArea.AddComponent<RectTransform>());
            var fill = CreateBoxPanel(fillArea.transform, "Fill", new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero, Palette.AccentFire);

            var handleArea = new GameObject("HandleArea");
            handleArea.transform.SetParent(sliderGo.transform, false);
            StretchFull(handleArea.AddComponent<RectTransform>());
            var handle = CreateBoxPanel(handleArea.transform, "Handle", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 28f), Palette.UITextLight);

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initial;
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        void CreateButton(Transform parent, string name, string label, Vector2 pos, Color bgColor, UnityEngine.Events.UnityAction onClick, float width = 340f)
        {
            var obj = CreateBoxPanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(width, 52f), bgColor);
            var btn = obj.AddComponent<Button>();
            var cols = btn.colors;
            cols.normalColor = bgColor;
            cols.highlightedColor = Color.Lerp(bgColor, Palette.AccentFire, 0.35f);
            cols.pressedColor = Palette.ShadowDeep;
            cols.selectedColor = cols.highlightedColor;
            btn.colors = cols;
            btn.targetGraphic = obj.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            CreateText(obj.transform, name + "Lbl", label, 19f, Palette.UITextLight, TextAlignmentOptions.Center, Vector2.zero, new Vector2(width - 16f, 44f));
        }

        static Image CreateIcon(Transform parent, string iconName, Vector2 pos, float size, Color tint)
        {
            var go = new GameObject("Icon_" + iconName);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            var img = go.AddComponent<Image>();
            img.sprite = ProceduralAssets.GetIcon(iconName);
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        static GameObject CreateBoxPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = ProceduralAssets.SolidSprite;
            img.color = color;
            return go;
        }

        static Image CreateFullPanel(Transform parent, string name, Color color, bool raycast)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            StretchFull(go.AddComponent<RectTransform>());
            var img = go.AddComponent<Image>();
            img.sprite = ProceduralAssets.SolidSprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        static TMP_Text CreateText(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 boxSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = boxSize;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            StyleText(tmp, text, size, color, align);
            return tmp;
        }

        static void StyleText(TMP_Text tmp, string text, float size, Color color, TextAlignmentOptions align)
        {
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 2.0f;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.outlineWidth = 0.05f;
            tmp.outlineColor = Palette.ShadowDeep;
            tmp.textWrappingMode = TextWrappingModes.Normal;
        }

        static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
