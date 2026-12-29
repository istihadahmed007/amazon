using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AmazonSurvival
{
    public enum ResourceKind
    {
        Wood,
        Stone,
        Berry,
        SignalPart
    }

    /// <summary>
    /// Harvestable world resource (Wood logs, Stone outcrops, Wild Berry bushes,
    /// and glowing Crashed-Plane Signal Parts). Uses a static registry for zero-GC lookups.
    /// </summary>
    public class WorldResourceNode : MonoBehaviour
    {
        public static readonly List<WorldResourceNode> All = new List<WorldResourceNode>();

        public ResourceKind kind = ResourceKind.Wood;
        public int yieldAmount = 3;
        public bool autoPickupOnTouch = false;
        public float respawnSeconds = 55f;

        public bool IsDepleted { get; private set; }

        Vector3 _baseScale;
        Vector3 _basePos;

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
            _baseScale = transform.localScale;
            _basePos = transform.position;
        }

        void Update()
        {
            if (IsDepleted) return;
            if (kind == ResourceKind.SignalPart)
            {
                float bob = Mathf.Sin(Time.time * 2.4f) * 0.18f;
                transform.position = _basePos + new Vector3(0f, bob, 0f);
                transform.Rotate(0f, 55f * Time.deltaTime, 0f, Space.World);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (IsDepleted || !autoPickupOnTouch) return;
            var player = other.GetComponentInParent<PlayerSurvival>();
            if (player != null)
            {
                Harvest(player);
            }
        }

        public string GetPromptText()
        {
            switch (kind)
            {
                case ResourceKind.Wood: return $"[E] Gather Timber (+{yieldAmount} Wood)";
                case ResourceKind.Stone: return $"[E] Mine River Stone (+{yieldAmount} Stone)";
                case ResourceKind.Berry: return $"[E] Pick Wild Berries (+{yieldAmount} Berries)";
                case ResourceKind.SignalPart: return "[E] Collect Crashed-Plane Signal Part";
                default: return "[E] Gather";
            }
        }

        public void Harvest(PlayerSurvival player)
        {
            if (IsDepleted || player == null) return;
            IsDepleted = true;
            player.AddResource(kind, yieldAmount, transform.position);

            if (kind == ResourceKind.SignalPart)
            {
                StartCoroutine(DepleteAndHide(respawn: false));
            }
            else
            {
                StartCoroutine(DepleteAndHide(respawn: true));
            }
        }

        IEnumerator DepleteAndHide(bool respawn)
        {
            yield return Ease.Tween(0.18f, t =>
            {
                transform.localScale = Vector3.Lerp(_baseScale, Vector3.zero, t);
            }, Ease.OutCubic, unscaled: false);

            SetRenderersAndColliders(false);

            if (respawn)
            {
                yield return new WaitForSeconds(respawnSeconds);
                IsDepleted = false;
                SetRenderersAndColliders(true);
                yield return Ease.Tween(0.25f, t =>
                {
                    transform.localScale = Vector3.Lerp(Vector3.zero, _baseScale, t);
                }, Ease.OutBack, unscaled: false);
            }
        }

        void SetRenderersAndColliders(bool active)
        {
            var rends = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < rends.Length; i++) rends[i].enabled = active;
            var cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = active;
        }
    }
}
