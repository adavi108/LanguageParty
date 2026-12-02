/*
WordRushManager.cs
It picks questions, shows the answers,
counts down the timer,
checks who is standing on the right box,
hands out points,
and then sends everyone to the end screen.
*/
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using Unity.Netcode;
using UnityEngine;

[System.Serializable]
public class WordQuestion {
    public string prompt;
    public string correct;
    public string[] wrong;
}

public class WordRushManager : NetworkBehaviour {
    public static WordRushManager Instance { get; private set; }

    [Header("Arena")]
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private TMP_Text[] zoneTexts;
    [SerializeField] private SpriteRenderer[] zoneVisuals;

    [Header("UI")]
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text scoreboardText;
    [SerializeField] private TMP_Text messageText;

    [Header("Settings")]
    [SerializeField] private int questionsPerGame = 10;
    [SerializeField] private float secondsPerQuestion = 10f;
    [SerializeField] private string thisSceneName = "Minigame_WordRush";

    private NetworkVariable<int> timeLeft = new NetworkVariable<int>(0);

    private struct Answer {
        public int zone;
        public float time;
    }

    private readonly Dictionary<ulong, Answer> answers = new();
    private readonly Dictionary<ulong, int> occupied = new();
    private readonly int[] pointsByRank = { 10, 7, 5, 3 };

    private bool acceptingAnswers;
    private bool started;
    private int correctIndex;
    private Color[] zoneBaseColors;

    private void Awake() {
        Instance = this;

        zoneBaseColors = new Color[zoneVisuals.Length];
        for (int i = 0; i < zoneVisuals.Length; i++)
            zoneBaseColors[i] = zoneVisuals[i].color;

        SetText(messageText, "");
        SetText(questionText, "");
    }

    public override void OnNetworkSpawn() {
        if (!IsServer) return;

        NetworkManager.SceneManager.OnLoadEventCompleted += OnLoadEventCompleted;
        StartCoroutine(FallbackStart());
    }

    public override void OnNetworkDespawn() {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnLoadEventCompleted;
    }

    private void OnLoadEventCompleted(string sceneName, UnityEngine.SceneManagement.LoadSceneMode mode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut) {
        if (sceneName == thisSceneName)
            BeginGame();
    }

    private IEnumerator FallbackStart() {
        yield return new WaitForSeconds(8f);
        BeginGame();
    }

    private void BeginGame() {
        if (started) return;
        started = true;
        StartCoroutine(GameLoop());
    }

    private void Update() {
        if (IsSpawned && timerText != null)
            timerText.text = timeLeft.Value.ToString();
    }

    public void PlayerEnteredZone(ulong clientId, int zone) {
        occupied[clientId] = zone;

        if (acceptingAnswers)
            answers[clientId] = new Answer { zone = zone, time = Time.time };
    }

    public void PlayerLeftZone(ulong clientId, int zone) {
        if (occupied.TryGetValue(clientId, out int current) && current == zone)
            occupied.Remove(clientId);

        if (acceptingAnswers &&
            answers.TryGetValue(clientId, out Answer a) && a.zone == zone)
            answers.Remove(clientId);
    }

    private IEnumerator GameLoop() {
        ScoreKeeper.Reset();
        foreach (ulong id in NetworkManager.ConnectedClientsIds)
            ScoreKeeper.Scores[id] = 0;

        SendScoreboard();

        for (int i = 3; i > 0; i--) {
            ShowMessageRpc("Get ready... " + i);
            yield return new WaitForSeconds(1f);
        }
        ShowMessageRpc("");

        List<WordQuestion> bank = BuildQuestionBank();
        Shuffle(bank);
        int total = Mathf.Min(questionsPerGame, bank.Count);

        for (int q = 0; q < total; q++)
            yield return PlayQuestion(bank[q], q + 1, total);

        yield return ShowFinalResults();
    }

