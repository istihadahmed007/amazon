using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AmazonSurvival
{
    /// <summary>
    /// Cinemachine 3 third-person gameplay camera + slow orbiting Title backdrop camera.
    /// Tracks a yaw-damped pivot proxy (so character turns never whip the camera) and routes
    /// screenshake strictly through CinemachineImpulseSource.
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        public static CameraRigController Instance { get; private set; }

        public Transform playerTarget;
        public Transform cameraPivot;
        public Transform titleOrbitPivot;
        public CinemachineCamera gameplayCam;
        public CinemachineCamera titleCam;
        public CinemachineImpulseSource impulseSource;

        public float mouseSensitivity = 0.16f;
        public float keyboardOrbitSpeed = 85f;
        public float minPitch = -35f;
        public float maxPitch = 55f;

        public bool IsFirstPerson { get; private set; }
        public float CurrentYaw => _yaw;

        float _yaw = 22f;
        float _pitch = 16f;
        float _titleOrbitYaw;
        float stanceDrop;
        readonly List<Renderer> _hiddenForFirstPerson = new List<Renderer>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        CinemachineThirdPersonFollow follow;

        public void SetViewDistance(float distance)
        {
            if (gameplayCam) gameplayCam.Lens.FarClipPlane = distance;
            if (titleCam) titleCam.Lens.FarClipPlane = distance;
        }

        void Awake()
        {
            Instance = this;
            if (gameplayCam) follow = gameplayCam.GetComponent<CinemachineThirdPersonFollow>();
        }

        void Start()
        {
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged += OnStateChanged;
            ApplyCameraPriorities(GameLoop.Instance != null ? GameLoop.Instance.State : RunState.Title);
        }

        void OnDestroy()
        {
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged -= OnStateChanged;
        }

        void OnStateChanged(RunState state)
        {
            ApplyCameraPriorities(state);
        }

        void ApplyCameraPriorities(RunState state)
        {
            bool showTitle = state == RunState.Title;
            if (titleCam != null) titleCam.Priority = showTitle ? 20 : 5;
            if (gameplayCam != null) gameplayCam.Priority = showTitle ? 5 : 15;
        }

        public void SetFirstPerson(bool enabled)
        {
            if (IsFirstPerson == enabled) return;
            IsFirstPerson = enabled;
            if (gameplayCam) gameplayCam.Lens.NearClipPlane = enabled ? 0.08f : 0.22f;

            if (enabled)
            {
                _hiddenForFirstPerson.Clear();
                Transform hideTarget = PlayerSurvival.Instance != null
                    ? (PlayerSurvival.Instance.visualRoot != null ? PlayerSurvival.Instance.visualRoot : PlayerSurvival.Instance.bodyTransform)
                    : null;
                if (hideTarget != null)
                {
                    var rends = hideTarget.GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < rends.Length; i++)
                    {
                        if (rends[i] != null && rends[i].enabled)
                        {
                            rends[i].enabled = false;
                            _hiddenForFirstPerson.Add(rends[i]);
                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < _hiddenForFirstPerson.Count; i++)
                {
                    if (_hiddenForFirstPerson[i] != null) _hiddenForFirstPerson[i].enabled = true;
                }
                _hiddenForFirstPerson.Clear();
            }

            SurvivalAudio.Instance?.PlayUIClick();
            GameLoop.Instance?.PostToast(enabled ? "First-Person Explorer View [V]" : "Third-Person Explorer View [V]", Palette.AccentBeacon);
        }

        void LateUpdate()
        {
            if (titleOrbitPivot != null)
            {
                _titleOrbitYaw = (_titleOrbitYaw + 5.2f * Time.unscaledDeltaTime) % 360f;
                titleOrbitPivot.rotation = Quaternion.Euler(0f, _titleOrbitYaw, 0f);
            }

            if (playerTarget == null || cameraPivot == null) return;

            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Playing)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.vKey.wasPressedThisFrame)
                {
                    SetFirstPerson(!IsFirstPerson);
                }

                var mouse = Mouse.current;
                if (mouse != null && mouse.rightButton.isPressed &&
                    (ShelterBuilder.Instance == null || !ShelterBuilder.Instance.BuildModeActive))
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    _yaw += delta.x * mouseSensitivity;
                    _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
                }

                if (kb != null)
                {
                    if (kb.qKey.isPressed) _yaw -= keyboardOrbitSpeed * Time.deltaTime;
                    if (kb.cKey.isPressed) _yaw += keyboardOrbitSpeed * Time.deltaTime;
                }
            }

            var player = PlayerSurvival.Instance;
            stanceDrop = Mathf.MoveTowards(stanceDrop, player && player.Sneaking ? .21f : 0,Time.deltaTime);
            float eyeHeight = (IsFirstPerson ? 1.66f : 1.35f) - stanceDrop;
            Vector3 desiredPos = playerTarget.position + new Vector3(0f, eyeHeight, 0f);
            cameraPivot.position = IsFirstPerson
                ? desiredPos
                : Vector3.Lerp(cameraPivot.position, desiredPos, 1f - Mathf.Exp(-12f * Time.deltaTime));
            cameraPivot.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            // Smoothly pull camera inside for First-Person or Multi-Room Shelter interior
            if (gameplayCam != null && PlayerSurvival.Instance != null)
            {
                var tpf = follow;
                if (tpf != null)
                {
                    if (IsFirstPerson)
                    {
                        tpf.CameraDistance = 0.01f;
                        tpf.ShoulderOffset = new Vector3(0f, 0f, 0.16f);
                        tpf.VerticalArmLength = 0f;
                        tpf.Damping = Vector3.zero;
                        gameplayCam.Lens.FieldOfView = Mathf.Lerp(gameplayCam.Lens.FieldOfView, 70f, 1f - Mathf.Exp(-10f * Time.deltaTime));
                    }
                    else
                    {
                        bool inside = PlayerSurvival.Instance.IsSheltered;
                        float targetDist = inside ? 2.1f : 5.6f;
                        Vector3 targetShoulder = inside ? new Vector3(0.24f, 0.34f, 0f) : new Vector3(0.55f, 0.85f, 0f);
                        float targetFov = inside ? 68f : 58f;

                        Vector3 origin = cameraPivot.position + cameraPivot.rotation * targetShoulder;
                        Vector3 backDir = -(cameraPivot.rotation * Vector3.forward);
                        if (Physics.SphereCast(origin, 0.25f, backDir, out RaycastHit hit, targetDist, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (hit.collider != null && !hit.collider.transform.IsChildOf(playerTarget))
                                targetDist = Mathf.Clamp(hit.distance - 0.28f, 0.75f, targetDist);
                        }

                        float blend = 1f - Mathf.Exp(-10f * Time.deltaTime);
                        tpf.CameraDistance = Mathf.Lerp(tpf.CameraDistance, targetDist, blend);
                        tpf.ShoulderOffset = Vector3.Lerp(tpf.ShoulderOffset, targetShoulder, blend);
                        tpf.VerticalArmLength = 0.4f;
                        tpf.Damping = new Vector3(0.35f, 0.4f, 0.35f);
                        gameplayCam.Lens.FieldOfView = Mathf.Lerp(gameplayCam.Lens.FieldOfView, targetFov, blend);
                    }
                }
            }
        }

        public void SetCameraAngles(float yaw, float pitch)
        {
            _yaw = yaw;
            _pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        public void TriggerShake(float force = 0.35f)
        {
            if (impulseSource != null)
                impulseSource.GenerateImpulseWithForce(force);
        }

        public float GetConfiguredCameraDistance()
        {
            if (gameplayCam == null) return 0f;
            var tpf = follow;
            return tpf != null ? tpf.CameraDistance : 0f;
        }
    }
}
