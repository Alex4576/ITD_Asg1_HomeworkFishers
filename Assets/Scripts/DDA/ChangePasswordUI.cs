using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put this on an empty GameObject next to your "Update Password" fields (it can sit on the panel itself).
// The player must be logged in. They type their player name, current password and a new password.
public class ChangePasswordUI : MonoBehaviour
{
    [Header("Fields")]
    [Tooltip("Needed when this screen is shown BEFORE logging in (like on the Login scene). Not needed if the player is already logged in.")]
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField nameInput;               // the player name they registered with
    [SerializeField] private TMP_InputField currentPasswordInput;
    [SerializeField] private TMP_InputField newPasswordInput;
    [Tooltip("Optional: 'type the new password again'.")]
    [SerializeField] private TMP_InputField confirmPasswordInput;

    [Header("Buttons and messages")]
    [SerializeField] private Button updateButton;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Color errorColor = new Color(1f, 0.45f, 0.45f);
    [SerializeField] private Color successColor = new Color(0.45f, 1f, 0.55f);

    private const int MinPasswordLength = 6;   // Firebase's minimum
    private bool busy;

    private void Awake()
    {
        if (updateButton != null) updateButton.onClick.AddListener(OnUpdateClicked);
    }

    private void OnEnable()
    {
        ShowMessage("", false);
    }

    private async void OnUpdateClicked()
    {
        if (busy) return;

        string email = emailInput != null ? emailInput.text.Trim() : "";
        string playerName = nameInput != null ? nameInput.text.Trim() : "";
        string current = currentPasswordInput != null ? currentPasswordInput.text : "";
        string newPassword = newPasswordInput != null ? newPasswordInput.text : "";
        string confirm = confirmPasswordInput != null ? confirmPasswordInput.text : newPassword;

        if (playerName.Length == 0 || current.Length == 0 || newPassword.Length == 0)
        {
            ShowMessage("Please fill in every field.", true);
            return;
        }
        if (newPassword.Length < MinPasswordLength)
        {
            ShowMessage($"New password must be at least {MinPasswordLength} characters.", true);
            return;
        }
        if (newPassword == current)
        {
            ShowMessage("The new password must be different from the current one.", true);
            return;
        }
        if (newPassword != confirm)
        {
            ShowMessage("The new passwords don't match.", true);
            return;
        }
        if (FirebaseManager.Instance == null)
        {
            ShowMessage("Setup error: start the game from the Login scene.", true);
            return;
        }

        bool loggedIn = FirebaseManager.Instance.IsLoggedIn;
        if (!loggedIn && emailInput == null)
        {
            ShowMessage("Please log in first.", true);
            return;
        }
        if (!loggedIn && email.Length == 0)
        {
            ShowMessage("Please enter your email.", true);
            return;
        }

        busy = true;
        if (updateButton != null) updateButton.interactable = false;
        try
        {
            var (ok, message) = await FirebaseManager.Instance.ChangePasswordWithEmail(email, playerName, current, newPassword);
            ShowMessage(message, !ok);

            if (ok)
            {
                if (currentPasswordInput != null) currentPasswordInput.text = "";
                if (newPasswordInput != null) newPasswordInput.text = "";
                if (confirmPasswordInput != null) confirmPasswordInput.text = "";
            }
        }
        finally
        {
            busy = false;
            if (updateButton != null) updateButton.interactable = true;
        }
    }

    private void ShowMessage(string text, bool isError)
    {
        if (!string.IsNullOrEmpty(text)) Debug.Log("[ChangePassword] " + text);
        if (messageText == null) return;
        messageText.text = text;
        messageText.color = isError ? errorColor : successColor;
    }
}