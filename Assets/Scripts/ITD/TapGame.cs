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

    [Header("Database")]
    [Tooltip("The FishingFlow object. When set, winning saves the catch to Firebase and shows the result page.")]
    public FishingFlow fishingFlow;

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
        Debug.Log($"[TapGame] Tap pressed (gameActive: {gameActive}, taps so far: {taps}/{targetTaps})");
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
        // This rod is spawned from a prefab while the game runs, and a prefab can't hold a link to an
        // object in the scene. So find FishingFlow now, and hand it THIS rod's result page.
        if (fishingFlow == null)
            fishingFlow = FindFirstObjectByType<FishingFlow>();
        Debug.Log($"[TapGame] WinGame. Fishing Flow found: {fishingFlow != null}");

        if (fishingFlow != null)
        {
            var panel = successPanel.GetComponentInChildren<FishDetailPanel>(true);
            if (panel != null) fishingFlow.SetResultPanel(panel);
            else Debug.LogWarning("[TapGame] No FishDetailPanel found on the Success Canvas.");

            // Make sure this rod's pages open when the save finishes (or fails).
            fishingFlow.onCaught.RemoveListener(ShowSuccessPanel);
            fishingFlow.onCaught.AddListener(ShowSuccessPanel);
            fishingFlow.onEscaped.RemoveListener(ShowFail);
            fishingFlow.onEscaped.AddListener(ShowFail);

            fishingFlow.MinigameWon();      // saves the catch, fills the result page, then calls ShowSuccessPanel
        }
        else
        {
            successPanel.SetActive(true);   // no database link: old behaviour
        }
    }

    void LoseGame()
    {
        gameActive = false;
        gamePanel.SetActive(false);
        failPanel.SetActive(true);
    }

    // Called by FishingFlow once the catch is saved.
    public void ShowSuccessPanel()
    {
        Debug.Log("[TapGame] Showing the success page.");
        gameActive = false;
        gamePanel.SetActive(false);
        failPanel.SetActive(false);
        successPanel.SetActive(true);
    }

    private void OnDestroy()
    {
        if (fishingFlow == null) return;
        fishingFlow.onCaught.RemoveListener(ShowSuccessPanel);
        fishingFlow.onEscaped.RemoveListener(ShowFail);
    }

    // Used by FishingFlow's "On Escaped" event (e.g. the catch couldn't be saved).
    public void ShowFail()
    {
        gameActive = false;
        gamePanel.SetActive(false);
        successPanel.SetActive(false);
        failPanel.SetActive(true);
    }
}
