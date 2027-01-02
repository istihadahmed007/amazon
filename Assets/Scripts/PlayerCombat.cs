using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AmazonSurvival
{
    public enum EquippedGear
    {
        Hands = 0,
        HuntingSpear = 1,
        SurvivalBow = 2,
        JungleTorch = 3
    }

    /// <summary>
    /// Crafting, equipment, first-person held viewmodel (Bow, Hunting Spear, Burning Torch),
    /// melee thrusting, and gravity-arced bow shooting against Amazon wildlife.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        public static PlayerCombat Instance { get; private set; }

        public bool hasSpear = true; // Starter survival spear salvaged from the crash
        public bool hasBow = false;
        public bool hasTorch = true;
        public int arrows = 6;
        public GameObject bowModelPrefab;
        public GameObject spearModelPrefab;
        public GameObject torchModelPrefab;
        public EquippedGear ActiveGear { get; private set; } = EquippedGear.HuntingSpear;
        public bool IsTorchLit => ActiveGear == EquippedGear.JungleTorch && hasTorch;

        public event Action GearChanged;

        Transform _fpAnchor;
        GameObject _fpSpear;
        GameObject _fpBow;
        GameObject _fpTorch;
        Light _torchLight;

        GameObject _tpSpear;
        GameObject _tpBow;
        GameObject _tpTorch;

        float _attackCooldown;
        bool _isAnimatingAttack;
        public bool Attacking => _isAnimatingAttack;
        Vector3 _fpBaseLocalPos = new Vector3(0.24f, -0.20f, 0.44f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            BuildHeldVisuals();
            RefreshGearVisuals();
            GearChanged?.Invoke();
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing)
            {
                SetFirstPersonVisualsVisible(false);
                return;
            }

            if (_attackCooldown > 0f) _attackCooldown -= Time.deltaTime;

            bool buildMode = ShelterBuilder.Instance != null && ShelterBuilder.Instance.BuildModeActive;
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null && !buildMode)
            {
                if (kb.digit1Key.wasPressedThisFrame) Equip(EquippedGear.HuntingSpear);
                if (kb.digit2Key.wasPressedThisFrame) Equip(EquippedGear.SurvivalBow);
                if (kb.digit3Key.wasPressedThisFrame || kb.tKey.wasPressedThisFrame)
                    Equip(ActiveGear == EquippedGear.JungleTorch ? EquippedGear.HuntingSpear : EquippedGear.JungleTorch);
                if (kb.gKey.wasPressedThisFrame) CraftOrRefillBow();
            }

            // Flicker torch light warmly & keep player warm when holding lit torch
            if (_torchLight != null)
            {
                _torchLight.enabled = IsTorchLit;
                if (IsTorchLit)
                {
                    _torchLight.intensity = 5.2f + Mathf.Sin(Time.time * 14f) * 0.65f;
                    if (PlayerSurvival.Instance != null)
                        PlayerSurvival.Instance.warmth = Mathf.Min(100f, PlayerSurvival.Instance.warmth + 4.5f * Time.deltaTime);
                }
            }

            UpdateViewmodelPose();

            // Left-Click attacks when not in Build Mode
            if (!buildMode && mouse != null && mouse.leftButton.wasPressedThisFrame && _attackCooldown <= 0f)
            {
                PerformPrimaryAction();
            }
        }

        public void Equip(EquippedGear gear)
        {
            if (gear == EquippedGear.SurvivalBow && !hasBow)
            {
                GameLoop.Instance?.PostToast("Bow not crafted yet! Press [G] to craft Survival Bow (3 Wood, 1 Stone).", Palette.AccentFire);
                return;
            }
            if (gear == EquippedGear.HuntingSpear && !hasSpear) return;
            if (gear == EquippedGear.JungleTorch && !hasTorch) return;

            ActiveGear = gear;
            SurvivalAudio.Instance?.PlayUIClick();
            RefreshGearVisuals();
            GearChanged?.Invoke();
        }

        public bool CraftOrRefillBow()
        {
            var p = PlayerSurvival.Instance;
            if (p == null) return false;

            if (!hasBow)
            {
                if (!p.SpendResources(3, 1))
                {
                    GameLoop.Instance?.PostToast("Need 3 Wood & 1 Stone to craft Survival Bow + 8 Arrows!", Palette.HazardCrimson);
                    return false;
                }
                hasBow = true;
                arrows += 8;
                Equip(EquippedGear.SurvivalBow);
                SurvivalAudio.Instance?.PlayMilestone();
                SurvivalVFX.Instance?.EmitBuildSnap(transform.position + Vector3.up * 1.2f);
                GameLoop.Instance?.PostToast("Crafted Survival Bow + 8 Arrows! [LMB] Shoot, [V] 1st-Person Aim!", Palette.AccentBeacon);
                GearChanged?.Invoke();
                return true;
            }
            else
            {
                if (!p.SpendResources(1, 1))
                {
                    GameLoop.Instance?.PostToast("Need 1 Wood & 1 Stone to craft +6 Arrows!", Palette.HazardCrimson);
                    return false;
                }
                arrows += 6;
                SurvivalAudio.Instance?.PlayPickup();
                GameLoop.Instance?.PostToast($"Crafted +6 Arrows! (Total: {arrows})", Palette.AccentBeacon);
                GearChanged?.Invoke();
                return true;
            }
        }

        public void PerformPrimaryAction()
        {
            if (ActiveGear == EquippedGear.SurvivalBow && hasBow)
            {
                ShootArrow();
            }
            else if (ActiveGear == EquippedGear.HuntingSpear && hasSpear)
            {
                SpearThrust();
            }
            else if (ActiveGear == EquippedGear.JungleTorch && hasTorch)
            {
                SpearThrust(damageOverride: 18f);
            }
        }

        void SpearThrust(float damageOverride = 34f)
        {
            _attackCooldown = 0.55f;
            SurvivalAudio.Instance?.PlayFootstep();
            StartCoroutine(AnimateSpearThrust());

            Vector3 origin = transform.position + Vector3.up * 1.1f;
            Vector3 fwd = Camera.main != null ? Camera.main.transform.forward : transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = transform.forward;
            fwd.Normalize();

            bool hitAny = false;
            for (int i = 0; i < WildlifeHealth.All.Count; i++)
            {
                var w = WildlifeHealth.All[i];
                if (w == null || !w.IsAlive) continue;
                Vector3 toTarget = w.transform.position - origin;
                toTarget.y = 0f;
                if (toTarget.magnitude <= 3.6f && Vector3.Dot(fwd, toTarget.normalized) > 0.25f)
                {
                    w.TakeDamage(damageOverride, fwd);
                    CameraRigController.Instance?.TriggerShake(0.25f);
                    hitAny = true;
                }
            }

            if (hitAny) SurvivalAudio.Instance?.PlayChop();
        }

        void ShootArrow()
        {
            if (arrows <= 0)
            {
                GameLoop.Instance?.PostToast("Out of arrows! Press [G] to craft +6 Arrows (1 Wood, 1 Stone).", Palette.HazardCrimson);
                return;
            }

            arrows--;
            _attackCooldown = 0.48f;
            GearChanged?.Invoke();

            Transform camTf = Camera.main != null ? Camera.main.transform : transform;
            Vector3 spawnPos = camTf.position + camTf.forward * 0.85f + camTf.right * 0.14f - camTf.up * 0.08f;
            if (CameraRigController.Instance != null && !CameraRigController.Instance.IsFirstPerson)
                spawnPos = transform.position + Vector3.up * 1.45f + transform.forward * 0.7f;

            var arrowGo = new GameObject("SurvivalArrow");
            arrowGo.transform.position = spawnPos;

            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.transform.SetParent(arrowGo.transform, false);
            shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shaft.transform.localScale = new Vector3(0.03f, 0.42f, 0.03f);
            Destroy(shaft.GetComponent<Collider>());
            shaft.GetComponent<Renderer>().sharedMaterial = ProceduralAssets.GetLitMaterial("WoodPlank", Palette.WoodPlank);

            var tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tip.transform.SetParent(arrowGo.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0f, 0.44f);
            tip.transform.localScale = new Vector3(0.055f, 0.055f, 0.14f);
            Destroy(tip.GetComponent<Collider>());
            tip.GetComponent<Renderer>().sharedMaterial = ProceduralAssets.GetLitMaterial("StoneLight", Palette.StoneLight, 0.5f, 0.4f);

            var fletch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fletch.transform.SetParent(arrowGo.transform, false);
            fletch.transform.localPosition = new Vector3(0f, 0f, -0.36f);
            fletch.transform.localScale = new Vector3(0.09f, 0.09f, 0.12f);
            Destroy(fletch.GetComponent<Collider>());
            fletch.GetComponent<Renderer>().sharedMaterial = ProceduralAssets.GetLitMaterial("AccentBerry", Palette.AccentBerry);

            var proj = arrowGo.AddComponent<SurvivalArrow>();
            Vector3 aimDir = (camTf.forward + Vector3.up * 0.06f).normalized;
            proj.Launch(aimDir * 36f);

            SurvivalAudio.Instance?.PlayPickup();
            StartCoroutine(AnimateBowRecoil());
        }

        IEnumerator AnimateSpearThrust()
        {
            _isAnimatingAttack = true;
            if (_fpAnchor != null)
            {
                yield return Ease.Tween(0.11f, t =>
                {
                    if (_fpAnchor != null)
                        _fpAnchor.localPosition = _fpBaseLocalPos + new Vector3(0f, 0.04f, t * 0.36f);
                }, Ease.OutCubic, false);
                yield return Ease.Tween(0.16f, t =>
                {
                    if (_fpAnchor != null)
                        _fpAnchor.localPosition = _fpBaseLocalPos + new Vector3(0f, 0.04f * (1f - t), (1f - t) * 0.36f);
                }, Ease.OutCubic, false);
            }
            _isAnimatingAttack = false;
        }

        IEnumerator AnimateBowRecoil()
        {
            _isAnimatingAttack = true;
            if (_fpAnchor != null)
            {
                yield return Ease.Tween(0.08f, t =>
                {
                    if (_fpAnchor != null)
                        _fpAnchor.localPosition = _fpBaseLocalPos + new Vector3(0f, 0.03f, -t * 0.12f);
                }, Ease.OutCubic, false);
                yield return Ease.Tween(0.16f, t =>
                {
                    if (_fpAnchor != null)
                        _fpAnchor.localPosition = _fpBaseLocalPos + new Vector3(0f, 0.03f * (1f - t), -(1f - t) * 0.12f);
                }, Ease.OutCubic, false);
            }
            _isAnimatingAttack = false;
        }

        void UpdateViewmodelPose()
        {
            bool fp = CameraRigController.Instance != null && CameraRigController.Instance.IsFirstPerson;
            bool buildMode = ShelterBuilder.Instance != null && ShelterBuilder.Instance.BuildModeActive;
            SetFirstPersonVisualsVisible(fp && !buildMode);

            if (fp && _fpAnchor != null && !_isAnimatingAttack)
            {
                float speed = PlayerSurvival.Instance != null ? PlayerSurvival.Instance.NormalizedSpeed : 0f;
                float swayX = Mathf.Sin(Time.time * (speed > 0.1f ? 7.5f : 1.6f)) * (speed > 0.1f ? 0.022f : 0.005f);
                float swayY = Mathf.Abs(Mathf.Cos(Time.time * (speed > 0.1f ? 7.5f : 1.6f))) * (speed > 0.1f ? 0.022f : 0.004f);
                _fpAnchor.localPosition = _fpBaseLocalPos + new Vector3(swayX, -swayY, 0f);
            }
        }

        void SetFirstPersonVisualsVisible(bool showFp)
        {
            if (_fpSpear != null) _fpSpear.SetActive(showFp && ActiveGear == EquippedGear.HuntingSpear);
            if (_fpBow != null) _fpBow.SetActive(showFp && ActiveGear == EquippedGear.SurvivalBow);
            if (_fpTorch != null) _fpTorch.SetActive(showFp && ActiveGear == EquippedGear.JungleTorch);

            bool showTp = !showFp;
            if (_tpSpear != null) _tpSpear.SetActive(showTp && ActiveGear == EquippedGear.HuntingSpear);
            if (_tpBow != null) _tpBow.SetActive(showTp && ActiveGear == EquippedGear.SurvivalBow);
            if (_tpTorch != null) _tpTorch.SetActive(showTp && ActiveGear == EquippedGear.JungleTorch);
        }

        void RefreshGearVisuals()
        {
            bool fp = CameraRigController.Instance != null && CameraRigController.Instance.IsFirstPerson;
            SetFirstPersonVisualsVisible(fp);
        }

        void BuildHeldVisuals()
        {
            if (Camera.main != null)
            {
                var anchorGo = new GameObject("FP_GearAnchor");
                anchorGo.transform.SetParent(Camera.main.transform, false);
                anchorGo.transform.localPosition = _fpBaseLocalPos;
                _fpAnchor = anchorGo.transform;

                _fpSpear = BuildWeaponVisual(_fpAnchor, "FP_Spear", spearModelPrefab, new Vector3(0.06f, -0.04f, 0.14f), Quaternion.Euler(76f, -14f, 0f), 0.78f, true, EquippedGear.HuntingSpear);
                _fpBow = BuildWeaponVisual(_fpAnchor, "FP_Bow", bowModelPrefab, new Vector3(-0.04f, 0.02f, 0.10f), Quaternion.Euler(4f, -18f, -12f), 0.80f, true, EquippedGear.SurvivalBow);
                _fpTorch = BuildWeaponVisual(_fpAnchor, "FP_Torch", torchModelPrefab, new Vector3(0.05f, -0.05f, 0.08f), Quaternion.Euler(14f, 0f, -8f), 0.78f, true, EquippedGear.JungleTorch);
            }

            var p = PlayerSurvival.Instance;
            Transform handParent = (p != null && p.rightForearm != null) ? p.rightForearm : (p != null && p.visualRoot != null ? p.visualRoot : transform);
            bool onRoot = p == null || p.rightForearm == null;
            Vector3 tpOff = onRoot ? new Vector3(0.32f, 1.05f, 0.34f) : new Vector3(0f, -0.30f, 0.08f);
            if (TryGetComponent<ExplorerModelController>(out var explorer) && explorer.HasRig)
            {
                handParent = explorer.Hand;
                tpOff = Vector3.zero;
            }
            _tpSpear = BuildWeaponVisual(handParent, "TP_Spear", spearModelPrefab, tpOff, Quaternion.Euler(80f, 0f, 0f), 1.0f, false, EquippedGear.HuntingSpear);
            _tpBow = BuildWeaponVisual(handParent, "TP_Bow", bowModelPrefab, tpOff + new Vector3(0.02f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), 0.95f, false, EquippedGear.SurvivalBow);
            _tpTorch = BuildWeaponVisual(handParent, "TP_Torch", torchModelPrefab, tpOff, Quaternion.Euler(16f, 0f, 0f), 1.0f, false, EquippedGear.JungleTorch);

            var lightGo = new GameObject("PlayerTorchLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0.28f, 1.55f, 0.45f);
            _torchLight = lightGo.AddComponent<Light>();
            _torchLight.type = LightType.Point;
            _torchLight.color = Palette.AccentFire;
            _torchLight.intensity = 5.6f;
            _torchLight.range = 18f;
            _torchLight.enabled = false;
        }

        GameObject BuildWeaponVisual(Transform parent, string name, GameObject glbPrefab, Vector3 pos, Quaternion rot, float scale, bool addFpArms, EquippedGear gear)
        {
            GameObject root;
            if (glbPrefab != null)
            {
                root = new GameObject(name);
                root.transform.SetParent(parent, false);
                root.transform.localPosition = pos;
                root.transform.localRotation = rot;
                root.transform.localScale = Vector3.one * scale;

                var inst = Instantiate(glbPrefab, root.transform, false);
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);
                // Normalize imported GLB bounds to crisp handheld size (~0.95m bow/spear, ~0.55m torch)
                var rends = inst.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    float maxDim = Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
                    float targetLen = gear == EquippedGear.JungleTorch ? 0.58f : (gear == EquippedGear.HuntingSpear ? 1.45f : 0.92f);
                    float norm = targetLen / maxDim;
                    inst.transform.localScale = Vector3.one * norm;
                    inst.transform.localPosition = -inst.transform.InverseTransformPoint(b.center) * norm;
                }

                if (gear == EquippedGear.JungleTorch)
                {
                    var fireMat = ProceduralAssets.GetLitMaterial("AccentFire", Palette.AccentFire, 0.5f, 0f, true, 2.8f);
                    AddVis(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.28f, 0f), new Vector3(0.10f, 0.16f, 0.10f), Quaternion.identity, fireMat);
                }
            }
            else
            {
                root = gear == EquippedGear.SurvivalBow
                    ? CreateBowMesh(parent, name, pos, rot, scale)
                    : (gear == EquippedGear.HuntingSpear
                        ? CreateSpearMesh(parent, name, pos, rot, scale)
                        : CreateTorchMesh(parent, name, pos, rot, scale));
            }

            // Far Cry 3-inspired visible First-Person explorer forearms/hands gripping the bow/spear!
            if (addFpArms)
            {
                var skinMat = ProceduralAssets.GetLitMaterial("FP_ExplorerSkin", new Color(0.82f, 0.62f, 0.48f, 1f), 0.30f);
                var sleeveMat = ProceduralAssets.GetLitMaterial("FP_ExplorerSleeve", new Color(0.32f, 0.38f, 0.34f, 1f), 0.22f);
                if (gear == EquippedGear.SurvivalBow)
                {
                    AddVis(root.transform, PrimitiveType.Capsule, new Vector3(-0.20f, -0.22f, -0.14f), new Vector3(0.085f, 0.20f, 0.085f), Quaternion.Euler(52f, 38f, -18f), skinMat);
                    AddVis(root.transform, PrimitiveType.Capsule, new Vector3(-0.34f, -0.34f, -0.28f), new Vector3(0.095f, 0.14f, 0.095f), Quaternion.Euler(52f, 38f, -18f), sleeveMat);
                    AddVis(root.transform, PrimitiveType.Capsule, new Vector3(0.12f, -0.22f, -0.22f), new Vector3(0.082f, 0.18f, 0.082f), Quaternion.Euler(66f, -24f, 14f), skinMat);
                }
                else
                {
                    AddVis(root.transform, PrimitiveType.Capsule, new Vector3(0.10f, -0.22f, -0.18f), new Vector3(0.086f, 0.20f, 0.086f), Quaternion.Euler(62f, -18f, 12f), skinMat);
                    AddVis(root.transform, PrimitiveType.Capsule, new Vector3(0.20f, -0.34f, -0.32f), new Vector3(0.098f, 0.15f, 0.098f), Quaternion.Euler(62f, -18f, 12f), sleeveMat);
                }
            }
            return root;
        }

        GameObject CreateSpearMesh(Transform parent, string name, Vector3 pos, Quaternion rot, float scale)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = rot;
            root.transform.localScale = Vector3.one * scale;

            var woodMat = ProceduralAssets.GetLitMaterial("WoodBark", Palette.WoodBark);
            var stoneMat = ProceduralAssets.GetLitMaterial("StoneLight", Palette.StoneLight, 0.55f, 0.35f);
            var wrapMat = ProceduralAssets.GetLitMaterial("CharacterPrimary", Palette.CharacterPrimary);

            AddVis(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.042f, 0.92f, 0.042f), Quaternion.identity, woodMat);
            AddVis(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.72f, 0f), new Vector3(0.062f, 0.12f, 0.062f), Quaternion.identity, wrapMat);
            AddVis(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.05f, 0f), new Vector3(0.09f, 0.28f, 0.03f), Quaternion.Euler(0f, 0f, 0f), stoneMat);
            return root;
        }

        GameObject CreateBowMesh(Transform parent, string name, Vector3 pos, Quaternion rot, float scale)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = rot;
            root.transform.localScale = Vector3.one * scale;

            var bowMat = ProceduralAssets.GetLitMaterial("WoodBark", Palette.WoodBark, 0.35f);
            var gripMat = ProceduralAssets.GetLitMaterial("ShadowDeep", Palette.ShadowDeep, 0.3f);
            var stringMat = ProceduralAssets.GetLitMaterial("UITextLight", Palette.UITextLight);
            var sightMat = ProceduralAssets.GetLitMaterial("HazardCrimson", Palette.HazardCrimson, 0.5f, 0f, true, 1.8f);

            AddVis(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.055f, 0.26f, 0.065f), Quaternion.identity, gripMat);
            AddVis(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.32f, -0.08f), new Vector3(0.045f, 0.44f, 0.045f), Quaternion.Euler(-22f, 0f, 0f), bowMat);
            AddVis(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.32f, -0.08f), new Vector3(0.045f, 0.44f, 0.045f), Quaternion.Euler(22f, 0f, 0f), bowMat);
            AddVis(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.17f), new Vector3(0.008f, 0.52f, 0.008f), Quaternion.identity, stringMat);
            // Red glowing bow sight ring (inspired by Far Cry survival bow!)
            AddVis(root.transform, PrimitiveType.Sphere, new Vector3(-0.06f, 0.12f, 0.06f), Vector3.one * 0.045f, Quaternion.identity, sightMat);
            // Nocked arrow resting on the bow
            AddVis(root.transform, PrimitiveType.Cylinder, new Vector3(0.02f, 0.04f, 0.16f), new Vector3(0.02f, 0.34f, 0.02f), Quaternion.Euler(90f, 0f, 0f), bowMat);
            return root;
        }

        GameObject CreateTorchMesh(Transform parent, string name, Vector3 pos, Quaternion rot, float scale)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = rot;
            root.transform.localScale = Vector3.one * scale;

            var woodMat = ProceduralAssets.GetLitMaterial("WoodBark", Palette.WoodBark);
            var fireMat = ProceduralAssets.GetLitMaterial("AccentFire", Palette.AccentFire, 0.5f, 0f, true, 2.5f);

            AddVis(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.05f, 0.34f, 0.05f), Quaternion.identity, woodMat);
            AddVis(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.38f, 0f), new Vector3(0.14f, 0.22f, 0.14f), Quaternion.identity, fireMat);
            return root;
        }

        static void AddVis(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
