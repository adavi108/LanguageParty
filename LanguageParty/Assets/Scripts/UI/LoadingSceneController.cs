/*
LoadingSceneController.cs
Runs the loading screen.
It shows how many players are ready as a progress bar,
rotates the tips,
and sends everyone into Word Rush once all players are ready.
Later will send to a random game instead of a specific one.
Once more games are added.
*/
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LoadingSceneController : NetworkBehaviour {
    [Header("UI")]
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text loadingText;
    [SerializeField] private TMP_Text tipText;
    private bool advancing;

    [Header("Loading Tips")]
    [SerializeField] private string[] loadingTips = {
        "Loading tip 1",
        "Loading tip 2",
        "Loading tip 3"
    };

    private readonly HashSet<ulong> readyPlayers = new HashSet<ulong>();

    private NetworkVariable<int> readyCount = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<int> totalPlayers = new NetworkVariable<int>(
        1,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<int> progress = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<int> currentTip = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<bool> everyoneReady = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public override void OnNetworkSpawn() {
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

        if (IsServer) {
            readyPlayers.Clear();

            readyPlayers.Add(NetworkManager.ServerClientId);

            UpdateProgress();

            StartCoroutine(RotateTips());
        }
        else {
            ReportReadyServerRpc();
        }
    }

    public override void OnNetworkDespawn() {
        if (NetworkManager.Singleton != null) {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }
    }

    private void Update() {
        if (!IsSpawned)
            return;

        if (progressBar != null) {
            progressBar.value = progress.Value;
        }

        if (progressText != null) {
            progressText.text =
                progress.Value + "% - " +
                readyCount.Value + "/" + totalPlayers.Value +
                " players ready";
        }

        if (loadingText != null) {
            loadingText.text = everyoneReady.Value
                ? "Everyone is ready!"
                : "Preparing the game...";
        }

        if (tipText != null && loadingTips.Length > 0) {
            int tipIndex = Mathf.Clamp(
                currentTip.Value,
                0,
                loadingTips.Length - 1
            );

            tipText.text = loadingTips[tipIndex];
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ReportReadyServerRpc(RpcParams rpcParams = default) {
        ulong clientId = rpcParams.Receive.SenderClientId;

        if (!readyPlayers.Contains(clientId)) {
            readyPlayers.Add(clientId);
            Debug.Log("Player " + clientId + " is ready in the Loading Scene.");

            UpdateProgress();
        }
    }

    private void UpdateProgress(ulong? leavingId = null) {
        if (!IsServer)
            return;

        int total = 0;
        int ready = 0;

        foreach (ulong id in NetworkManager.ConnectedClientsIds) {
            if (id == leavingId)
                continue;

            total++;
            if (readyPlayers.Contains(id))
                ready++;
        }

        totalPlayers.Value = total;
        readyCount.Value = ready;
        progress.Value = total > 0 ? Mathf.RoundToInt((float)ready / total * 100f) : 0;
        everyoneReady.Value = total > 0 && ready == total;

        if (everyoneReady.Value && !advancing) {
            advancing = true;
            StartCoroutine(AdvanceToMinigame());
        }
    }

    private IEnumerator AdvanceToMinigame() {
        yield return new WaitForSeconds(1.5f);
        NetworkManager.SceneManager.LoadScene("Minigame_WordRush", LoadSceneMode.Single);
    }

    private void OnClientDisconnected(ulong clientId) {
        if (!IsServer)
            return;

        readyPlayers.Remove(clientId);
        UpdateProgress(clientId);
    }

    private IEnumerator RotateTips() {
        while (!everyoneReady.Value && loadingTips.Length > 1) {
            yield return new WaitForSeconds(5f);

            currentTip.Value =
                (currentTip.Value + 1) % loadingTips.Length;
        }
    }
}