    private IEnumerator PlayQuestion(WordQuestion q, int number, int total) {
        acceptingAnswers = false;
        answers.Clear();

        TeleportPlayersToSpawns();
        yield return new WaitForSeconds(0.7f);

        List<string> options = new List<string> { q.correct, q.wrong[0], q.wrong[1], q.wrong[2] };
        Shuffle(options);
        correctIndex = options.IndexOf(q.correct);

        answers.Clear();

        foreach (var kv in occupied)
            answers[kv.Key] = new Answer { zone = kv.Value, time = Time.time };

        ShowQuestionRpc(q.prompt, options[0], options[1], options[2], options[3], number, total);
        acceptingAnswers = true;

        float t = secondsPerQuestion;
        float allAnsweredFor = 0f;

        while (t > 0f) {
            timeLeft.Value = Mathf.CeilToInt(t);

            if (AllPlayersAnswered()) {
                allAnsweredFor += Time.deltaTime;
                if (allAnsweredFor >= 1.5f) break;
            }
            else {
                allAnsweredFor = 0f;
            }

            t -= Time.deltaTime;
            yield return null;
        }

        acceptingAnswers = false;
        timeLeft.Value = 0;

        List<KeyValuePair<ulong, Answer>> winners = new();
        foreach (var kv in answers) {
            if (!NetworkManager.ConnectedClients.ContainsKey(kv.Key)) continue;
            if (kv.Value.zone == correctIndex)
                winners.Add(kv);
        }
        winners.Sort((a, b) => a.Value.time.CompareTo(b.Value.time));

        StringBuilder result = new StringBuilder();
        result.AppendLine("The answer was: " + options[correctIndex]);

        if (winners.Count == 0) {
            result.Append("Nobody got it!");
        }
        else {
            for (int rank = 0; rank < winners.Count; rank++) {
                int pts = pointsByRank[Mathf.Min(rank, pointsByRank.Length - 1)];
                ulong id = winners[rank].Key;
                ScoreKeeper.Add(id, pts);
                result.Append("+" + pts + " " + GetPlayerName(id) + "    ");
            }
        }

        ShowResultRpc(correctIndex, result.ToString());
        SendScoreboard();

        yield return new WaitForSeconds(3.5f);
        ShowMessageRpc("");
    }

    private IEnumerator ShowFinalResults() {
        int bestScore = -1;
        foreach (ulong id in NetworkManager.ConnectedClientsIds) {
            ScoreKeeper.Scores.TryGetValue(id, out int s);
            if (s > bestScore) bestScore = s;
        }

        List<string> winners = new List<string>();
        foreach (ulong id in NetworkManager.ConnectedClientsIds) {
            ScoreKeeper.Scores.TryGetValue(id, out int s);
            if (s == bestScore) winners.Add(GetPlayerName(id));
        }

        ShowQuestionRpc("Game over!", "", "", "", "", 0, 0);

        if (winners.Count == 1)
            ShowMessageRpc("WINNER\n" + winners[0] + " (" + bestScore + " pts)");
        else
            ShowMessageRpc("IT'S A TIE!\n" + string.Join(" & ", winners) + " (" + bestScore + " pts)");

        yield return new WaitForSeconds(4f);

        NetworkManager.SceneManager.LoadScene("EndGame", UnityEngine.SceneManagement.LoadSceneMode.Single);
    }

    private bool AllPlayersAnswered() {
        foreach (ulong id in NetworkManager.ConnectedClientsIds) {
            if (!answers.ContainsKey(id)) return false;
        }
        return true;
    }

    private void TeleportPlayersToSpawns() {
        int i = 0;
        foreach (ulong id in NetworkManager.ConnectedClientsIds) {
            NetworkObject po = NetworkManager.SpawnManager.GetPlayerNetworkObject(id);
            if (po != null && po.TryGetComponent(out PlayerTeleport teleport))
                teleport.TeleportRpc(spawnPoints[i % spawnPoints.Length].position);
            i++;
        }
    }

