/*
EndGameController.cs
Runs the final results screen. 
The host works out the ranking (including ties),
everyone sees the podium with names,
scores and colors,
and the Leave button sends you back to the menu.
*/
using System.Collections.Generic;
using System.Text;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class EndGameController : NetworkBehaviour {
    [System.Serializable]
    public class ResultSlot {
        public GameObject root;
        public Image background;
        public TMP_Text label;
    }

    [SerializeField] private TMP_Text titleText;
    [SerializeField] private ResultSlot[] slots = new ResultSlot[6];
    [SerializeField] private Button leaveButton;

    private readonly NetworkVariable<FixedString512Bytes> results = new NetworkVariable<FixedString512Bytes>(
        default,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private void Start() {
        if (leaveButton != null)
            leaveButton.onClick.AddListener(Leave);
    }

    private void OnDestroy() {
        if (leaveButton != null)
            leaveButton.onClick.RemoveListener(Leave);
    }

    public override void OnNetworkSpawn() {
        HidePlayers();

        results.OnValueChanged += OnResultsChanged;

        if (IsServer)
            results.Value = new FixedString512Bytes(BuildResults());

        Render(results.Value.ToString());
    }

    public override void OnNetworkDespawn() {
        results.OnValueChanged -= OnResultsChanged;
    }

    private void OnResultsChanged(FixedString512Bytes oldValue, FixedString512Bytes newValue) {
        Render(newValue.ToString());
    }

    private string BuildResults() {
        var entries = new List<(ulong id, string name, int score, int color)>();

        foreach (ulong id in NetworkManager.ConnectedClientsIds) {
            ScoreKeeper.Scores.TryGetValue(id, out int score);

            string name = "Player " + id;
            int color = 0;

            NetworkObject po = NetworkManager.SpawnManager.GetPlayerNetworkObject(id);
            if (po != null && po.TryGetComponent(out LobbyPlayerData data)) {
                string n = data.PlayerName.Value.ToString();
                if (!string.IsNullOrWhiteSpace(n)) name = n;
                color = data.ColorIndex.Value;
            }

            name = name.Replace('|', ' ').Replace(';', ' ');
            if (name.Length > 16) name = name.Substring(0, 16);

            entries.Add((id, name, score, color));
        }

        entries.Sort((a, b) => {
            int c = b.score.CompareTo(a.score);
            return c != 0 ? c : a.id.CompareTo(b.id);
        });

        StringBuilder sb = new StringBuilder();
        int rank = 1;

        for (int i = 0; i < entries.Count; i++) {
            if (i > 0 && entries[i].score != entries[i - 1].score)
                rank = i + 1;

            if (i > 0) sb.Append(';');
            sb.Append(entries[i].name).Append('|')
              .Append(entries[i].score).Append('|')
              .Append(entries[i].color).Append('|')
              .Append(rank);
        }

        return sb.ToString();
    }

    private void Render(string data) {
        foreach (ResultSlot slot in slots) {
            if (slot.root != null) slot.root.SetActive(false);
        }

        if (string.IsNullOrEmpty(data)) {
            if (titleText != null) titleText.text = "Calculating results...";
            return;
        }

        string[] entries = data.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries);
        List<string> winners = new List<string>();

        for (int i = 0; i < entries.Length && i < slots.Length; i++) {
            string[] parts = entries[i].Split('|');
            if (parts.Length < 4) continue;

            string name = parts[0];
            int.TryParse(parts[1], out int score);
            int.TryParse(parts[2], out int color);
            int.TryParse(parts[3], out int rank);

            if (rank == 1) winners.Add(name);

            ResultSlot slot = slots[i];
            if (slot.root != null) slot.root.SetActive(true);

            if (slot.background != null) {
                Color c = LobbyPlayerData.PlayerColors[Mathf.Clamp(color, 0, LobbyPlayerData.PlayerColors.Length - 1)];
                c.a = 0.6f;
                slot.background.color = c;
            }

            if (slot.label != null) {
                slot.label.text = i < 3
                    ? Ordinal(rank) + "\n" + name + "\n" + score + " pts"
                    : Ordinal(rank) + "   " + name + "   -   " + score + " pts";
            }
        }

        if (titleText != null) {
            if (winners.Count == 1)
                titleText.text = "WINNER: " + winners[0];
            else if (winners.Count > 1)
                titleText.text = "IT'S A TIE: " + string.Join(" & ", winners);
        }
    }

    private static string Ordinal(int n) {
        int lastTwo = n % 100;
        if (lastTwo >= 11 && lastTwo <= 13) return n + "th";

        switch (n % 10) {
            case 1: return n + "st";
            case 2: return n + "nd";
            case 3: return n + "rd";
            default: return n + "th";
        }
    }

    private void HidePlayers() {
        foreach (LobbyPlayerData p in FindObjectsByType<LobbyPlayerData>(FindObjectsSortMode.None)) {
            foreach (SpriteRenderer sr in p.GetComponentsInChildren<SpriteRenderer>())
                sr.enabled = false;

            if (p.TryGetComponent(out PlayerMovement movement))
                movement.enabled = false;

            if (p.TryGetComponent(out Rigidbody2D rb)) {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }
        }
    }

    private void Leave() {
        if (MultiplayerManager.Instance != null)
            MultiplayerManager.Instance.ReturnToMainMenu();
    }
}