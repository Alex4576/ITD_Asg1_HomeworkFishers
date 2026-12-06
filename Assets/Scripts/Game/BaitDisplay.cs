using System.Threading.Tasks;
using TMPro;
using UnityEngine;

// Put this on the "0 BAITS" object. It shows the player's current baits from Firebase
// and updates by itself whenever baits are spent or earned.
public class BaitDisplay : MonoBehaviour
{
    [Tooltip("The text that shows the number, e.g. the '0'.")]
    [SerializeField] private TMP_Text baitText;
    [Tooltip("Added after the number. Leave empty if 'BAITS' is a separate label.")]
    [SerializeField] private string suffix = "";

    private async void OnEnable()
    {
        if (FirebaseManager.Instance == null)
        {
            Debug.LogWarning("[BaitDisplay] FirebaseManager.Instance is null. Start the game from the Login scene.");
            return;
        }

        FirebaseManager.Instance.OnWalletChanged += HandleChanged;
        await Refresh();
    }

    private void OnDisable()
    {
        if (FirebaseManager.Instance != null)
            FirebaseManager.Instance.OnWalletChanged -= HandleChanged;
    }

    private async void HandleChanged()
    {
        await Refresh();
    }

    public async Task Refresh()
    {
        await FirebaseManager.Instance.EnsureReady();
        if (!FirebaseManager.Instance.IsLoggedIn) return;

        var wallet = await FirebaseManager.Instance.GetWallet();
        if (this == null || baitText == null) return;   // scene changed while loading
        baitText.text = wallet.baits + suffix;
    }
}
