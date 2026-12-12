using TMPro;
using UnityEngine;

public class GameplayHud : MonoBehaviour
{
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text maxScoreText;

    private int displayedMaxScore = -1;

    private void Start()
    {
        string username = string.IsNullOrEmpty(GameSession.Username)
            ? "Guest"
            : GameSession.Username;

        playerNameText.text = $"Player: {username}";
    }

    private void LateUpdate()
    {
        if (displayedMaxScore == GameSession.MaxScore)
        {
            return;
        }

        displayedMaxScore = GameSession.MaxScore;
        maxScoreText.text = $"Max Score: {displayedMaxScore}";
    }
}