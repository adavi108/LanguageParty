/*
PlayerMovement.cs
Moves your player with WASD or the arrow keys,
and only for your own character,
not other people's.
*/
using UnityEngine;
using Unity.Netcode;

public class PlayerMovement : NetworkBehaviour {
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;
    private Vector2 movement;

    private void Awake() {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update() {
        if (!IsOwner) return;

        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");

        movement = new Vector2(moveX, moveY).normalized;
    }

    private void FixedUpdate() {
        if (!IsOwner) return;

        rb.linearVelocity = movement * moveSpeed;
    }
}
