using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Put this on each BUY button in the shop.
//   Not enough baits -> loads the "InsufficientBait" scene.
//   Enough baits     -> takes the baits off the player's wallet in Firebase (the BaitDisplay updates by itself).
// Remove any other OnClick on the button (like Navigation.ChangeScene) or it will also run.
[RequireComponent(typeof(Button))]
public class ShopBuyButton : MonoBehaviour
{
    [Tooltip("Short name of what this button buys. Saved in the transaction history, e.g. whale_shark.")]
    [SerializeField] private string itemId = "item";
    [SerializeField] private int baitCost = 1;

    [Tooltip("Scene to open when the player can't afford it. Must be in Build Settings.")]
    [SerializeField] private string insufficientSceneName = "InsufficientBait";

    [Tooltip("Optional: shows 'Purchased!' or an error.")]
    [SerializeField] private TMP_Text messageText;

    [Tooltip("Optional: anything else that should happen after a successful purchase.")]
    public UnityEvent onPurchased;

    private bool busy;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(OnPressed);
    }

    private async void OnPressed()
    {
        if (busy) return;
        busy = true;
        try
        {
            if (FirebaseManager.Instance == null || !FirebaseManager.Instance.IsLoggedIn)
            {
                Say("Please log in first (start the game from the Login scene).");
                return;
            }

            var (ok, notEnough, message) = await FirebaseManager.Instance.TrySpendBaits(baitCost, "shop_" + itemId);

            if (notEnough)
            {
                Debug.Log("[ShopBuy] " + message);
                SceneManager.LoadScene(insufficientSceneName);
                return;
            }

            Say(message);
            if (ok) onPurchased.Invoke();
        }
        finally { busy = false; }
    }

    private void Say(string text)
    {
        Debug.Log("[ShopBuy] " + text);
        if (messageText != null) messageText.text = text;
    }
}