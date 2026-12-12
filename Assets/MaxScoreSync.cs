using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class MaxScoreSync : MonoBehaviour
{
    private static MaxScoreSync instance;

    private bool sending;
    private float retryAfter;
    private int rejectedSession = -1;

    public static void EnsureRunning()
    {
        if (instance != null)
        {
            return;
        }

        var syncObject = new GameObject(nameof(MaxScoreSync));
        instance = syncObject.AddComponent<MaxScoreSync>();
        DontDestroyOnLoad(syncObject);
    }

    private void Update()
    {
        int session = GameSession.SessionVersion;
        if (sending || session == rejectedSession ||
            Time.unscaledTime < retryAfter ||
            GameSession.MaxScore <= GameSession.SavedMaxScore)
        {
            return;
        }

        StartCoroutine(SendMaxScore(session));
    }

    private IEnumerator SendMaxScore(int session)
    {
        sending = true;
        int score = GameSession.MaxScore;

        var payload = new ScoreRequest
        {
            score = score,
            username = GameSession.Username
        };

        string url = $"{GameSession.ApiBaseUrl}/api/players/max-score";
        using var request = UnityWebRequest.Put(url, JsonUtility.ToJson(payload));
        request.SetRequestHeader("Content-Type", "application/json");
        request.timeout = 10;

        yield return request.SendWebRequest();
        sending = false;

        if (session != GameSession.SessionVersion)
        {
            yield break;
        }

        if (request.result == UnityWebRequest.Result.Success)
        {
            var response = new ScoreResponse();
            try
            {
                JsonUtility.FromJsonOverwrite(request.downloadHandler.text, response);
            }
            catch (ArgumentException)
            {
                response.maxScore = -1;
            }

            if (response.maxScore >= score)
            {
                GameSession.UpdateMaxScore(response.maxScore);
                yield break;
            }
        }

        if (request.responseCode == 401 || request.responseCode == 403)
        {
            rejectedSession = session;
            Debug.LogWarning("Sign in again to save your pending max score.");
            yield break;
        }

        retryAfter = Time.unscaledTime + 5f;
        Debug.LogWarning($"Max score is pending. Save response was HTTP {request.responseCode}.");
    }

    [Serializable]
    private class ScoreRequest
    {
        public string username;
        public int score;
    }

    [Serializable]
    private class ScoreResponse
    {
        public int maxScore = -1;
    }
}