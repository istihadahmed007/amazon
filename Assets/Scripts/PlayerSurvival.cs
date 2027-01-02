using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AmazonSurvival
{
    /// <summary>
    /// Explorer character controller, procedural gait/idle animation, survival stats
    /// (Health, Hunger, Thirst, Stamina, Warmth, Shelter state), resource inventory, and interactions.
    /// Keeps a kinematic Rigidbody + trigger SphereCollider on root so triggers always fire.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerSurvival : MonoBehaviour
    {
        public static PlayerSurvival Instance { get; private set; }

        [Header("Movement")]
        public float walkSpeed = 6.2f;
        public float sprintSpeed = 9.8f;
        public float jumpHeight = 2.0f;
        public float gravity = -24f;
        public float turnSpeed = 12f;

        [Header("Procedural Motion")]
        public float bobAmp = 0.08f;
        public float stepFreq = 2.5f;
        public float leanDeg = 8f;
        public float bankDeg = 5f;

        [Header("Visual Rig References")]
        public Transform visualRoot;
        public Transform bodyTransform;
        public Transform headTransform;
        public Transform backpackTransform;
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftForearm;
        public Transform rightForearm;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftShin;
        public Transform rightShin;

        [Header("Survival Stats")]
        [Range(0f, 100f)] public float health = 100f;
        [Range(0f, 100f)] public float hunger = 100f;
        [Range(0f, 100f)] public float thirst = 100f;
        [Range(0f, 100f)] public float stamina = 100f;
        [Range(0f, 100f)] public float warmth = 88f;

        [Header("Inventory")]
        public int wood = 10;
        public int stone = 5;
        public int berries = 3;
        public int signalParts = 0;

        public bool IsSheltered { get; private set; }
        public bool IsNearCampfire { get; private set; }
        public string ShelterLabel { get; private set; } = "OUTDOORS";
        public string CurrentPrompt { get; private set; } = "";
        public float NormalizedSpeed { get; private set; }
        public Vector3 BaseVisualScale { get; private set; } = Vector3.one;

        public event Action StatsChanged;
        public event Action<float> Damaged;
        public event Action<string, Vector3, Color> FloatingTextRequested;

        CharacterController _cc;
        Vector3 _velocity;
        Vector3 _lastHorizVel;
        float _gaitPhase;
        public float StridePhase => _gaitPhase;
        public bool Grounded => _cc && _cc.isGrounded;
        public bool Sneaking { get; private set; }
        public float Landing { get; private set; }
        float _gaitBlend;
        float _hurtCooldown;
        float _interactCooldown;
        bool _wasGrounded = true;
        bool _squashActive;
        float _squashTimer;
        float _squashDur;
        Vector3 _bodyBaseLocalPos;
        Vector3 _headBaseLocalPos;
        RescueBeacon _cachedBeacon;

        // Debug-input hook for automated verification in Play Mode
        bool _useDebugInput;
        Vector2 _debugMove;
        bool _debugSprint;
        bool _debugJump;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
            _cc = GetComponent<CharacterController>();
            if (visualRoot != null) BaseVisualScale = visualRoot.localScale;
            if (bodyTransform != null) _bodyBaseLocalPos = bodyTransform.localPosition;
            if (headTransform != null) _headBaseLocalPos = headTransform.localPosition;

            // Ensure kinematic Rigidbody + trigger SphereCollider on root so pickup triggers always fire
            var rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var trig = GetComponent<SphereCollider>();
            if (trig == null) trig = gameObject.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 1.05f;
            trig.center = new Vector3(0f, 0.9f, 0f);
        }

        void Start()
        {
            _cachedBeacon = FindAnyObjectByType<RescueBeacon>();
            if (SurvivalVFX.Instance != null)
                SurvivalVFX.Instance.SetFollowTarget(transform);
            StatsChanged?.Invoke();
        }

        public void SetDebugInput(Vector2 move, bool sprint = false, bool jump = false)
        {
            _useDebugInput = true;
            _debugMove = move;
            _debugSprint = sprint;
            _debugJump = jump;
        }

        public void ClearDebugInput()
        {
            _useDebugInput = false;
            _debugMove = Vector2.zero;
            _debugSprint = false;
            _debugJump = false;
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing)
            {
                AnimateIdleOnly();
                return;
            }

            if (_hurtCooldown > 0f) _hurtCooldown -= Time.deltaTime;
            if (_interactCooldown > 0f) _interactCooldown -= Time.deltaTime;

            UpdateMovement();
            UpdateShelterAndEnvironment();
            UpdateSurvivalStats();
            UpdateInteractions();
            AnimateCharacter();
        }

        void UpdateMovement()
        {
            Vector2 moveInput = Vector2.zero;
            Sneaking = !_useDebugInput && Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
            Landing = Mathf.MoveTowards(Landing, 0, Time.deltaTime * 4f);
            bool sprintHeld = false;
            bool jumpPressed = false;

            if (_useDebugInput)
            {
                moveInput = _debugMove;
                sprintHeld = _debugSprint;
                jumpPressed = _debugJump;
                _debugJump = false;
            }
            else if (Keyboard.current != null)
            {
                var kb = Keyboard.current;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
                sprintHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                jumpPressed = kb.spaceKey.wasPressedThisFrame;
            }

            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            // Camera-relative movement direction
            Transform camTf = Camera.main != null ? Camera.main.transform : transform;
            Vector3 fwd = camTf.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            Vector3 desiredDir = fwd * moveInput.y + right * moveInput.x;
            bool moving = desiredDir.sqrMagnitude > 0.01f;

            // Environmental movement modifiers (Amazon river rapids & mud bogs)
            bool inMud = AmazonTerrainHeight.IsInMudBog(transform.position.x, transform.position.z);
            bool inRiver = AmazonTerrainHeight.IsInRiver(transform.position.x, transform.position.z);
            float envSpeedMult = 1f;
            if (inMud) envSpeedMult = 0.48f;
            else if (inRiver) envSpeedMult = 0.62f;

            bool canSprint = !Sneaking && sprintHeld && moving && stamina > 6f;
            float speed = (Sneaking ? 1.85f : canSprint ? sprintSpeed : walkSpeed) * envSpeedMult;

            if (canSprint)
                stamina = Mathf.Max(0f, stamina - 16f * Time.deltaTime);
            else if (inMud || inRiver)
                stamina = Mathf.Max(0f, stamina - 6f * Time.deltaTime);
            else
                stamina = Mathf.Min(100f, stamina + (IsSheltered ? 22f : 14f) * Time.deltaTime);

            Vector3 horizVel = desiredDir * speed;
            if (moving)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }

            bool grounded = _cc.isGrounded;
            if (grounded && _velocity.y < 0f)
                _velocity.y = -2.5f;

            if (grounded && jumpPressed && stamina >= 8f)
            {
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                stamina = Mathf.Max(0f, stamina - 8f);
                TriggerSquash(new Vector3(0.99f, 1.02f, 0.99f), 0.14f);
                if (SurvivalAudio.Instance != null) SurvivalAudio.Instance.PlayFootstep();
            }

            _velocity.y += gravity * Time.deltaTime;
            Vector3 finalMove = (horizVel + new Vector3(0f, _velocity.y, 0f)) * Time.deltaTime;
            Vector3 beforeMove = transform.position;
            _cc.Move(finalMove);

            // Keep inside world bounds
            Vector3 pos = transform.position;
            float limit = AmazonTerrainHeight.WorldHalfSize - 5f;
            pos.x = Mathf.Clamp(pos.x, -limit, limit);
            pos.z = Mathf.Clamp(pos.z, -limit, limit);
            float groundY = AmazonTerrainHeight.GetHeight(pos.x, pos.z);
            if (pos.y < groundY - 0.5f)
            {
                pos.y = groundY + 0.1f;
                _velocity.y = 0f;
            }
            transform.position = pos;

            // Landing squash & dust puff
            if (!_wasGrounded && _cc.isGrounded)
            {
                Landing = 1;
                TriggerSquash(new Vector3(1.015f, 0.97f, 1.015f), 0.12f);
                if (SurvivalVFX.Instance != null) SurvivalVFX.Instance.EmitFootstep(transform.position);
                if (SurvivalAudio.Instance != null) SurvivalAudio.Instance.PlayFootstep();
            }
            // Share one stride clock between contacts, sound and the articulated rig.
            Vector3 travel = pos - beforeMove;
            travel.y = 0f;
            float strideSpeed = travel.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            NormalizedSpeed = Mathf.Clamp01(strideSpeed / Mathf.Max(sprintSpeed, 0.01f));
            _lastHorizVel = Vector3.Lerp(_lastHorizVel, horizVel, 10f * Time.deltaTime);
            if (_cc.isGrounded && NormalizedSpeed > 0.05f)
            {
                float cycles = Sneaking ? strideSpeed / 1.8f : stepFreq * Mathf.Pow(NormalizedSpeed, 0.65f);
                float nextPhase = _gaitPhase + Time.deltaTime * cycles * 2f * Mathf.PI;
                if (_wasGrounded && Mathf.FloorToInt(nextPhase / Mathf.PI) != Mathf.FloorToInt(_gaitPhase / Mathf.PI))
                {
                    SurvivalAudio.Instance?.PlayFootstep();
                    SurvivalVFX.Instance?.EmitFootstep(transform.position);
                }
                _gaitPhase = Mathf.Repeat(nextPhase, 2f * Mathf.PI);
            }
            _wasGrounded = _cc.isGrounded;
        }

        void UpdateShelterAndEnvironment()
        {
            bool sheltered = false;
            bool nearFire = false;
            string roomLabel = "OUTDOORS";

            if (ShelterBuilder.Instance != null)
            {
                ShelterBuilder.Instance.QueryPlayerShelterState(transform.position, out sheltered, out nearFire, out roomLabel);
            }

            if (!sheltered && JungleCave.Instance != null && JungleCave.Instance.ContainsPoint(transform.position))
            {
                sheltered = true;
                roomLabel = nearFire ? "IN CAVE • WARM" : "IN JUNGLE CAVE • SHELTERED";
            }

            IsSheltered = sheltered;
            IsNearCampfire = nearFire;
            ShelterLabel = roomLabel;

            float rain = WeatherAndDayCycle.Instance != null ? WeatherAndDayCycle.Instance.RainIntensity : 0f;
            if (SurvivalAudio.Instance != null)
                SurvivalAudio.Instance.SetEnvironmentState(rain, IsSheltered);
        }

        void UpdateSurvivalStats()
        {
            float dt = Time.deltaTime;
            float rain = WeatherAndDayCycle.Instance != null ? WeatherAndDayCycle.Instance.RainIntensity : 0f;
            float nightCold = WeatherAndDayCycle.Instance != null ? WeatherAndDayCycle.Instance.NightChillFactor : 0f;

            // Gentle survival drain so gameplay feels tense yet fair
            hunger = Mathf.Max(0f, hunger - 0.55f * dt);
            thirst = Mathf.Max(0f, thirst - 0.72f * dt);

            // Warmth rises in shelter or near campfire, drops during rainstorms / night outdoors
            if (IsNearCampfire)
                warmth = Mathf.Min(100f, warmth + 14f * dt);
            else if (IsSheltered)
                warmth = Mathf.Min(100f, warmth + 5.5f * dt);
            else
            {
                float chill = (rain * 5.2f) + (nightCold * 2.4f);
                if (chill > 0.1f) warmth = Mathf.Max(0f, warmth - chill * dt);
                else warmth = Mathf.Min(92f, warmth + 1.5f * dt);
            }

            // Passive health regen when sheltered & warm, drain if starving/dehydrated/freezing
            if (IsSheltered && IsNearCampfire && hunger > 35f && thirst > 35f)
            {
                health = Mathf.Min(100f, health + 3.5f * dt);
            }
            else if (hunger <= 1f || thirst <= 1f || warmth <= 1f)
            {
                float dmg = (hunger <= 1f ? 2.5f : 0f) + (thirst <= 1f ? 3.0f : 0f) + (warmth <= 1f ? 2.8f : 0f);
                health = Mathf.Max(0f, health - dmg * dt);
                if (health <= 0f)
                {
                    string cause = warmth <= 1f ? "You froze in the Amazon storm. Build a roofed shelter & campfire!"
                        : thirst <= 1f ? "You collapsed from dehydration. Drink at the Amazon river!"
                        : "You starved in the jungle. Gather and eat wild berries [F]!";
                    GameLoop.Instance.Lose(cause);
                }
            }

            StatsChanged?.Invoke();
        }

        void UpdateInteractions()
        {
            bool eatPressed = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
            if (eatPressed)
            {
                TryEatBerry();
            }

            // Find closest interactable using zero-GC static registry (critical for low-end CPUs)
            CurrentPrompt = "";
            float bestDist = 3.8f;
            WorldResourceNode bestNode = null;

            var nodes = WorldResourceNode.All;
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                if (n == null || n.IsDepleted) continue;
                float d = Vector3.Distance(transform.position, n.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestNode = n;
                }
            }

            var beacon = _cachedBeacon;
            bool nearBeacon = beacon != null && Vector3.Distance(transform.position, beacon.transform.position) < 4.5f;
            bool nearBed = ShelterBuilder.Instance != null && ShelterBuilder.Instance.IsNearBed(transform.position, 3.2f);
            bool nearWater = AmazonTerrainHeight.IsNearWaterDrinkable(transform.position.x, transform.position.z);

            if (nearBeacon)
                CurrentPrompt = beacon.GetPromptText(this);
            else if (bestNode != null)
                CurrentPrompt = bestNode.GetPromptText();
            else if (nearBed)
                CurrentPrompt = "[E] Rest in Shelter Bed (Restore Health & Warmth)";
            else if (nearWater)
                CurrentPrompt = "[E] Drink Fresh Amazon River Water";

            bool interactPressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            if (interactPressed && _interactCooldown <= 0f)
            {
                _interactCooldown = 0.25f;
                if (nearBeacon)
                {
                    beacon.Interact(this);
                }
                else if (bestNode != null)
                {
                    bestNode.Harvest(this);
                }
                else if (nearBed)
                {
                    RestInBed();
                }
                else if (nearWater)
                {
                    DrinkRiverWater();
                }
            }
        }

        public bool TryEatBerry()
        {
            if (berries <= 0)
            {
                GameLoop.Instance?.PostToast("No wild berries! Gather crimson berry bushes in the jungle.", Palette.HazardCrimson);
                return false;
            }
            berries--;
            hunger = Mathf.Min(100f, hunger + 32f);
            health = Mathf.Min(100f, health + 10f);
            PopVisual();
            SurvivalAudio.Instance?.PlayPickup();
            SurvivalVFX.Instance?.EmitPickup(transform.position + Vector3.up * 1.1f, Palette.AccentBerry);
            FloatingTextRequested?.Invoke("+32 HUNGER", transform.position + Vector3.up * 1.9f, Palette.AccentBerry);
            StatsChanged?.Invoke();
            return true;
        }

        public void DrinkRiverWater()
        {
            thirst = Mathf.Min(100f, thirst + 45f);
            stamina = Mathf.Min(100f, stamina + 20f);
            PopVisual();
            SurvivalAudio.Instance?.PlayPickup();
            SurvivalVFX.Instance?.EmitPickup(transform.position + Vector3.up * 1.0f, Palette.RiverFoam);
            FloatingTextRequested?.Invoke("+45 THIRST", transform.position + Vector3.up * 1.9f, Palette.RiverFoam);
            StatsChanged?.Invoke();
        }

        public void RestInBed()
        {
            health = 100f;
            stamina = 100f;
            warmth = 100f;
            if (WeatherAndDayCycle.Instance != null)
                WeatherAndDayCycle.Instance.ClearStormAndAdvanceMorning();
            PopVisual();
            SurvivalAudio.Instance?.PlayMilestone();
            SurvivalVFX.Instance?.EmitPickup(transform.position + Vector3.up * 1.2f, Palette.AccentFire);
            FloatingTextRequested?.Invoke("RESTED • FULL HEALTH!", transform.position + Vector3.up * 2.1f, Palette.AccentFire);
            GameLoop.Instance?.PostToast("Rested safely inside your shelter! Storm cleared.", Palette.AccentBeacon);
            StatsChanged?.Invoke();
        }

        public void AddResource(ResourceKind kind, int amount, Vector3 worldPos)
        {
            string label = "";
            Color col = Palette.AccentFire;

            switch (kind)
            {
                case ResourceKind.Wood:
                    wood += amount;
                    label = $"+{amount} WOOD";
                    col = Palette.WoodPlank;
                    SurvivalAudio.Instance?.PlayChop();
                    break;
                case ResourceKind.Stone:
                    stone += amount;
                    label = $"+{amount} STONE";
                    col = Palette.StoneLight;
                    SurvivalAudio.Instance?.PlayChop();
                    break;
                case ResourceKind.Berry:
                    berries += amount;
                    label = $"+{amount} BERRIES";
                    col = Palette.AccentBerry;
                    SurvivalAudio.Instance?.PlayPickup();
                    break;
                case ResourceKind.SignalPart:
                    signalParts += amount;
                    label = $"SIGNAL PART {signalParts}/{GameLoop.Instance.requiredSignalParts}";
                    col = Palette.AccentBeacon;
                    SurvivalAudio.Instance?.PlayMilestone();
                    SurvivalVFX.Instance?.EmitMilestone(worldPos + Vector3.up * 0.5f);
                    GameLoop.Instance?.RegisterSignalPart(signalParts);
                    break;
            }

            PopVisual();
            SurvivalVFX.Instance?.EmitPickup(worldPos + Vector3.up * 0.8f, col);
            FloatingTextRequested?.Invoke(label, worldPos + Vector3.up * 1.6f, col);
            StatsChanged?.Invoke();
        }

        public bool SpendResources(int woodCost, int stoneCost)
        {
            if (wood < woodCost || stone < stoneCost) return false;
            wood -= woodCost;
            stone -= stoneCost;
            StatsChanged?.Invoke();
            return true;
        }

        public void RefundResources(int woodRefund, int stoneRefund)
        {
            wood += woodRefund;
            stone += stoneRefund;
            StatsChanged?.Invoke();
        }

        public void TakeDamage(float amount, string cause, Vector3 knockbackDir)
        {
            if (_hurtCooldown > 0f || GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing)
                return;

            _hurtCooldown = 0.85f;
            health = Mathf.Max(0f, health - amount);
            Damaged?.Invoke(amount);
            SurvivalAudio.Instance?.PlayHurt();
            CameraRigController.Instance?.TriggerShake(0.45f);
            FloatingTextRequested?.Invoke($"-{Mathf.RoundToInt(amount)} HP", transform.position + Vector3.up * 2.0f, Palette.HazardCrimson);

            if (knockbackDir.sqrMagnitude > 0.01f)
            {
                knockbackDir.y = 0f;
                _cc.Move(knockbackDir.normalized * 1.2f);
            }

            StatsChanged?.Invoke();
            if (health <= 0f)
            {
                GameLoop.Instance.Lose(cause);
            }
        }

        public void PopVisual()
        {
            if (TryGetComponent<ExplorerModelController>(out var explorer) && explorer.HasRig)
                explorer.Reach();
            else if (visualRoot != null)
                StartCoroutine(PopRoutine());
        }

        IEnumerator PopRoutine()
        {
            yield return Ease.Tween(0.08f, t =>
            {
                if (visualRoot != null)
                    visualRoot.localScale = Vector3.Lerp(BaseVisualScale, BaseVisualScale * 1.22f, t);
            }, Ease.OutBack, unscaled: false);

            yield return Ease.Tween(0.10f, t =>
            {
                if (visualRoot != null)
                    visualRoot.localScale = Vector3.Lerp(BaseVisualScale * 1.22f, BaseVisualScale, t);
            }, Ease.OutCubic, unscaled: false);

            if (visualRoot != null) visualRoot.localScale = BaseVisualScale;
        }

        void TriggerSquash(Vector3 targetScale, float dur)
        {
            if (!bodyTransform && TryGetComponent<ExplorerModelController>(out var explorer) && explorer.HasRig) return;
            _squashActive = true;
            _squashTimer = 0f;
            _squashDur = dur;
            if (visualRoot != null)
                visualRoot.localScale = Vector3.Scale(BaseVisualScale, targetScale);
        }

        void AnimateIdleOnly()
        {
            if (bodyTransform == null) return;
            float breathe = Mathf.Sin(Time.unscaledTime * 0.65f * 2f * Mathf.PI) * 0.025f;
            bodyTransform.localPosition = _bodyBaseLocalPos + new Vector3(0f, breathe, 0f);
            if (headTransform != null)
                headTransform.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 0.4f) * 8f, 0f);
        }

        void AnimateCharacter()
        {
            if (_squashActive && visualRoot != null)
            {
                _squashTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_squashTimer / Mathf.Max(0.01f, _squashDur));
                visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, BaseVisualScale, Ease.OutCubic(t));
                if (t >= 1f)
                {
                    visualRoot.localScale = BaseVisualScale;
                    _squashActive = false;
                }
            }
            if (bodyTransform == null) return;

            // Settle smoothly into idle breathing when stopped
            float targetBlend = _cc.isGrounded ? Mathf.SmoothStep(0f, 1f, NormalizedSpeed * 1.65f) : 0f;
            _gaitBlend = Mathf.MoveTowards(_gaitBlend, targetBlend, Time.deltaTime / 0.3f);

            float idleBreathe = Mathf.Sin(Time.time * 0.6f * 2f * Mathf.PI) * 0.024f * (1f - _gaitBlend);
            float walkBob = Mathf.Abs(Mathf.Sin(_gaitPhase)) * bobAmp * 0.55f * _gaitBlend;
            bodyTransform.localPosition = _bodyBaseLocalPos + new Vector3(0f, idleBreathe + walkBob, 0f);

            float roll = Mathf.Sin(_gaitPhase) * 2.5f * _gaitBlend;
            float pitch = leanDeg * NormalizedSpeed * _gaitBlend;
            bodyTransform.localRotation = Quaternion.Euler(pitch, 0f, roll);

            float limbSwing = Mathf.Sin(_gaitPhase) * 34f * _gaitBlend;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(limbSwing, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-limbSwing, 0f, 0f);

            // Natural human knee flexion on leg swing-back
            float leftKneeBend = Mathf.Max(0f, -Mathf.Cos(_gaitPhase)) * 42f * _gaitBlend;
            float rightKneeBend = Mathf.Max(0f, Mathf.Cos(_gaitPhase)) * 42f * _gaitBlend;
            if (leftShin != null) leftShin.localRotation = Quaternion.Euler(leftKneeBend, 0f, 0f);
            if (rightShin != null) rightShin.localRotation = Quaternion.Euler(rightKneeBend, 0f, 0f);

            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-limbSwing * 0.78f, 0f, 7f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(limbSwing * 0.78f, 0f, -7f);

            // Natural human elbow bend while walking / sprinting
            float leftElbow = (-14f - Mathf.Max(0f, Mathf.Sin(_gaitPhase)) * 28f) * _gaitBlend - 8f * (1f - _gaitBlend);
            float rightElbow = (-14f - Mathf.Max(0f, -Mathf.Sin(_gaitPhase)) * 28f) * _gaitBlend - 8f * (1f - _gaitBlend);
            if (leftForearm != null) leftForearm.localRotation = Quaternion.Euler(leftElbow, 0f, 0f);
            if (rightForearm != null) rightForearm.localRotation = Quaternion.Euler(rightElbow, 0f, 0f);

            if (headTransform != null)
            {
                float headYaw = Mathf.Sin(Time.time * 0.8f) * 7f * (1f - _gaitBlend);
                headTransform.localPosition = _headBaseLocalPos;
                headTransform.localRotation = Quaternion.Euler(-pitch * 0.4f, headYaw, 0f);
            }

            if (backpackTransform != null)
            {
                backpackTransform.localRotation = Quaternion.Euler(-4f - walkBob * 18f, 0f, -roll * 1.4f);
            }
        }
    }
}
