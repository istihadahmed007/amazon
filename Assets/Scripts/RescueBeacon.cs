using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// High-ridge Rescue Radio Beacon landmark.
    /// Emits a vertical guide light beam visible across the open world and wins the run when activated with all Signal Parts.
    /// </summary>
    public class RescueBeacon : MonoBehaviour
    {
        public Transform beaconOrb;
        public Transform beamColumn;
        public Light beaconLight;

        void Update()
        {
            if (beaconOrb != null)
            {
                beaconOrb.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);
                float pulse = 1f + Mathf.Sin(Time.time * 3.5f) * 0.08f;
                beaconOrb.localScale = Vector3.one * (0.9f * pulse);
            }

            if (beaconLight != null)
            {
                bool ready = GameLoop.Instance != null && GameLoop.Instance.SignalPartsCollected >= GameLoop.Instance.requiredSignalParts;
                beaconLight.color = ready ? Palette.AccentBeacon : Palette.AccentFire;
                beaconLight.intensity = ready ? 8f + Mathf.Sin(Time.time * 6f) * 2f : 4.5f;
            }
        }

        public string GetPromptText(PlayerSurvival player)
        {
            int req = GameLoop.Instance != null ? GameLoop.Instance.requiredSignalParts : 3;
            int cur = player != null ? player.signalParts : 0;
            if (cur >= req)
                return "[E] ACTIVATE RESCUE SIGNAL BEACON!";
            return $"Rescue Beacon — Need {req - cur} more Signal Parts ({cur}/{req})";
        }

        public void Interact(PlayerSurvival player)
        {
            if (GameLoop.Instance == null || player == null) return;
            if (player.signalParts >= GameLoop.Instance.requiredSignalParts)
            {
                SurvivalAudio.Instance?.PlayMilestone();
                SurvivalVFX.Instance?.EmitMilestone(transform.position + Vector3.up * 2.5f);
                string shelterNote = GameLoop.Instance.HasMultiRoomShelter
                    ? "Built a Multi-Room Amazon Shelter & activated the Rescue Beacon!"
                    : GameLoop.Instance.HasRoofedShelter
                        ? "Built an Amazon Shelter & activated the Rescue Beacon!"
                        : "Activated the Rescue Beacon across the Amazon valley!";
                GameLoop.Instance.Win(shelterNote);
            }
            else
            {
                int rem = GameLoop.Instance.requiredSignalParts - player.signalParts;
                SurvivalAudio.Instance?.PlayUIClick();
                GameLoop.Instance.PostToast($"Collect {rem} more glowing Signal Parts across the Amazon valley first!", Palette.AccentFire);
            }
        }
    }
}
