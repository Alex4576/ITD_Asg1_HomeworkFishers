using System.Threading.Tasks;
using TMPro;
using UnityEngine;

// Shows the logged-in player's name (from users/{uid}/profile/displayName) and their id (the uid).
// Put this on an empty GameObject in the Home scene and drag in the two texts.
public class PlayerInfoDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;     // the "PLAYER" text
    [SerializeField] private TMP_Text idText;       // the "Player's ID" text

    [Header("Options")]
    [SerializeField] private string idPrefix = "ID: ";
    [Tooltip("Show only the first few characters of the id, followed by '...'. 0 = show the whole id.")]
    [SerializeField] private int idMaxLength = 8;
    [SerializeField] private string fallbackName = "Player";

    private async void OnEnable()
    {
        await Refresh();
        _ = FirebaseManager.Instance.SyncMyPublicData();
    }

    public async Task Refresh()
    {
        if (FirebaseManager.Instance == null)
        {
            Debug.LogWarning("[PlayerInfo] FirebaseManager.Instance is null. Start the game from the Login scene.");
            return;
        }

        await FirebaseManager.Instance.EnsureReady();
        if (!FirebaseManager.Instance.IsLoggedIn) return;

        // The id is known straight away.
        string uid = FirebaseManager.Instance.Uid;
        if (idText != null)
        {
            bool shorten = idMaxLength > 0 && uid.Length > idMaxLength;
            idText.text = idPrefix + (shorten ? uid.Substring(0, idMaxLength) + "..." : uid);
        }

        // The name comes from the database.
        try
        {
            var profile = await FirebaseManager.Instance.GetMyProfile();
            if (this == null || nameText == null) return;   // scene changed while loading
            nameText.text = (profile != null && !string.IsNullOrEmpty(profile.displayName))
                ? profile.displayName
                : fallbackName;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning(e);
        }
    }
}