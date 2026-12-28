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
        public float minPitch = -12f;
        public float maxPitch = 48f;

        float _yaw = 22f;
        float _pitch = 16f;
        float _titleOrbitYaw;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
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
                var mouse = Mouse.current;
                if (mouse != null && mouse.rightButton.isPressed &&
                    (ShelterBuilder.Instance == null || !ShelterBuilder.Instance.BuildModeActive))
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    _yaw += delta.x * mouseSensitivity;
                    _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
                }

                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.qKey.isPressed) _yaw -= keyboardOrbitSpeed * Time.deltaTime;
                    if (kb.cKey.isPressed) _yaw += keyboardOrbitSpeed * Time.deltaTime;
                }
            }

            Vector3 desiredPos = playerTarget.position + new Vector3(0f, 1.35f, 0f);
            cameraPivot.position = Vector3.Lerp(cameraPivot.position, desiredPos, 1f - Mathf.Exp(-12f * Time.deltaTime));
            cameraPivot.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            // Smoothly pull camera inside when player steps into their built multi-room shelter,
            // and prevent clipping behind built walls via a simple spherecast distance clamp!
            if (gameplayCam != null && PlayerSurvival.Instance != null)
            {
                var tpf = gameplayCam.GetComponent<CinemachineThirdPersonFollow>();
                if (tpf != null)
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
                    gameplayCam.Lens.FieldOfView = Mathf.Lerp(gameplayCam.Lens.FieldOfView, targetFov, blend);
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
            var tpf = gameplayCam.GetComponent<CinemachineThirdPersonFollow>();
            return tpf != null ? tpf.CameraDistance : 0f;
        }
    }
}
