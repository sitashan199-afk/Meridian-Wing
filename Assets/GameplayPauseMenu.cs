using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

public class GameplayPauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameScore gameScore;
    [SerializeField] private TMP_Text statusText;

    private bool paused;
    private bool saving;
    private bool sessionExpired;
    private float previousTimeScale;

    private void Awake()
    {
        pausePanel.SetActive(false);
    }

    public void OpenPause()
    {
        if (paused || gameOverPanel.activeInHierarchy || Time.timeScale <= 0f)
        {
            return;
        }

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        paused = true;

        statusText.text = string.Empty;
        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        if (paused && !saving)
        {
            ClosePause();
        }
    }

    public void QuitWithoutSaving()
    {
        if (paused && !saving)
        {
            ReturnToMenu();
        }
    }

    public void SaveAndQuit()
    {
        if (!paused || saving)
        {
            return;
        }

        if (string.IsNullOrEmpty(GameSession.ApiBaseUrl))
        {
            statusText.text = "Sign in to save a score.";
            return;
        }

        StartCoroutine(SaveScore());
    }

    private IEnumerator SaveScore()
    {
        saving = true;
        statusText.text = "Saving score...";

        int score = gameScore.Score;
        string url = $"{GameSession.ApiBaseUrl}/api/players/score";
        string json = JsonUtility.ToJson(new ScoreRequest { score = score });

        using var request = UnityWebRequest.Put(url, json);
        request.SetRequestHeader("Content-Type", "application/json");
        request.timeout = 10;

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            saving = false;
            sessionExpired = request.responseCode == 401 || request.responseCode == 403;
            statusText.text = sessionExpired
                ? "Session expired. Quit without saving and sign in again."
                : "Could not save. Check JetGame.Api and try again.";
            yield break;
        }

        var saved = new ScoreResponse();
        try
        {
            JsonUtility.FromJsonOverwrite(request.downloadHandler.text, saved);
        }
        catch (ArgumentException)
        {
            saved.lastScore = -1;
        }

        if (saved.lastScore != score || saved.maxScore < score)
        {
            saving = false;
            statusText.text = "Could not confirm the saved score. Try again.";
            yield break;
        }

        GameSession.UpdateMaxScore(saved.maxScore);
        sessionExpired = false;
        ReturnToMenu();
    }

    private void ClosePause()
    {
        Time.timeScale = previousTimeScale;
        paused = false;
        pausePanel.SetActive(false);
    }

    private void ReturnToMenu()
    {
        GameSession.ReturnToDifficulty = !sessionExpired;
        ClosePause();
        SceneManager.LoadScene("Login");
    }

    private void OnDestroy()
    {
        if (paused)
        {
            Time.timeScale = previousTimeScale;
        }
    }

    [Serializable]
    private class ScoreRequest
    {
        public int score;
    }

    [Serializable]
    private class ScoreResponse
    {
        public int lastScore = -1;
        public int maxScore = -1;
    }
}
