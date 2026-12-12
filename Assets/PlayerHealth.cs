using TMPro;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI healthText;

    [SerializeField] private GameOverMenu gameOverMenu;

    public int Health { get; private set; } = 100;

    private void Start()
    {
        UpdateText();
    }

    public void TakeDamage(int damage)
    {
        if (Health == 0)
        {
            return;
        }

        Health = Mathf.Max(0, Health - damage);
        UpdateText();

        if (Health == 0)
        {
            gameOverMenu.Show();
            gameObject.SetActive(false);
        }
    }
    public void RestoreHealth(int amount)
    {
        if (Health > 0)
        {
            Health = Mathf.Min(100, Health + amount);
            UpdateText();
        }
    }
    private void UpdateText()
    {
        healthText.text = $"Health: {Health}";
    }
}
