using UnityEngine;
using UnityEngine.SceneManagement;

public class Navigation : MonoBehaviour
{
    [Tooltip("Scene to load after logging out. Must be in Build Settings.")]
    [SerializeField] private string loginSceneName = "Login";

    // For ordinary buttons (Home, Shop, Collection, Settings...).
    public void ChangeScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    // For the Logout button: sign the player out of Firebase FIRST,
    // otherwise the Login scene sees a signed-in user and sends them straight back.
    public void Logout()
    {
        if (FirebaseManager.Instance != null)
            FirebaseManager.Instance.Logout();

        SceneManager.LoadScene(loginSceneName);
    }
}
