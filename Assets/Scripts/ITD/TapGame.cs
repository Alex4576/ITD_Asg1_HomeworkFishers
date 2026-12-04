using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using TMPro;

public class TapGame : MonoBehaviour
{
    [Header("UI")]
    public GameObject gamePanel;
    public GameObject successPanel;
    public GameObject failPanel;

    public TMP_Text timerText;
    public TMP_Text tapsLeftText;

    [Header("Game Settings")]
    public float gameTime = 10f;
    public int targetTaps = 5;

    [Header("Audio")]
    public AudioSource audioSource;

    private float timeLeft;
    private int taps;
    private bool gameActive;

    void Start()
    {
        gameActive = false;
        taps = 0;
        timeLeft = gameTime;

        gamePanel.SetActive(false);
        successPanel.SetActive(false);
        failPanel.SetActive(false);

    }

    void Update()
    {
        if (!gameActive)
            return;

        timeLeft -= Time.deltaTime;

        timerText.text =$"Time: {timeLeft:F1}";
        tapsLeftText.text = $"Taps Left: {targetTaps - taps}";

        if (timeLeft <= 0)
        {
            timeLeft = 0;
            timerText.text = $"Time: {timeLeft:F1}";
            LoseGame();
        }
    }

    public void BaitAttached(SelectEnterEventArgs args)
    {
        audioSource.Play();
        gamePanel.SetActive(true);
        successPanel.SetActive(false);
        failPanel.SetActive(false);

        taps = 0;
        timeLeft = gameTime;
        gameActive = true;

        Destroy(args.interactableObject.transform.gameObject, 0.2f);
    }
    
    public void TapButton()
    {
        if(!gameActive)
            return;

            taps++;

            if (taps >= targetTaps)
            {
                WinGame();
            }
    }

    public void RetryGame()
    {
        // Reset Values
        taps = 0;
        timeLeft = gameTime;
        gameActive = true;

        // Show gameplay panel
        gamePanel.SetActive(true);

        // Hide result panels
        successPanel.SetActive(false);
        failPanel.SetActive(false);

        // Update UI
        timerText.text = $"Time: {timeLeft:F1}";
        tapsLeftText.text = $"Taps Left: {targetTaps - taps}";
    }

    void WinGame()
    {
        gameActive = false;
        gamePanel.SetActive(false);
        successPanel.SetActive(true);
    }

    void LoseGame()
    {
        gameActive = false;
        gamePanel.SetActive(false);
        failPanel.SetActive(true);
    }
}
