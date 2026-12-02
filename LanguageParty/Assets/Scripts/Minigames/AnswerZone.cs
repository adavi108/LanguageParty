/*
AnswerZone.cs
Each answer box in the arena has this. 
It tells the game when a player steps into or out of that box,
but only the host listens to it.
*/
using Unity.Netcode;
using UnityEngine;

public class AnswerZone : MonoBehaviour {
    public int zoneIndex;

    private bool ServerRunning =>
        NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

    private void OnTriggerEnter2D(Collider2D other) {
        if (!ServerRunning || WordRushManager.Instance == null) return;

        NetworkObject no = other.GetComponentInParent<NetworkObject>();
        if (no == null || !no.IsPlayerObject) return;

        WordRushManager.Instance.PlayerEnteredZone(no.OwnerClientId, zoneIndex);
    }

    private void OnTriggerExit2D(Collider2D other) {
        if (!ServerRunning || WordRushManager.Instance == null) return;

        NetworkObject no = other.GetComponentInParent<NetworkObject>();
        if (no == null || !no.IsPlayerObject) return;

        WordRushManager.Instance.PlayerLeftZone(no.OwnerClientId, zoneIndex);
    }
}