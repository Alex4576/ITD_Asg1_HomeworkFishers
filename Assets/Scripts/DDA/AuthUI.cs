using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Drives the login / register / forgot-password screens.
// Put this on a GameObject in your Login scene (the same scene as FirebaseManager,
// or any scene loaded after it). Assign everything in the Inspector.
public class AuthUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject loginPanel;
    [SerializeField] private GameObject registerPanel;
    [SerializeField] private GameObject forgotPanel;
    [SerializeField] private GameObject loadingOverlay;   // optional spinner / dim panel

    [Header("Login")]
    [SerializeField] private TMP_InputField loginEmail;
    [SerializeField] private TMP_InputField loginPassword;
    [SerializeField] private Button loginButton;

    [Header("Register")]
    [SerializeField] private TMP_InputField registerName;
    [SerializeField] private TMP_InputField registerEmail;
    [SerializeField] private TMP_InputField registerPassword;
    [SerializeField] private TMP_InputField registerConfirm;
    [SerializeField] private Button registerButton;

    [Header("Forgot password")]
    [SerializeField] private TMP_InputField forgotEmail;
    [SerializeField] private Button forgotButton;

    [Header("Shared")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Color errorColor = new Color(0.9f, 0.25f, 0.25f);
    [SerializeField] private Color successColor = new Color(0.2f, 0.7f, 0.3f);
    [Tooltip("Scene to load after a successful login. Must be in Build Settings.")]
    [SerializeField] private string nextSceneName = "MainMenu";

    private static readonly Regex EmailRegex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    private const int MinNameLength = 3;
    private const int MaxNameLength = 16;
    private const int MinPasswordLength = 6;   // Firebase's minimum

    private async void Start()
    {
        if (loginButton != null) loginButton.onClick.AddListener(OnLoginClicked);
        if (registerButton != null) registerButton.onClick.AddListener(OnRegisterClicked);
        if (forgotButton != null) forgotButton.onClick.AddListener(OnForgotClicked);

        ShowLogin();

        if (FirebaseManager.Instance == null)
        {
            ShowMessage("Setup error: add a FirebaseManager to this scene.", true);
            return;
        }

        SetBusy(true);
        await FirebaseManager.Instance.EnsureReady();
        SetBusy(false);

        // Firebase remembers the last signed-in user, so skip the login screen.
        if (FirebaseManager.Instance.IsLoggedIn)
            GoToGame();
    }

    // ---------- Panel switching (hook these to your "Sign up" / "Back" buttons) ----------

    public void ShowLogin()    { SetPanels(true, false, false); ShowMessage("", false); }
    public void ShowRegister() { SetPanels(false, true, false); ShowMessage("", false); }
    public void ShowForgot()   { SetPanels(false, false, true); ShowMessage("", false); }

    private void SetPanels(bool login, bool register, bool forgot)
    {
        if (loginPanel != null) loginPanel.SetActive(login);
        if (registerPanel != null) registerPanel.SetActive(register);
        if (forgotPanel != null) forgotPanel.SetActive(forgot);
    }

    // Hook to a "Show password" Toggle (On Value Changed -> bool).
    public void TogglePasswordVisibility(bool show)
    {
        var type = show ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
        foreach (var f in new[] { loginPassword, registerPassword, registerConfirm })
        {
            if (f == null) continue;
            f.contentType = type;
            f.ForceLabelUpdate();
        }
    }

    // ---------- Button handlers ----------

    private async void OnLoginClicked()
    {
        string email = loginEmail.text.Trim();
        string password = loginPassword.text;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowMessage("Please enter your email and password.", true);
            return;
        }
        if (!EmailRegex.IsMatch(email))
        {
            ShowMessage("That email address doesn't look right.", true);
            return;
        }

        SetBusy(true);
        var (ok, message) = await FirebaseManager.Instance.Login(email, password);
        SetBusy(false);

        ShowMessage(message, !ok);
        if (ok) GoToGame();
    }

    private async void OnRegisterClicked()
    {
        string displayName = registerName.text.Trim();
        string email = registerEmail.text.Trim();
        string password = registerPassword.text;
        string confirm = registerConfirm.text;

        if (displayName.Length < MinNameLength || displayName.Length > MaxNameLength)
        {
            ShowMessage($"Username must be {MinNameLength}-{MaxNameLength} characters.", true);
            return;
        }
        if (!EmailRegex.IsMatch(email))
        {
            ShowMessage("That email address doesn't look right.", true);
            return;
        }
        if (password.Length < MinPasswordLength)
        {
            ShowMessage($"Password must be at least {MinPasswordLength} characters.", true);
            return;
        }
        if (password != confirm)
        {
            ShowMessage("Passwords don't match.", true);
            return;
        }

        SetBusy(true);
        var (ok, message) = await FirebaseManager.Instance.Register(displayName, email, password);
        SetBusy(false);

        ShowMessage(message, !ok);
        if (ok) GoToGame();   // Register also signs the player in.
    }

    private async void OnForgotClicked()
    {
        string email = forgotEmail.text.Trim();
        if (!EmailRegex.IsMatch(email))
        {
            ShowMessage("Enter the email you registered with.", true);
            return;
        }

        SetBusy(true);
        var (ok, message) = await FirebaseManager.Instance.ResetPassword(email);
        SetBusy(false);

        ShowMessage(message, !ok);
    }

    // ---------- Helpers ----------

    private void GoToGame()
    {
        SceneManager.LoadScene(nextSceneName);
    }

    private void ShowMessage(string text, bool isError)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageText.color = isError ? errorColor : successColor;
    }

    // Disables buttons while a request is running so players can't double-tap.
    private void SetBusy(bool busy)
    {
        if (loadingOverlay != null) loadingOverlay.SetActive(busy);
        if (loginButton != null) loginButton.interactable = !busy;
        if (registerButton != null) registerButton.interactable = !busy;
        if (forgotButton != null) forgotButton.interactable = !busy;
    }
}
