/*
ScoreKeeper.cs
A simple scoreboard in memory that remembers each player's points.
It keeps them between scenes so the end screen can read them.
*/
using System.Collections.Generic;

public static class ScoreKeeper {
    public static readonly Dictionary<ulong, int> Scores = new();

    public static void Reset() {
        Scores.Clear();
    }

    public static void Add(ulong clientId, int points) {
        Scores.TryGetValue(clientId, out int current);
        Scores[clientId] = current + points;
    }
}