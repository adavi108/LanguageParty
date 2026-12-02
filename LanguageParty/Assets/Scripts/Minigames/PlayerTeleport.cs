/*
PlayerTeleport.cs
Lets the host move a player to a specific spot.
Word Rush uses it to put everyone back in the middle before each question.
Sentence Puzzle uses it to...
*/
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class PlayerTeleport : NetworkBehaviour {
    [Rpc(SendTo.Owner)]
    public void TeleportRpc(Vector3 position) {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null) {
            rb.linearVelocity = Vector2.zero;
            rb.position = position;
        }

        transform.position = position;

        NetworkTransform nt = GetComponent<NetworkTransform>();
        if (nt != null && nt.CanCommitToTransform)
            nt.Teleport(position, transform.rotation, transform.localScale);
    }
}