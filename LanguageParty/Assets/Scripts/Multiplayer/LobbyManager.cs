/*
LobbyManager.cs
Runs the lobby screen.
It fills the six player cards with names,
colors and the host tag,
shows the join code,
enables the Copy,
Leave and Start buttons,
and sends you to the menu if the host leaves.
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;
using System.Collections.Generic;

public class LobbyManager : MonoBehaviour {
    [System.Serializable]
    public class PlayerSlotUI {
        public GameObject slot;
        public Image playerIcon;
        public TMP_Text playerName;
        public TMP_Text hostLabel;
        public TMP_Text playerStatus;
    }

    [Header("Player Slots")]
    public PlayerSlotUI[] playerSlots = new PlayerSlotUI[6];

    [Header("Lobby UI")]
    public TMP_Text playerCountText;
    public TMP_Text joinCodeText;
    public Button copyCodeButton;
    public Button leaveButton;
    public Button startGameButton;

    private readonly List<LobbyPlayerData> trackedPlayers = new();
    private bool isLeavingLobby;
    private bool wasConnectedToHost;

    private void Start() {
        if (NetworkManager.Singleton == null)
            return;

        UpdateJoinCode();
        InvokeRepeating(nameof(UpdateJoinCode), 0.5f, 0.5f);

        if (copyCodeButton != null) {
            copyCodeButton.onClick.AddListener(CopyJoinCode);
        }
        else {
            Debug.LogWarning("Copy Code Button has not been assigned!");
        }
        
        if (startGameButton != null) {
            startGameButton.onClick.AddListener(StartGame);
        }

        if (leaveButton != null) {
            leaveButton.onClick.AddListener(LeaveLobby);
        }

        if (startGameButton != null) {
            startGameButton.interactable = NetworkManager.Singleton.IsHost;
        }

        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

        RefreshLobby();

        InvokeRepeating(nameof(RefreshLobby), 1f, 1f);
    }

    private void Update() {
        if (isLeavingLobby)
            return;

        if (NetworkManager.Singleton == null) {
            if (wasConnectedToHost)
            {
                ReturnToMenuAfterDisconnect();
            }

            return;
        }

        if (!NetworkManager.Singleton.IsHost && NetworkManager.Singleton.IsConnectedClient) {
            wasConnectedToHost = true;
        }

        if (wasConnectedToHost && !NetworkManager.Singleton.IsConnectedClient) {
            ReturnToMenuAfterDisconnect();
        }
    }

    private void ReturnToMenuAfterDisconnect() {
        if (isLeavingLobby)
            return;

        isLeavingLobby = true;

        Debug.Log("Host disconnected. Automatically returning to Main Menu.");

        if (MultiplayerManager.Instance != null) {
            MultiplayerManager.Instance.ReturnToMainMenu();
        }
        else {
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
    }

    private void UpdateJoinCode() {
        if (MultiplayerManager.Instance == null || joinCodeText == null)
            return;

        string code = MultiplayerManager.Instance.CurrentJoinCode;

        if (string.IsNullOrEmpty(code)) {
            joinCodeText.text = "Loading Code...";
        }
        else if (joinCodeText.text != code) {
            joinCodeText.text = code;
        }
    }

    public void CopyJoinCode() {
        if (MultiplayerManager.Instance == null)
            return;

        string code = MultiplayerManager.Instance.CurrentJoinCode;

        if (string.IsNullOrEmpty(code))
            return;

        GUIUtility.systemCopyBuffer = code;

        Debug.Log("Join code copied: " + code);
    }

    private void StartGame() {
        if (NetworkManager.Singleton == null)
            return;

        if (!NetworkManager.Singleton.IsHost) {
            Debug.LogWarning("Only the host can start the game!");
            return;
        }

        if (MultiplayerManager.Instance != null) {
            MultiplayerManager.Instance.StartGame();
        }
    }

    private void OnDestroy() {
        if (NetworkManager.Singleton != null) {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        if (startGameButton != null)
            startGameButton.onClick.RemoveListener(StartGame);

        if (copyCodeButton != null)
            copyCodeButton.onClick.RemoveListener(CopyJoinCode);

        if (leaveButton != null)
            leaveButton.onClick.RemoveListener(LeaveLobby);

        UnsubscribeFromPlayers();
    }

    private void OnClientConnected(ulong clientId) {
        RefreshLobby();
    }

    private void OnClientDisconnected(ulong clientId) {
        if (isLeavingLobby)
            return;

        if (clientId == NetworkManager.ServerClientId && !NetworkManager.Singleton.IsHost) {
            ReturnToMenuAfterDisconnect();
            return;
        }

        RefreshLobby();
    }

    private void RefreshLobby() {
        if (NetworkManager.Singleton == null)
            return;

        UnsubscribeFromPlayers();

        List<LobbyPlayerData> players = new();

        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds) {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client)) {
                if (client.PlayerObject != null) {
                    LobbyPlayerData data =
                        client.PlayerObject.GetComponent<LobbyPlayerData>();

                    if (data != null)
                        players.Add(data);
                }
            }
        }

        players.Sort((a, b) => {
            if (a.IsHostPlayer.Value && !b.IsHostPlayer.Value)
                return -1;

            if (!a.IsHostPlayer.Value && b.IsHostPlayer.Value)
                return 1;

            return a.OwnerClientId.CompareTo(b.OwnerClientId);
        });

        trackedPlayers.AddRange(players);

        foreach (LobbyPlayerData player in trackedPlayers) {
            player.PlayerName.OnValueChanged += OnPlayerDataChanged;
            player.ColorIndex.OnValueChanged += OnPlayerDataChanged;
            player.IsHostPlayer.OnValueChanged += OnPlayerDataChanged;
        }

        UpdatePlayerSlots(players);
    }

    private void UpdatePlayerSlots(List<LobbyPlayerData> players) {
        if (playerCountText != null) {
            playerCountText.text = "Players: " + players.Count + "/6";
        }

        if (startGameButton != null) {
            startGameButton.interactable =
                NetworkManager.Singleton.IsHost && players.Count >= 2;
        }

        for (int i = 0; i < playerSlots.Length; i++) {
            PlayerSlotUI slot = playerSlots[i];

            if (slot.slot != null)
                slot.slot.SetActive(true);

            if (i < players.Count) {
                LobbyPlayerData player = players[i];

                string name = player.PlayerName.Value.ToString();

                if (string.IsNullOrWhiteSpace(name))
                    name = "Player";

                if (slot.playerName != null)
                    slot.playerName.text = name;

                if (slot.playerStatus != null)
                    slot.playerStatus.text = "Connected";

                if (slot.hostLabel != null) {
                    slot.hostLabel.gameObject.SetActive(
                        player.IsHostPlayer.Value);

                    if (player.IsHostPlayer.Value)
                        slot.hostLabel.text = "HOST";
                }

                if (slot.playerIcon != null) {
                    int colorIndex = player.ColorIndex.Value;

                    colorIndex = Mathf.Clamp(colorIndex, 0, LobbyPlayerData.PlayerColors.Length - 1);
                    slot.playerIcon.color = LobbyPlayerData.PlayerColors[colorIndex];
                }
            }
            else {
                if (slot.playerName != null)
                    slot.playerName.text = "Waiting for player...";

                if (slot.playerStatus != null)
                    slot.playerStatus.text = "";

                if (slot.hostLabel != null)
                    slot.hostLabel.gameObject.SetActive(false);

                if (slot.playerIcon != null)
                    slot.playerIcon.color = Color.gray;
            }
        }
    }

    private void OnPlayerDataChanged<T>(T previousValue, T newValue) {
        RefreshLobby();
    }

    public void LeaveLobby() {
        if (isLeavingLobby)
            return;

        isLeavingLobby = true;

        if (MultiplayerManager.Instance != null) {
            MultiplayerManager.Instance.ReturnToMainMenu();
        }
    }

    private void UnsubscribeFromPlayers() {
        foreach (LobbyPlayerData player in trackedPlayers) {
            if (player == null)
                continue;

            player.PlayerName.OnValueChanged -= OnPlayerDataChanged;
            player.ColorIndex.OnValueChanged -= OnPlayerDataChanged;
            player.IsHostPlayer.OnValueChanged -= OnPlayerDataChanged;
        }

        trackedPlayers.Clear();
    }
}