using UnityEngine;

// Trigger zone the player can hide in. The Silent One ignores a hidden player, but only while the torch is off.
[RequireComponent(typeof(Collider))]
public class HidingSpot : MonoBehaviour
{
    private void Start() => GetComponent<Collider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponent<PlayerController>();
        if (!player) return;
        player.IsHidden = true;
        GameManager.Instance.Toast("Hiding spot. Torch OFF and hold your breath...");
    }

    private void OnTriggerExit(Collider other)
    {
        var player = other.GetComponent<PlayerController>();
        if (player) player.IsHidden = false;
    }
}
