/*
MultiplayerManager.cs
Handles all the online stuff:
Connecting to Unity's services,
Creating or joining a game with a code,
Starting the match,
and leaving.
It also decides what happens when someone disconnects,
like kicking everyone to the menu if the host leaves.
*/
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class MultiplayerManager : MonoBehaviour {
    public static MultiplayerManager Instance;

    private ISession currentSession;
    private bool servicesReady;

    public string CurrentJoinCode { get; private set; }

    public bool IsSessionActive => currentSession != null;
    private bool isReturningToMenu;

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private async void Start() {
        await InitializeServices();
    }

    private async Task InitializeServices() {
        try {
            await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn) {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            servicesReady = true;

            Debug.Log("Unity Services initialized!");
            Debug.Log("Player ID: " + AuthenticationService.Instance.PlayerId);
        }
        catch (System.Exception e) {
            Debug.LogError("Services initialization failed: " + e.Message);
        }
    }

    private async Task LoadLobby() {
        Debug.Log("Waiting for network to start...");

        float timeout = 10f;

        while (timeout > 0f) {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.IsHost) {
                break;
            }

            await Task.Delay(100);
            timeout -= 0.1f;
        }

        if (NetworkManager.Singleton == null) {
            Debug.LogError("NetworkManager is missing!");
            return;
        }

        if (!NetworkManager.Singleton.IsListening) {
            Debug.LogError("Network failed to start within 10 seconds!");
            return;
        }

        if (!NetworkManager.Singleton.IsHost) {
            Debug.LogError("Only the host can load the Lobby!");
            return;
        }

        Debug.Log("Loading Lobby scene...");

        NetworkManager.Singleton.SceneManager.LoadScene(
            "Lobby",
            UnityEngine.SceneManagement.LoadSceneMode.Single
        );
    }

    public async void StartHost() {
        try {
            if (!servicesReady) {
                await InitializeServices();
            }

            Debug.Log("Creating host session...");

            SessionOptions options = new SessionOptions {
                MaxPlayers = 6
            }.WithRelayNetwork();

            currentSession = await MultiplayerService.Instance.CreateSessionAsync(options);
            SubscribeToNetworkEvents();

            CurrentJoinCode = currentSession.Code;

            Debug.Log("Join Code: " + CurrentJoinCode);

            await LoadLobby();

            Debug.Log("Host session created!");
            Debug.Log("Session ID: " + currentSession.Id);
            Debug.Log("Session network state: " + currentSession.Network.State);

            if (NetworkManager.Singleton != null) {
                Debug.Log("NGO IsListening: " + NetworkManager.Singleton.IsListening);
                Debug.Log("NGO IsHost: " + NetworkManager.Singleton.IsHost);
                Debug.Log("Connected players: " +
                    NetworkManager.Singleton.ConnectedClients.Count);
            }
        }
        catch (System.Exception e) {
            Debug.LogError("Failed to create session: " + e.Message);
        }
    }

    public async void JoinGame(string joinCode) {
        try {
            if (!servicesReady) {
                await InitializeServices();
            }

            Debug.Log("Joining session with code: " + joinCode);

            currentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode);
            SubscribeToNetworkEvents();

            CurrentJoinCode = currentSession.Code;

            Debug.Log("Joined Session: " + CurrentJoinCode);

            Debug.Log("Successfully joined session!");
            Debug.Log("Session ID: " + currentSession.Id);
            Debug.Log("Session network state: " + currentSession.Network.State);

            if (NetworkManager.Singleton != null) {
                Debug.Log("NGO IsListening: " + NetworkManager.Singleton.IsListening);
                Debug.Log("NGO IsHost: " + NetworkManager.Singleton.IsHost);
                Debug.Log("NGO IsClient: " + NetworkManager.Singleton.IsClient);
                Debug.Log("NGO IsConnectedClient: " +
                    NetworkManager.Singleton.IsConnectedClient);
                Debug.Log("Connected players: " +
                    NetworkManager.Singleton.ConnectedClients.Count);
            }
        }
        catch (System.Exception e) {
            Debug.LogError("Failed to join session: " + e.Message);
        }
    }

    public void StartGame() {
        if (NetworkManager.Singleton == null) {
            Debug.LogError("NetworkManager is missing!");
            return;
        }

        if (!NetworkManager.Singleton.IsHost) {
            Debug.LogWarning("Only the host can start the game!");
            return;
        }

        if (!NetworkManager.Singleton.IsListening) {
            Debug.LogError("Network is not active!");
            return;
        }

        if (NetworkManager.Singleton.ConnectedClients.Count < 2) {
            Debug.LogWarning("You need at least 2 players to start!");
            return;
        }

        if (currentSession == null) {
            Debug.LogError("No active session!");
            return;
        }

        Debug.Log("Locking session...");

        currentSession.AsHost().IsLocked = true;

        Debug.Log("Session locked. Starting game!");

        NetworkManager.Singleton.SceneManager.LoadScene(
            "Loading",
            UnityEngine.SceneManagement.LoadSceneMode.Single
        );
    }

    public void ReturnToMainMenu() {
        if (isReturningToMenu)
            return;

        isReturningToMenu = true;

        Debug.Log("Returning to Main Menu...");

        ISession sessionToLeave = currentSession;

        currentSession = null;
        CurrentJoinCode = null;

        NetworkManager networkManager = NetworkManager.Singleton;

        if (networkManager != null) {
            if (networkManager.IsListening) {
                networkManager.Shutdown();
            }

            Destroy(networkManager.gameObject);
        }

        Instance = null;
        Destroy(gameObject);

        SceneManager.LoadScene("MainMenu");

        if (sessionToLeave != null) {
            _ = LeaveSessionSafely(sessionToLeave);
        }
    }

    private static async Task LeaveSessionSafely(ISession session) {
        try {
            await session.LeaveAsync();
            Debug.Log("Successfully left old session.");
        }
        catch (System.Exception e) {
            Debug.LogWarning("Could not leave old session: " + e.Message);
        }
    }

    private void SubscribeToNetworkEvents() {
        if (NetworkManager.Singleton == null)
            return;

        NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
    }

    private void OnClientDisconnected(ulong clientId) {
        if (isReturningToMenu)
            return;

        NetworkManager networkManager = NetworkManager.Singleton;
        if (networkManager == null)
            return;

        if (!networkManager.IsServer) {
            ReturnToMainMenu();
            return;
        }

        NetworkObject playerObject =
            networkManager.SpawnManager.GetPlayerNetworkObject(clientId);

        if (playerObject != null && playerObject.IsSpawned)
            playerObject.Despawn(true);

        int remainingPlayers = 0;
        foreach (ulong id in networkManager.ConnectedClientsIds) {
            if (id != clientId)
                remainingPlayers++;
        }

        string sceneName = SceneManager.GetActiveScene().name;
        bool safeScene = sceneName == "Lobby" || sceneName == "EndGame";

        if (!safeScene && remainingPlayers < 2)
            ReturnToMainMenu();
    }

    public async void LeaveSession() {
        try {
            if (currentSession != null) {
                await currentSession.LeaveAsync();
                currentSession = null;

                Debug.Log("Left session.");
            }
        }
        catch (System.Exception e) {
            Debug.LogError("Failed to leave session: " + e.Message);
        }
    }

    private void OnDestroy() {
        if (NetworkManager.Singleton != null) {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        if (Instance == this)
            Instance = null;
    }
}