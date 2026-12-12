using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class GameScore : MonoBehaviour
{
    public int Score { get; private set; }

    private TextMeshProUGUI scoreText;

    private void Awake()
    {
        scoreText = GetComponent<TextMeshProUGUI>();
        UpdateText();
    }

    public void AwardEnemyHit()
    {
        Score += 10;
        GameSession.RecordMaxScore(Score);
        UpdateText();
    }

    private void UpdateText()
    {
        scoreText.text = $"Score: {Score}";
    }
}
