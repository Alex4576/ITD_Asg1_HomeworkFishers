using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Drives three screens: Login, Sign Up and Forgot Password.
// Put this on its own GameObject (e.g. "Auth") that is NOT inside any of the screens,
// so it stays active while screens are switched on and off.
// All buttons are hooked up here in code, so you don't need to set any OnClick events.
public class AuthUI : MonoBehaviour
{
    [Header("Screens (each is a Canvas or panel that gets switched on/off)")]
    [SerializeField] private GameObject loginPanel;       // Login screen
    [SerializeField] private GameObject registerPanel;    // Sign Up screen
    [SerializeField] private GameObject forgotPanel;      // Forgot Password screen
    [SerializeField] private GameObject loadingOverlay;   // optional

    [Header("Login screen")]
    [SerializeField] private TMP_InputField loginEmail;
    [SerializeField] private TMP_InputField loginPassword;
    [SerializeField] private Button loginButton;             // "Login"
    [SerializeField] private Button createAccountButton;     // "Create account" -> Sign Up screen
    [SerializeField] private Button forgotPasswordButton;    // "Forgot Password" -> Forgot screen

    [Header("Sign Up screen")]
    [SerializeField] private TMP_InputField registerName;
    [SerializeField] private TMP_InputField registerEmail;
    [SerializeField] private TMP_InputField registerPassword;
    [SerializeField] private Button registerButton;          // "Sign Up"
    [SerializeField] private Button haveAccountButton;       // "Sign In" -> Login screen

    [Header("Forgot Password screen")]
    [SerializeField] private TMP_InputField forgotEmail;
    [SerializeField] private Button forgotButton;            // "Send reset link"
    [SerializeField] private Button rememberPasswordButton;  // "Login" link -> Login screen
    [SerializeField] private Button backToLoginButton;       // "Back to Login" -> Login screen

    [Header("Update Password screen")]
    [SerializeField] private GameObject changePasswordPanel;
    [SerializeField] private Button updatePasswordLinkButton;    // a link on the Forgot screen that opens this screen
    [SerializeField] private Button changeCreateAccountButton;   // "Create account" link on this screen
    [SerializeField] private Button changeBackToLoginButton; 

    [Header("Messages")]
    [Tooltip("One text label per screen (each screen is hidden when another is shown, so each needs its own).")]
    [SerializeField] private TMP_Text[] messageTexts;
    [SerializeField] private Color errorColor = new Color(1f, 0.45f, 0.45f);
    [SerializeField] private Color successColor = new Color(0.45f, 1f, 0.55f);

    [Header("After login")]
    [Tooltip("Scene to load after a successful login. Must be added in File > Build Settings.")]
    [SerializeField] private string nextSceneName = "MainMenu";

    private static readonly Regex EmailRegex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    private const int MinNameLength = 3;
    private const int MaxNameLength = 16;
    private const int MinPasswordLength = 6;   // Firebase's minimum

    private async void Start()
    {
        Hook(loginButton, OnLoginClicked);
        Hook(registerButton, OnRegisterClicked);
        Hook(forgotButton, OnForgotClicked);

        Hook(createAccountButton, ShowRegister);
        Hook(forgotPasswordButton, ShowForgot);
        
        Hook(haveAccountButton, ShowLogin);
        Hook(rememberPasswordButton, ShowLogin);
        Hook(backToLoginButton, ShowLogin);
        Hook(updatePasswordLinkButton, ShowChangePassword);
        Hook(changeCreateAccountButton, ShowRegister);
        Hook(changeBackToLoginButton, ShowLogin);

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

    private static void Hook(Button button, UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    // ---------- Screen switching ----------

    public void ShowLogin()    { SetScreens(true, false, false); ShowMessage("", false); }
    public void ShowRegister() { SetScreens(false, true, false); ShowMessage("", false); }
    public void ShowForgot()   { SetScreens(false, false, true); ShowMessage("", false); }

    public void ShowChangePassword() { SetScreens(false, false, false, true); ShowMessage("", false); }
        private void SetScreens(bool login, bool register, bool forgot, bool change = false)
    {
        if (loginPanel != null) loginPanel.SetActive(login);
        if (registerPanel != null) registerPanel.SetActive(register);
        if (forgotPanel != null) forgotPanel.SetActive(forgot);
        if (changePasswordPanel != null) changePasswordPanel.SetActive(change);
    }   

    // Optional: hook to a "Show password" Toggle (On Value Changed -> bool).
    public void TogglePasswordVisibility(bool show)
    {
        var type = show ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
        foreach (var f in new[] { loginPassword, registerPassword })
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
        Debug.Log("[AuthUI] Sign Up clicked");
        string displayName = registerName.text.Trim();
        string email = registerEmail.text.Trim();
        string password = registerPassword.text;

        if (displayName.Length < MinNameLength || displayName.Length > MaxNameLength)
        {
            ShowMessage($"Player name must be {MinNameLength}-{MaxNameLength} characters.", true);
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
        // Also log to the Console so you can see messages even without a label assigned.
        if (!string.IsNullOrEmpty(text)) Debug.Log("[AuthUI] " + text);

        if (messageTexts == null) return;
        foreach (var label in messageTexts)
        {
            if (label == null) continue;
            label.text = text;
            label.color = isError ? errorColor : successColor;
        }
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