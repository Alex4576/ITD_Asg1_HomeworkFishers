using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put this on the "Scan QR Code" button (Home page).
//   Test mode: every press gives 1 bait (TEMPORARY, so you can test fishing).
//   Real mode: call OnCodeScanned("<text inside the QR>") from the QR scanner; each code works once per player.
[RequireComponent(typeof(Button))]
public class ScanQrButton : MonoBehaviour
{
    public enum Mode { TestGiveOneBait, RealQrCode }

    [SerializeField] private Mode mode = Mode.TestGiveOneBait;
    [Tooltip("Optional: shows 'You earned 1 bait!' or an error.")]
    [SerializeField] private TMP_Text messageText;

    private bool busy;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(OnPressed);
    }

    private async void OnPressed()
    {
        if (mode != Mode.TestGiveOneBait) return;   // real mode waits for a scanned code
        if (busy) return;
        busy = true;
        try
        {
            if (!Ready()) return;
            var (ok, message) = await FirebaseManager.Instance.GrantTestBait();
            Say(message);
        }
        finally { busy = false; }
    }

    // The QR scanner calls this with the text it read.
    public async void OnCodeScanned(string code)
    {
        if (busy) return;
        busy = true;
        try
        {
            if (!Ready()) return;
            var (ok, message) = await FirebaseManager.Instance.ClaimQrCode(code);
            Say(message);
        }
        finally { busy = false; }
    }

    private bool Ready()
    {
        if (FirebaseManager.Instance == null || !FirebaseManager.Instance.IsLoggedIn)
        {
            Say("Please log in first (start the game from the Login scene).");
            return false;
        }
        return true;
    }

    private void Say(string text)
    {
        Debug.Log("[ScanQr] " + text);
        if (messageText != null) messageText.text = text;
    }
}
