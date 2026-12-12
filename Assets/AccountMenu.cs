using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

public class AccountMenu : MonoBehaviour
{
    [SerializeField] private GameObject welcomePanel;
    [SerializeField] private GameObject accountPanel;
    [SerializeField] private GameObject difficultyPanel;
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_InputField confirmPasswordInput;
    [SerializeField] private TMP_Text submitLabel;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text signedInText;
    [SerializeField] private string apiBaseUrl = "https://localhost:7265";

    private bool creatingUser;
    private bool submitting;

    private void Start()
    {
        bool returning = GameSession.ReturnToDifficulty;
        GameSession.ReturnToDifficulty = false;

        if (returning && !string.IsNullOrEmpty(GameSession.Username))
        {
            ShowDifficulty();
            return;
        }

        ShowWelcome();
    }

    public void ShowWelcome()
    {
        if (submitting)
        {
            return;
        }

        accountPanel.SetActive(false);
        difficultyPanel.SetActive(false);
        welcomePanel.SetActive(true);
    }

    public void OpenLogin() => ShowForm(false);

    public void OpenCreateUser() => ShowForm(true);

    private void ShowForm(bool createUser)
    {
        creatingUser = createUser;
        passwordInput.text = string.Empty;
        confirmPasswordInput.text = string.Empty;
        statusText.text = string.Empty;
        confirmPasswordInput.gameObject.SetActive(createUser);
        submitLabel.text = createUser ? "Create User" : "Login";

        welcomePanel.SetActive(false);
        accountPanel.SetActive(true);
    }

    public void Submit()
    {
        if (!submitting)
        {
            StartCoroutine(SendAccountRequest());
        }
    }

    private IEnumerator SendAccountRequest()
    {
        submitting = true;
        statusText.text = creatingUser ? "Creating account..." : "Signing in...";

        string action = creatingUser ? "register" : "login";
        string url = $"{apiBaseUrl.TrimEnd('/')}/api/players/{action}";

        var form = new AccountRequest
        {
            username = usernameInput.text.Trim(),
            password = passwordInput.text,
            confirmPassword = confirmPasswordInput.text
        };

        using var request = UnityWebRequest.Post(url, JsonUtility.ToJson(form), "application/json");
        request.timeout = 10;

        yield return request.SendWebRequest();
        submitting = false;

        if (request.result != UnityWebRequest.Result.Success)
        {
            statusText.text = request.responseCode switch
            {
                400 => "Check your username, password length, and password confirmation.",
                401 => "Username or password is incorrect.",
                409 => "That username is already taken.",
                _ => "Request failed. Check that JetGame.Api is running."
            };

            Debug.LogWarning($"Account request failed ({request.responseCode}): {request.error}");
            yield break;
        }

        if (creatingUser)
        {
            OpenLogin();
            statusText.text = "Account created. Log in to play.";
            yield break;
        }

        var player = JsonUtility.FromJson<LoginResponse>(request.downloadHandler.text);
        if (player == null || string.IsNullOrEmpty(player.username))
        {
            statusText.text = "The API returned an invalid login response.";
            yield break;
        }

        GameSession.SignIn(player.username, player.maxScore, apiBaseUrl);
        passwordInput.text = string.Empty;
        confirmPasswordInput.text = string.Empty;
        ShowDifficulty();
    }

    private void ShowDifficulty()
    {
        signedInText.text = $"{GameSession.Username}\nMax Score: {GameSession.MaxScore}";
        welcomePanel.SetActive(false);
        accountPanel.SetActive(false);
        difficultyPanel.SetActive(true);
    }

    public void PlayEasy() => StartGame(EnemySpawner.Difficulty.Easy);
    public void PlayMedium() => StartGame(EnemySpawner.Difficulty.Medium);
    public void PlayPro() => StartGame(EnemySpawner.Difficulty.Pro);

    private void StartGame(EnemySpawner.Difficulty difficulty)
    {
        GameSession.SelectedDifficulty = difficulty;
        SceneManager.LoadScene("Gameplay");
    }

    [Serializable]
    private class AccountRequest
    {
        public string username;
        public string password;
        public string confirmPassword;
    }

    [Serializable]
    private class LoginResponse
    {
        public string username = string.Empty;
        public int maxScore = 0;
    }
}