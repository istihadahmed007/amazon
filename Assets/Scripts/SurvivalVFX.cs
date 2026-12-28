using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Pooled palette-tinted VFX systems (pickup bursts, build sawdust, footstep puffs,
    /// milestone confetti, ambient jungle fireflies/motes, and tropical rain).
    /// </summary>
    public class SurvivalVFX : MonoBehaviour
    {
        public static SurvivalVFX Instance { get; private set; }

        ParticleSystem _pickupBurst;
        ParticleSystem _buildBurst;
        ParticleSystem _footstepPuff;
        ParticleSystem _milestoneBurst;
        ParticleSystem _ambientMotes;
        ParticleSystem _rainCurtain;

        Transform _followTarget;
        Material _particleMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Shader spriteShader = Shader.Find("Sprites/Default");
            _particleMat = new Material(spriteShader) { name = "Mat_PaletteParticle" };

            _pickupBurst = CreateBurstSystem("VFX_PickupBurst", Palette.AccentFire, 0.16f, 0.55f, 3.2f, 0.5f);
            _buildBurst = CreateBurstSystem("VFX_BuildSawdust", Palette.WoodPlank, 0.22f, 0.65f, 3.8f, 0.8f);
            _footstepPuff = CreateBurstSystem("VFX_FootstepPuff", Palette.JungleDirt, 0.18f, 0.35f, 1.2f, 0.1f);
            _milestoneBurst = CreateMilestoneSystem("VFX_MilestoneConfetti");
            _ambientMotes = CreateAmbientMotes("VFX_JungleFireflies");
            _rainCurtain = CreateRainSystem("VFX_TropicalRain");
        }

        public void SetFollowTarget(Transform target) => _followTarget = target;

        void LateUpdate()
        {
            if (_followTarget == null) return;
            Vector3 p = _followTarget.position;
            if (_ambientMotes != null) _ambientMotes.transform.position = p + new Vector3(0f, 3.5f, 0f);
            if (_rainCurtain != null) _rainCurtain.transform.position = p + new Vector3(0f, 14f, 0f);
        }

        public void EmitPickup(Vector3 pos, Color color)
        {
            if (_pickupBurst == null) return;
            _pickupBurst.transform.position = pos;
            var main = _pickupBurst.main;
            main.startColor = color;
            _pickupBurst.Emit(12);
        }

        public void EmitBuildSnap(Vector3 pos)
        {
            if (_buildBurst == null) return;
            _buildBurst.transform.position = pos;
            _buildBurst.Emit(16);
        }

        public void EmitFootstep(Vector3 pos)
        {
            if (_footstepPuff == null) return;
            _footstepPuff.transform.position = pos;
            _footstepPuff.Emit(4);
        }

        public void EmitMilestone(Vector3 pos)
        {
            if (_milestoneBurst == null) return;
            _milestoneBurst.transform.position = pos;
            _milestoneBurst.Emit(42);
        }

        public void SetRainIntensity(float intensity)
        {
            if (_rainCurtain == null) return;
            var em = _rainCurtain.emission;
            em.rateOverTime = intensity > 0.05f ? Mathf.Lerp(40f, 220f, intensity) : 0f;
        }

        public int ActiveBurstParticleCount =>
            (_pickupBurst != null ? _pickupBurst.particleCount : 0) +
            (_buildBurst != null ? _buildBurst.particleCount : 0) +
            (_milestoneBurst != null ? _milestoneBurst.particleCount : 0);

        ParticleSystem CreateBurstSystem(string label, Color color, float size, float lifetime, float speed, float gravity)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 128;

            var em = ps.emission;
            em.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Palette.UITextLight, 0f), new GradientColorKey(Palette.UITextLight, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _particleMat;
            return ps;
        }

        ParticleSystem CreateMilestoneSystem(string label)
        {
            var ps = CreateBurstSystem(label, Palette.AccentFire, 0.24f, 1.2f, 5.5f, 0.7f);
            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.AccentFire, Palette.AccentBeacon);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.4f;
            ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            return ps;
        }

        ParticleSystem CreateAmbientMotes(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.19f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                Palette.WithAlpha(Palette.SunWarm, 0.55f),
                Palette.WithAlpha(Palette.AccentBeacon, 0.45f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 45;

            var em = ps.emission;
            em.rateOverTime = 7f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 6f, 26f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _particleMat;
            return ps;
        }

        ParticleSystem CreateRainSystem(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.9f;
            main.startSpeed = 16f;
            main.startSize = 0.08f;
            main.startColor = Palette.WithAlpha(Palette.RiverFoam, 0.48f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 350;

            var em = ps.emission;
            em.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(28f, 1f, 28f);
            ps.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _particleMat;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 5f;
            return ps;
        }
    }
}
