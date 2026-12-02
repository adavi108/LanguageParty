/*
MainMenuManager.cs
Runs the main menu.
It switches between the Play,
Options and Credits panels,
saves your name and join code,
and tells the game to host or join.
*/
using UnityEngine;
using TMPro;

public class MainMenuManager : MonoBehaviour {
    public GameObject mainMenu;
    public GameObject playMenu;
    public GameObject optionsMenu;
    public GameObject creditsMenu;
    public GameObject nameEntryMenu;
    public GameObject joinCodeMenu;

    public TMP_InputField playerNameInput;
    public TMP_InputField joinCodeInput;

    public static string PlayerName;
    public static string JoinCode;

    private bool isHosting;

    private void Start() {
        ShowMainMenu();
    }

    public void ShowMainMenu() {
        mainMenu.SetActive(true);
        playMenu.SetActive(false);
        optionsMenu.SetActive(false);
        creditsMenu.SetActive(false);
        nameEntryMenu.SetActive(false);
        joinCodeMenu.SetActive(false);
    }

    public void ShowPlayMenu() {
        mainMenu.SetActive(false);
        playMenu.SetActive(true);
        optionsMenu.SetActive(false);
        creditsMenu.SetActive(false);
        nameEntryMenu.SetActive(false);
        joinCodeMenu.SetActive(false);
    }

    public void ShowOptions() {
        mainMenu.SetActive(false);
        playMenu.SetActive(false);
        optionsMenu.SetActive(true);
        creditsMenu.SetActive(false);
        nameEntryMenu.SetActive(false);
        joinCodeMenu.SetActive(false);
    }

    public void ShowCredits() {
        mainMenu.SetActive(false);
        playMenu.SetActive(false);
        optionsMenu.SetActive(false);
        creditsMenu.SetActive(true);
        nameEntryMenu.SetActive(false);
        joinCodeMenu.SetActive(false);
    }

    public void HostGame() {
        isHosting = true;

        mainMenu.SetActive(false);
        playMenu.SetActive(false);
        nameEntryMenu.SetActive(true);
        joinCodeMenu.SetActive(false);
    }

    public void JoinGame() {
        isHosting = false;

        mainMenu.SetActive(false);
        playMenu.SetActive(false);
        nameEntryMenu.SetActive(true);
        joinCodeMenu.SetActive(false);
    }

    public void ContinueNameEntry() {
        PlayerName = playerNameInput.text.Trim();

        if (string.IsNullOrEmpty(PlayerName)) {
            Debug.Log("Please enter a name.");
            return;
        }

        if (isHosting) {
            Debug.Log("Host selected. Player name: " + PlayerName);

            nameEntryMenu.SetActive(false);

            MultiplayerManager.Instance.StartHost();
        }
        else {
            nameEntryMenu.SetActive(false);
            joinCodeMenu.SetActive(true);
        }
    }

    public void ContinueJoinCode() {
        JoinCode = joinCodeInput.text.Trim();

        if (string.IsNullOrEmpty(JoinCode)) {
            Debug.Log("Please enter a game code.");
            return;
        }

        Debug.Log("Joining game...");
        Debug.Log("Player name: " + PlayerName);
        Debug.Log("Game code: " + JoinCode);

        MultiplayerManager.Instance.JoinGame(JoinCode);
    }

    public void BackToPlayMenu() {
        nameEntryMenu.SetActive(false);
        joinCodeMenu.SetActive(false);
        playMenu.SetActive(true);
    }

    public void BackToNameEntry() {
        joinCodeMenu.SetActive(false);
        nameEntryMenu.SetActive(true);
    }

    public void QuitGame() {
        Application.Quit();
    }
}