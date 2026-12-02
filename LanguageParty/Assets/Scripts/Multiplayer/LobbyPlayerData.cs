/*
LobbyPlayerData.cs
Stores each player's name,
color,
and whether they're the host.
It also gives every new player a color nobody else is using and paints their square.
*/
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class LobbyPlayerData : NetworkBehaviour {
    public static readonly Color[] PlayerColors = {
        new Color(0.25f, 0.55f, 1f),   // Blue
        new Color(1f, 0.35f, 0.35f),   // Red
        new Color(0.35f, 0.9f, 0.4f),  // Green
        new Color(1f, 0.75f, 0.2f),    // Yellow
        new Color(0.75f, 0.4f, 1f),    // Purple
        new Color(1f, 0.5f, 0.75f)     // Pink
    };

    public NetworkVariable<FixedString32Bytes> PlayerName =
        new("", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public NetworkVariable<int> ColorIndex =
        new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkVariable<bool> IsHostPlayer =
        new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn() {
        if (IsServer) {
            IsHostPlayer.Value = OwnerClientId == NetworkManager.ServerClientId;
            ColorIndex.Value = GetFreeColor();
        }

        if (IsOwner) {
            string playerName = MainMenuManager.PlayerName;
            if (string.IsNullOrWhiteSpace(playerName))
                playerName = "Player";

            PlayerName.Value = new FixedString32Bytes(playerName);
        }

        ColorIndex.OnValueChanged += OnColorChanged;
        ApplyColor(ColorIndex.Value);
    }

    public override void OnNetworkDespawn() {
        ColorIndex.OnValueChanged -= OnColorChanged;
    }

    private int GetFreeColor() {
        HashSet<int> used = new();

        foreach (LobbyPlayerData other in FindObjectsByType<LobbyPlayerData>(FindObjectsSortMode.None)) {
            if (other != this && other.IsSpawned)
                used.Add(other.ColorIndex.Value);
        }

        for (int i = 0; i < PlayerColors.Length; i++) {
            if (!used.Contains(i))
                return i;
        }

        return 0;
    }

    private void OnColorChanged(int oldValue, int newValue) {
        ApplyColor(newValue);
    }

    private void ApplyColor(int index) {
        SpriteRenderer sprite = GetComponentInChildren<SpriteRenderer>();

        if (sprite != null)
            sprite.color = PlayerColors[Mathf.Clamp(index, 0, PlayerColors.Length - 1)];
    }
}