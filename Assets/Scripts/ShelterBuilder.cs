using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AmazonSurvival
{
    public enum BuildPieceType
    {
        Foundation = 0,
        ExteriorWall = 1,
        DoorwayWall = 2,
        InnerRoomWall = 3,
        ThatchRoof = 4,
        Campfire = 5,
        ShelterBed = 6
    }

    public class PlacedShelterPiece
    {
        public BuildPieceType type;
        public GameObject root;
        public Vector3 position;
        public float yaw;
        public int woodCost;
        public int stoneCost;
    }

    /// <summary>
    /// Modular Amazon Shelter Building System supporting multi-room ("ghor-er bhitor ghor")
    /// construction: Foundations, Exterior Log Walls, Doorways, Interior Partition Walls (inner rooms),
    /// Palm-Thatch Roofs (real walk-in shelter detection), Campfire Hearths, and Beds.
    /// </summary>
    public class ShelterBuilder : MonoBehaviour
    {
        public static ShelterBuilder Instance { get; private set; }

        public const float CellSize = 4f;
        public const float WallHeight = 3.0f;

        public Material customBarkMat;
        public Material customPlankMat;
        public Material customStoneMat;

        public bool BuildModeActive { get; private set; }
        public BuildPieceType SelectedPiece { get; private set; } = BuildPieceType.Foundation;
        public float PlacementYaw { get; private set; }
        public int PlacedCount => _placed.Count;

        public event Action BuildStateChanged;

        readonly List<PlacedShelterPiece> _placed = new List<PlacedShelterPiece>();
        GameObject _ghostRoot;
        BuildPieceType _ghostType = (BuildPieceType)(-1);
        Vector3 _ghostPos;
        bool _ghostValid;
        Transform _shelterContainer;

        static readonly string[] PieceNames =
        {
            "1: Floor (2W)",
            "2: Wall (2W)",
            "3: Door (2W)",
            "4: Inner Room",
            "5: Roof (2W 1S)",
            "6: Fire (2W 2S)",
            "7: Bed (3W)"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
            var containerGo = new GameObject("BuiltShelters");
            _shelterContainer = containerGo.transform;
        }

        public static string GetPieceLabel(BuildPieceType type) => PieceNames[(int)type];

        public static void GetPieceCost(BuildPieceType type, out int woodCost, out int stoneCost)
        {
            switch (type)
            {
                case BuildPieceType.Foundation: woodCost = 2; stoneCost = 0; break;
                case BuildPieceType.ExteriorWall: woodCost = 2; stoneCost = 0; break;
                case BuildPieceType.DoorwayWall: woodCost = 2; stoneCost = 0; break;
                case BuildPieceType.InnerRoomWall: woodCost = 2; stoneCost = 0; break;
                case BuildPieceType.ThatchRoof: woodCost = 2; stoneCost = 1; break;
                case BuildPieceType.Campfire: woodCost = 2; stoneCost = 2; break;
                case BuildPieceType.ShelterBed: woodCost = 3; stoneCost = 0; break;
                default: woodCost = 2; stoneCost = 0; break;
            }
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing)
            {
                SetGhostVisible(false);
                return;
            }

            HandleBuildInputs();
            if (BuildModeActive)
            {
                UpdateGhostPreview();
            }
            else
            {
                SetGhostVisible(false);
            }
        }

        void HandleBuildInputs()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;

            if (kb.bKey.wasPressedThisFrame)
            {
                BuildModeActive = !BuildModeActive;
                SurvivalAudio.Instance?.PlayUIClick();
                BuildStateChanged?.Invoke();
                if (BuildModeActive)
                    GameLoop.Instance?.PostToast("Build Mode ON — [1-7] Piece, [R] Rotate, [LMB/Enter] Place, [X] Remove", Palette.AccentBeacon);
            }

            if (!BuildModeActive) return;

            if (kb.digit1Key.wasPressedThisFrame) SelectPiece(BuildPieceType.Foundation);
            if (kb.digit2Key.wasPressedThisFrame) SelectPiece(BuildPieceType.ExteriorWall);
            if (kb.digit3Key.wasPressedThisFrame) SelectPiece(BuildPieceType.DoorwayWall);
            if (kb.digit4Key.wasPressedThisFrame) SelectPiece(BuildPieceType.InnerRoomWall);
            if (kb.digit5Key.wasPressedThisFrame) SelectPiece(BuildPieceType.ThatchRoof);
            if (kb.digit6Key.wasPressedThisFrame) SelectPiece(BuildPieceType.Campfire);
            if (kb.digit7Key.wasPressedThisFrame) SelectPiece(BuildPieceType.ShelterBed);

            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 10f)
                {
                    int idx = ((int)SelectedPiece + (scroll > 0f ? -1 : 1) + 7) % 7;
                    SelectPiece((BuildPieceType)idx);
                }
            }

            if (kb.rKey.wasPressedThisFrame)
            {
                PlacementYaw = (PlacementYaw + 90f) % 360f;
                SurvivalAudio.Instance?.PlayUIClick();
            }

            bool placePressed = (mouse != null && mouse.leftButton.wasPressedThisFrame) || kb.enterKey.wasPressedThisFrame;
            if (placePressed)
            {
                TryPlacePiece(SelectedPiece, _ghostPos, PlacementYaw, free: false);
            }

            bool removePressed = (mouse != null && mouse.rightButton.wasPressedThisFrame) || kb.xKey.wasPressedThisFrame;
            if (removePressed)
            {
                TryRemoveNearestToAim();
            }
        }

        public void SelectPiece(BuildPieceType type)
        {
            SelectedPiece = type;
            SurvivalAudio.Instance?.PlayUIClick();
            BuildStateChanged?.Invoke();
        }

        void UpdateGhostPreview()
        {
            if (PlayerSurvival.Instance == null) return;

            if (_ghostRoot == null || _ghostType != SelectedPiece)
            {
                if (_ghostRoot != null) Destroy(_ghostRoot);
                _ghostRoot = BuildPieceVisual(SelectedPiece, isGhost: true);
                _ghostType = SelectedPiece;
            }

            SetGhostVisible(true);

            Transform playerTf = PlayerSurvival.Instance.transform;
            Vector3 aimPoint = playerTf.position + playerTf.forward * 4.5f;
            _ghostPos = ComputeSnappedPosition(SelectedPiece, aimPoint, PlacementYaw);

            GetPieceCost(SelectedPiece, out int wc, out int sc);
            bool hasRes = PlayerSurvival.Instance.wood >= wc && PlayerSurvival.Instance.stone >= sc;
            bool notInRiver = !AmazonTerrainHeight.IsInRiver(_ghostPos.x, _ghostPos.z);
            _ghostValid = hasRes && notInRiver;

            _ghostRoot.transform.position = _ghostPos;
            _ghostRoot.transform.rotation = Quaternion.Euler(0f, PlacementYaw, 0f);

            Material ghostMat = ProceduralAssets.GetTransparentMaterial(
                _ghostValid ? "GhostValid" : "GhostInvalid",
                Palette.WithAlpha(_ghostValid ? Palette.GhostValid : Palette.GhostInvalid, 0.45f));

            var rends = _ghostRoot.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < rends.Length; i++) rends[i].sharedMaterial = ghostMat;
        }

        void SetGhostVisible(bool visible)
        {
            if (_ghostRoot != null && _ghostRoot.activeSelf != visible)
                _ghostRoot.SetActive(visible);
        }

        Vector3 ComputeSnappedPosition(BuildPieceType type, Vector3 aim, float yaw)
        {
            float gx = Mathf.Round(aim.x / CellSize) * CellSize;
            float gz = Mathf.Round(aim.z / CellSize) * CellSize;

            // Snap Y to an existing nearby foundation if present, else terrain height
            float baseY = AmazonTerrainHeight.GetHeight(gx, gz);
            if (TryFindFoundationHeight(gx, gz, out float foundY))
                baseY = foundY;

            switch (type)
            {
                case BuildPieceType.Foundation:
                    return new Vector3(gx, baseY + 0.25f, gz);

                case BuildPieceType.ExteriorWall:
                case BuildPieceType.DoorwayWall:
                {
                    Vector3 forwardEdge = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (CellSize * 0.5f);
                    return new Vector3(gx + forwardEdge.x, baseY + 0.35f, gz + forwardEdge.z);
                }

                case BuildPieceType.InnerRoomWall:
                    // Snaps straight across the center OR cell edge to subdivide a house into inner rooms!
                    return new Vector3(gx, baseY + 0.35f, gz);

                case BuildPieceType.ThatchRoof:
                    return new Vector3(gx, baseY + 0.35f + WallHeight, gz);

                case BuildPieceType.Campfire:
                case BuildPieceType.ShelterBed:
                    return new Vector3(Mathf.Round(aim.x * 2f) * 0.5f, baseY + 0.35f, Mathf.Round(aim.z * 2f) * 0.5f);

                default:
                    return new Vector3(gx, baseY, gz);
            }
        }

        bool TryFindFoundationHeight(float x, float z, out float topY)
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                if (_placed[i].type == BuildPieceType.Foundation)
                {
                    float dx = Mathf.Abs(_placed[i].position.x - x);
                    float dz = Mathf.Abs(_placed[i].position.z - z);
                    if (dx <= CellSize * 1.1f && dz <= CellSize * 1.1f)
                    {
                        topY = _placed[i].position.y;
                        return true;
                    }
                }
            }
            topY = 0f;
            return false;
        }

        public bool TryPlacePiece(BuildPieceType type, Vector3 worldPos, float yawDeg, bool free = false)
        {
            GetPieceCost(type, out int wc, out int sc);
            if (!free)
            {
                if (PlayerSurvival.Instance == null || !PlayerSurvival.Instance.SpendResources(wc, sc))
                {
                    GameLoop.Instance?.PostToast($"Need {wc} Wood" + (sc > 0 ? $" & {sc} Stone" : "") + " to build!", Palette.HazardCrimson);
                    SurvivalAudio.Instance?.PlayHurt();
                    return false;
                }
            }

            if (AmazonTerrainHeight.IsInRiver(worldPos.x, worldPos.z))
            {
                if (!free && PlayerSurvival.Instance != null) PlayerSurvival.Instance.RefundResources(wc, sc);
                GameLoop.Instance?.PostToast("Cannot build inside deep river rapids!", Palette.HazardCrimson);
                return false;
            }

            GameObject go = BuildPieceVisual(type, isGhost: false);
            go.transform.SetParent(_shelterContainer, true);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            _placed.Add(new PlacedShelterPiece
            {
                type = type,
                root = go,
                position = worldPos,
                yaw = yawDeg,
                woodCost = free ? 0 : wc,
                stoneCost = free ? 0 : sc
            });

            StartCoroutine(Ease.Tween(0.18f, t =>
            {
                if (go != null) go.transform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1f, t);
            }, Ease.OutBack, unscaled: false));

            SurvivalAudio.Instance?.PlayBuildSnap();
            SurvivalVFX.Instance?.EmitBuildSnap(worldPos + Vector3.up * 0.8f);
            CameraRigController.Instance?.TriggerShake(0.15f);

            RecomputeShelterSummary();
            BuildStateChanged?.Invoke();
            return true;
        }

        void TryRemoveNearestToAim()
        {
            if (PlayerSurvival.Instance == null || _placed.Count == 0) return;
            Vector3 aim = PlayerSurvival.Instance.transform.position + PlayerSurvival.Instance.transform.forward * 3.8f;
            int bestIdx = -1;
            float bestDist = 4.2f;
            for (int i = 0; i < _placed.Count; i++)
            {
                float d = Vector3.Distance(aim, _placed[i].position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIdx = i;
                }
            }
            if (bestIdx >= 0)
            {
                var p = _placed[bestIdx];
                if (p.root != null) Destroy(p.root);
                PlayerSurvival.Instance.RefundResources(p.woodCost, p.stoneCost);
                _placed.RemoveAt(bestIdx);
                SurvivalAudio.Instance?.PlayChop();
                GameLoop.Instance?.PostToast("Dismantled piece & refunded materials.", Palette.WoodPlank);
                RecomputeShelterSummary();
                BuildStateChanged?.Invoke();
            }
        }

        void RecomputeShelterSummary()
        {
            int roofs = 0;
            int innerWalls = 0;
            int walls = 0;
            bool hasFire = false;
            for (int i = 0; i < _placed.Count; i++)
            {
                switch (_placed[i].type)
                {
                    case BuildPieceType.ThatchRoof: roofs++; break;
                    case BuildPieceType.InnerRoomWall: innerWalls++; break;
                    case BuildPieceType.ExteriorWall:
                    case BuildPieceType.DoorwayWall: walls++; break;
                    case BuildPieceType.Campfire: hasFire = true; break;
                }
            }
            bool hasRoofed = roofs >= 1;
            int rooms = hasRoofed ? (1 + innerWalls) : (walls >= 2 && innerWalls >= 1 ? 2 : 0);
            GameLoop.Instance?.UpdateShelterStats(_placed.Count, rooms, hasRoofed, hasFire);
        }

        public void QueryPlayerShelterState(Vector3 playerPos, out bool isSheltered, out bool isNearCampfire, out string label)
        {
            isSheltered = false;
            isNearCampfire = false;
            bool nearInnerPartition = false;

            for (int i = 0; i < _placed.Count; i++)
            {
                var p = _placed[i];
                if (p.type == BuildPieceType.ThatchRoof)
                {
                    float dx = Mathf.Abs(playerPos.x - p.position.x);
                    float dz = Mathf.Abs(playerPos.z - p.position.z);
                    float dy = p.position.y - playerPos.y;
                    if (dx <= CellSize * 0.62f && dz <= CellSize * 0.62f && dy > 0.3f && dy < 4.5f)
                        isSheltered = true;
                }
                else if (p.type == BuildPieceType.InnerRoomWall)
                {
                    if (Vector3.Distance(playerPos, p.position) < CellSize * 1.15f)
                        nearInnerPartition = true;
                }
                else if (p.type == BuildPieceType.Campfire)
                {
                    if (Vector3.Distance(playerPos, p.position) < 6.0f)
                        isNearCampfire = true;
                }
            }

            if (isSheltered && nearInnerPartition)
                label = isNearCampfire ? "INNER ROOM • WARM" : "INNER ROOM • SHELTERED";
            else if (isSheltered)
                label = isNearCampfire ? "IN SHELTER • WARM" : "IN SHELTER • SAFE";
            else if (isNearCampfire)
                label = "CAMPFIRE WARMTH";
            else
                label = "OUTDOORS";
        }

        public bool IsNearBed(Vector3 playerPos, float radius)
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                if (_placed[i].type == BuildPieceType.ShelterBed &&
                    Vector3.Distance(playerPos, _placed[i].position) <= radius)
                    return true;
            }
            return false;
        }

        public bool IsPointNearShelterOrFire(Vector3 point, float radius)
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                var t = _placed[i].type;
                if ((t == BuildPieceType.ThatchRoof || t == BuildPieceType.Campfire) &&
                    Vector3.Distance(point, _placed[i].position) <= radius)
                    return true;
            }
            return false;
        }

        public void ExportPieces(List<SavedShelterPiece> output)
        {
            output.Clear();
            for (int i = 0; i < _placed.Count; i++)
            {
                output.Add(new SavedShelterPiece
                {
                    type = (int)_placed[i].type,
                    pos = _placed[i].position,
                    yaw = _placed[i].yaw
                });
            }
        }

        public void ImportPieces(List<SavedShelterPiece> saved)
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                if (_placed[i].root != null) Destroy(_placed[i].root);
            }
            _placed.Clear();
            if (saved != null)
            {
                for (int i = 0; i < saved.Count; i++)
                {
                    TryPlacePiece((BuildPieceType)saved[i].type, saved[i].pos, saved[i].yaw, free: true);
                }
            }
            RecomputeShelterSummary();
            BuildStateChanged?.Invoke();
        }

        GameObject BuildPieceVisual(BuildPieceType type, bool isGhost)
        {
            var root = new GameObject("Shelter_" + type);
            Material woodBark = customBarkMat != null ? customBarkMat : ProceduralAssets.GetLitMaterial("WoodBark", Palette.WoodBark, 0.2f);
            Material woodPlank = customPlankMat != null ? customPlankMat : ProceduralAssets.GetLitMaterial("WoodPlank", Palette.WoodPlank, 0.25f);
            Material woodInner = customPlankMat != null ? customPlankMat : ProceduralAssets.GetLitMaterial("WoodInterior", Palette.WoodInterior, 0.25f);
            Material thatch = ProceduralAssets.GetLitMaterial("ThatchRoof", Palette.ThatchRoof, 0.15f);
            Material stoneMat = customStoneMat != null ? customStoneMat : ProceduralAssets.GetLitMaterial("StoneRuins", Palette.StoneRuins, 0.2f);
            Material emberMat = ProceduralAssets.GetLitMaterial("AccentFire", Palette.AccentFire, 0.4f, 0f, emissive: true, emissionIntensity: 2.2f);
            Material fabricMat = ProceduralAssets.GetLitMaterial("CharacterSecondary", Palette.CharacterSecondary, 0.15f);

            switch (type)
            {
                case BuildPieceType.Foundation:
                    AddBox(root, "Deck", new Vector3(0f, 0f, 0f), new Vector3(CellSize, 0.24f, CellSize), woodPlank, !isGhost);
                    // Baseboard trim & corner support stilts so raised decks sit solidly on uneven ground
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            AddBox(root, "Stilt", new Vector3(sx * 1.82f, -0.7f, sz * 1.82f), new Vector3(0.28f, 1.5f, 0.28f), woodBark, !isGhost);
                        }
                    }
                    break;

                case BuildPieceType.ExteriorWall:
                    AddBox(root, "WallBody", new Vector3(0f, WallHeight * 0.5f, 0f), new Vector3(CellSize, WallHeight, 0.26f), woodBark, !isGhost);
                    AddBox(root, "Baseboard", new Vector3(0f, 0.14f, 0f), new Vector3(CellSize + 0.08f, 0.28f, 0.34f), woodPlank, false);
                    AddBox(root, "TopBeam", new Vector3(0f, WallHeight - 0.12f, 0f), new Vector3(CellSize + 0.08f, 0.24f, 0.34f), woodPlank, false);
                    break;

                case BuildPieceType.DoorwayWall:
                    // Left & right jambs + top lintel — wide 1.6m walk-through opening
                    AddBox(root, "LeftPillar", new Vector3(-1.4f, WallHeight * 0.5f, 0f), new Vector3(1.2f, WallHeight, 0.28f), woodBark, !isGhost);
                    AddBox(root, "RightPillar", new Vector3(1.4f, WallHeight * 0.5f, 0f), new Vector3(1.2f, WallHeight, 0.28f), woodBark, !isGhost);
                    AddBox(root, "Lintel", new Vector3(0f, WallHeight - 0.45f, 0f), new Vector3(1.6f, 0.9f, 0.28f), woodPlank, !isGhost);
                    AddBox(root, "FrameTrim", new Vector3(0f, WallHeight - 0.88f, 0f), new Vector3(1.72f, 0.14f, 0.36f), woodInner, false);
                    break;

                case BuildPieceType.InnerRoomWall:
                    // Lighter cedar interior partition wall with an inner doorway ("ghor-er bhitor ghor")
                    AddBox(root, "InnerLeft", new Vector3(-1.35f, WallHeight * 0.5f, 0f), new Vector3(1.3f, WallHeight, 0.20f), woodInner, !isGhost);
                    AddBox(root, "InnerRight", new Vector3(1.35f, WallHeight * 0.5f, 0f), new Vector3(1.3f, WallHeight, 0.20f), woodInner, !isGhost);
                    AddBox(root, "InnerHeader", new Vector3(0f, WallHeight - 0.45f, 0f), new Vector3(1.4f, 0.9f, 0.20f), woodPlank, !isGhost);
                    AddBox(root, "InnerTrimL", new Vector3(-0.72f, 1.05f, 0f), new Vector3(0.12f, 2.1f, 0.28f), woodBark, false);
                    AddBox(root, "InnerTrimR", new Vector3(0.72f, 1.05f, 0f), new Vector3(0.12f, 2.1f, 0.28f), woodBark, false);
                    break;

                case BuildPieceType.ThatchRoof:
                    AddBox(root, "RoofSlab", new Vector3(0f, 0.18f, 0f), new Vector3(CellSize + 0.45f, 0.26f, CellSize + 0.45f), thatch, !isGhost);
                    AddBox(root, "RoofRidge", new Vector3(0f, 0.45f, 0f), new Vector3(CellSize + 0.25f, 0.32f, CellSize * 0.55f), thatch, false);
                    AddBox(root, "RafterA", new Vector3(0f, 0.02f, -1.4f), new Vector3(CellSize + 0.1f, 0.16f, 0.18f), woodBark, false);
                    AddBox(root, "RafterB", new Vector3(0f, 0.02f, 1.4f), new Vector3(CellSize + 0.1f, 0.16f, 0.18f), woodBark, false);
                    break;

                case BuildPieceType.Campfire:
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = i * Mathf.PI * 0.25f;
                        AddBox(root, "RingStone", new Vector3(Mathf.Cos(ang) * 0.55f, 0.12f, Mathf.Sin(ang) * 0.55f),
                            new Vector3(0.28f, 0.22f, 0.28f), stoneMat, false);
                    }
                    var logA = AddBox(root, "LogA", new Vector3(0f, 0.15f, 0f), new Vector3(0.85f, 0.14f, 0.14f), woodBark, false);
                    logA.transform.localRotation = Quaternion.Euler(0f, 35f, 12f);
                    var logB = AddBox(root, "LogB", new Vector3(0f, 0.15f, 0f), new Vector3(0.85f, 0.14f, 0.14f), woodBark, false);
                    logB.transform.localRotation = Quaternion.Euler(0f, -40f, -12f);

                    var ember = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    ember.name = "EmberCore";
                    ember.transform.SetParent(root.transform, false);
                    ember.transform.localPosition = new Vector3(0f, 0.26f, 0f);
                    ember.transform.localScale = new Vector3(0.42f, 0.52f, 0.42f);
                    Destroy(ember.GetComponent<Collider>());
                    ember.GetComponent<Renderer>().sharedMaterial = emberMat;

                    if (!isGhost)
                    {
                        var lightGo = new GameObject("CampfireLight");
                        lightGo.transform.SetParent(root.transform, false);
                        lightGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                        var pt = lightGo.AddComponent<Light>();
                        pt.type = LightType.Point;
                        pt.color = Palette.AccentFire;
                        pt.intensity = 5.5f;
                        pt.range = 13f;
                        pt.shadows = LightShadows.None;
                    }
                    break;

                case BuildPieceType.ShelterBed:
                    AddBox(root, "BedFrame", new Vector3(0f, 0.26f, 0f), new Vector3(1.15f, 0.22f, 2.05f), woodBark, !isGhost);
                    AddBox(root, "Mattress", new Vector3(0f, 0.44f, 0f), new Vector3(1.05f, 0.18f, 1.92f), thatch, false);
                    AddBox(root, "Pillow", new Vector3(0f, 0.58f, 0.68f), new Vector3(0.82f, 0.16f, 0.42f), fabricMat, false);
                    break;
            }

            return root;
        }

        static GameObject AddBox(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
            }
            return go;
        }
    }
}
