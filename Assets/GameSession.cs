using System;
using UnityEngine;

public static class GameSession
{
    public static string Username { get; private set; } = string.Empty;
    public static string ApiBaseUrl { get; private set; } = string.Empty;
    public static int MaxScore { get; private set; }
    public static int SavedMaxScore { get; private set; }
    public static int SessionVersion { get; private set; }
    public static EnemySpawner.Difficulty? SelectedDifficulty { get; set; }
    public static bool ReturnToDifficulty { get; set; }

    private static string PendingScoreKey =>
        $"JetGame.PendingMaxScore:{ApiBaseUrl.Length}:{ApiBaseUrl}:{Username}";

    public static void SignIn(string username, int maxScore, string apiBaseUrl)
    {
        Username = username;
        ApiBaseUrl = apiBaseUrl.TrimEnd('/');
        SelectedDifficulty = null;
        ReturnToDifficulty = false;
        SessionVersion++;

        SavedMaxScore = maxScore;
        MaxScore = PlayerPrefs.GetInt(PendingScoreKey, 0);
        UpdateMaxScore(maxScore);
        MaxScoreSync.EnsureRunning();
    }

    public static void RecordMaxScore(int score)
    {
        if (string.IsNullOrEmpty(ApiBaseUrl) || score <= MaxScore)
        {
            return;
        }

        MaxScore = score;
        PlayerPrefs.SetInt(PendingScoreKey, score);
        PlayerPrefs.Save();
    }

    public static void UpdateMaxScore(int maxScore)
    {
        SavedMaxScore = Math.Max(SavedMaxScore, maxScore);
        MaxScore = Math.Max(MaxScore, maxScore);

        if (SavedMaxScore >= MaxScore && PlayerPrefs.HasKey(PendingScoreKey))
        {
            PlayerPrefs.DeleteKey(PendingScoreKey);
            PlayerPrefs.Save();
        }
    }
}