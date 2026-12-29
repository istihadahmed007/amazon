using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Huntable & damageable wildlife health component for Jaguars, Anacondas, and Crocodiles.
    /// Responds to spear thrusts and bow arrows with knockback, VFX, and survival provision drops.
    /// </summary>
    public class WildlifeHealth : MonoBehaviour
    {
        public static readonly List<WildlifeHealth> All = new List<WildlifeHealth>();

        public string creatureName = "Predator";
        public float maxHealth = 70f;
        public float currentHealth = 70f;
        public int foodDropAmount = 2;
        public float respawnSeconds = 75f;

        public bool IsAlive => currentHealth > 0f;

        Vector3 _spawnOrigin;
        Vector3 _baseScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDisable()
        {
            All.Remove(this);
        }

        void Awake()
        {
            currentHealth = maxHealth;
            _spawnOrigin = transform.position;
            _baseScale = transform.localScale;
        }

        public void TakeDamage(float damage, Vector3 hitDir)
        {
            if (!IsAlive) return;

            currentHealth = Mathf.Max(0f, currentHealth - damage);
            SurvivalAudio.Instance?.PlayChop();
            SurvivalVFX.Instance?.EmitPickup(transform.position + Vector3.up * 0.8f, Palette.HazardCrimson);

            if (hitDir.sqrMagnitude > 0.01f)
            {
                hitDir.y = 0f;
                Vector3 pushed = transform.position + hitDir.normalized * 1.1f;
                pushed.y = AmazonTerrainHeight.GetHeight(pushed.x, pushed.z) + 0.15f;
                transform.position = pushed;
            }

            if (currentHealth <= 0f)
            {
                OnDefeated();
            }
            else
            {
                GameLoop.Instance?.PostToast($"Hit {creatureName}! ({Mathf.CeilToInt(currentHealth)}/{Mathf.CeilToInt(maxHealth)} HP)", Palette.AccentFire);
            }
        }

        void OnDefeated()
        {
            SurvivalAudio.Instance?.PlayMilestone();
            SurvivalVFX.Instance?.EmitMilestone(transform.position + Vector3.up * 0.6f);

            if (PlayerSurvival.Instance != null)
            {
                PlayerSurvival.Instance.AddResource(ResourceKind.Berry, foodDropAmount, transform.position);
                GameLoop.Instance?.PostToast($"Defeated {creatureName}! Salvaged +{foodDropAmount} Provisions.", Palette.AccentBeacon);
            }

            StartCoroutine(RespawnRoutine());
        }

        IEnumerator RespawnRoutine()
        {
            SetActiveVisuals(false);
            yield return new WaitForSeconds(respawnSeconds);
            currentHealth = maxHealth;
            transform.position = _spawnOrigin;
            transform.localScale = _baseScale;
            SetActiveVisuals(true);
        }

        void SetActiveVisuals(bool active)
        {
            var rends = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < rends.Length; i++) rends[i].enabled = active;
            var cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = active;
        }
    }
}
