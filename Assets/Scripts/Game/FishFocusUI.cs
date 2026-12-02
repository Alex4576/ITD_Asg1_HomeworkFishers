using System;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Lives in the focus scene. Reads FishFocusRequest.SpeciesId, loads that fish from Firebase
// and fills the page. BACK returns to the collection scene.
public class FishFocusUI : MonoBehaviour
{
    [Header("Scenes (exact names from Build Settings)")]
    [SerializeField] private string collectionSceneName = "Collection";

    [Header("Page")]
    [SerializeField] private FishDetailPanel detailPanel;
    [SerializeField] private Button backButton;
    [Tooltip("Optional: small line for 'Loading...' and errors. Do NOT use a label you want to keep (it gets overwritten).")]
    [SerializeField] private TMP_Text statusText;

    private async void Start()
    {
        if (backButton != null)
            backButton.onClick.AddListener(() => SceneManager.LoadScene(collectionSceneName));

        await Load();
    }

    private async Task Load()
    {
        string id = FishFocusRequest.SpeciesId;
        if (string.IsNullOrEmpty(id))
        {
            SetStatus("No fish selected.");
            return;
        }

        if (FirebaseManager.Instance == null)
        {
            Debug.LogWarning("[FishFocus] FirebaseManager.Instance is null. Start the game from the Login scene.");
            SetStatus("Setup error: start the game from the Login scene.");
            return;
        }

        await FirebaseManager.Instance.EnsureReady();
        if (!FirebaseManager.Instance.IsLoggedIn)
        {
            SetStatus("Please log in again.");
            return;
        }

        SetStatus("Loading...");

        try
        {
            var species = (await FirebaseManager.Instance.GetAllSpecies())
                .FirstOrDefault(s => s.id == id);

            if (species == null)
            {
                Debug.LogWarning($"[FishFocus] Species '{id}' not found in catalog.");
                SetStatus("That fish isn't in the catalog.");
                return;
            }

            var records = await FirebaseManager.Instance.GetRecords();
            var owned = (await FirebaseManager.Instance.GetMyFish())
                .Where(f => f.speciesId == id).ToList();

            records.TryGetValue(id, out SpeciesRecord record);

            // Fish caught before records existed: build the record from the fish list,
            // the same way the Collection page does.
            if (record == null && owned.Count > 0)
            {
                var heaviest = owned.OrderByDescending(f => f.weightKg).First();
                record = new SpeciesRecord
                {
                    speciesId = id,
                    maxWeightKg = heaviest.weightKg,
                    colorId = heaviest.colorId,
                    skinId = heaviest.skinId,
                    caughtAt = heaviest.caughtAt,
                    timesCaught = owned.Count
                };
            }

            if (record == null || record.timesCaught <= 0)
            {
                SetStatus("Catch this fish to unlock its details.");
                return;
            }

            detailPanel.Show(species, record, owned);
            Debug.Log($"[FishFocus] Showing {species.id} ({species.name}), best {record.maxWeightKg:0.00} kg.");
            SetStatus("");
        }
        catch (Exception e)
        {
            Debug.LogWarning(e);
            SetStatus("Couldn't load this fish. Check your connection.");
        }
    }

    private void SetStatus(string text)
    {
        if (statusText != null) statusText.text = text;
    }
}
