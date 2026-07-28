using UnityEngine;
using TMPro;

public class HUDView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private GameObject gameOverPanel;

    public void UpdateScore(int score)
    {
        scoreText.text = $"Бонусы: {score}";
    }

    public void ShowGameOver()
    {
        gameOverPanel.SetActive(true);
    }
}