    private string GetPlayerName(ulong id) {
        NetworkObject po = NetworkManager.SpawnManager.GetPlayerNetworkObject(id);
        if (po != null && po.TryGetComponent(out LobbyPlayerData data)) {
            string n = data.PlayerName.Value.ToString();
            if (!string.IsNullOrWhiteSpace(n)) return n;
        }
        return "Player " + id;
    }

    private void SendScoreboard() {
        List<KeyValuePair<ulong, int>> list = new();
        foreach (ulong id in NetworkManager.ConnectedClientsIds) {
            ScoreKeeper.Scores.TryGetValue(id, out int s);
            list.Add(new KeyValuePair<ulong, int>(id, s));
        }
        list.Sort((a, b) => b.Value.CompareTo(a.Value));

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < list.Count; i++) {
            sb.Append((i + 1) + ". " + GetPlayerName(list[i].Key) + ": " + list[i].Value);
            if (i < list.Count - 1) sb.Append("      ");
        }

        UpdateScoreboardRpc(sb.ToString());
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShowQuestionRpc(string prompt, string a, string b, string c, string d, int number, int total) {
        SetText(questionText, prompt);
        SetText(roundText, total > 0 ? "Question " + number + "/" + total : "");
        SetText(messageText, "");

        string[] opts = { a, b, c, d };
        for (int i = 0; i < zoneTexts.Length && i < opts.Length; i++)
            zoneTexts[i].text = opts[i];

        for (int i = 0; i < zoneVisuals.Length; i++)
            zoneVisuals[i].color = zoneBaseColors[i];
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShowResultRpc(int correct, string message) {
        for (int i = 0; i < zoneVisuals.Length; i++) {
            if (i == correct) {
                zoneVisuals[i].color = new Color(0.3f, 1f, 0.4f, 0.9f);
            }
            else {
                Color c = zoneBaseColors[i];
                c.a = 0.15f;
                zoneVisuals[i].color = c;
            }
        }

        SetText(messageText, message);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShowMessageRpc(string message) {
        SetText(messageText, message);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void UpdateScoreboardRpc(string text) {
        SetText(scoreboardText, text);
    }

    private static void SetText(TMP_Text target, string value) {
        if (target != null) target.text = value;
    }

    private static void Shuffle<T>(List<T> list) {
        for (int i = list.Count - 1; i > 0; i--) {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private static WordQuestion Q(string prompt, string correct, string w1, string w2, string w3) {
        return new WordQuestion { prompt = prompt, correct = correct, wrong = new[] { w1, w2, w3 } };
    }

    private static List<WordQuestion> BuildQuestionBank() {
        return new List<WordQuestion> {
            Q("What does \"perro\" mean?", "Dog", "Cat", "Bird", "Fish"),
            Q("¿Qué significa \"house\"?", "Casa", "Perro", "Mesa", "Libro"),
            Q("What does \"agua\" mean?", "Water", "Fire", "Milk", "Bread"),
            Q("¿Qué significa \"apple\"?", "Manzana", "Naranja", "Plátano", "Uva"),
            Q("What does \"libro\" mean?", "Book", "Pen", "Table", "Door"),
            Q("¿Qué significa \"school\"?", "Escuela", "Casa", "Tienda", "Parque"),
            Q("What does \"rojo\" mean?", "Red", "Blue", "Green", "Yellow"),
            Q("¿Qué significa \"friend\"?", "Amigo", "Hermano", "Maestro", "Vecino"),
            Q("What does \"gato\" mean?", "Cat", "Dog", "Mouse", "Horse"),
            Q("¿Qué significa \"tree\"?", "Árbol", "Flor", "Río", "Montaña"),
            Q("What does \"ventana\" mean?", "Window", "Door", "Wall", "Floor"),
            Q("¿Qué significa \"to eat\"?", "Comer", "Beber", "Correr", "Dormir"),
            Q("What does \"escribir\" mean?", "To write", "To read", "To sing", "To draw"),
            Q("¿Qué significa \"tomorrow\"?", "Mañana", "Ayer", "Hoy", "Noche"),
            Q("What does \"semana\" mean?", "Week", "Day", "Month", "Year"),
        };
    }
}