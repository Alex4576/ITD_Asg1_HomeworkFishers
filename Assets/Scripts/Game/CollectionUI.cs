using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Put this on the Collection page object.
// Shows the fish as a paged grid (9 per page by default) and opens the focus scene when a caught fish is tapped.
public class CollectionUI : MonoBehaviour
{
    [Header("Grid (the right-hand page of the book)")]
    [Tooltip("An object with a Grid Layout Group (3 columns) that the slots are created under.")]
    [SerializeField] private Transform gridParent;
    [Tooltip("A prefab with the CollectionEntry script on its root.")]
    [SerializeField] private CollectionEntry entryPrefab;
    [SerializeField] private int slotsPerPage = 9;

    [Header("Paging")]
    [SerializeField] private Button backButton;
    [SerializeField] private Button nextButton;
    [Tooltip("Optional, shows e.g. 1 / 2")]
    [SerializeField] private TMP_Text pageText;

    [Header("Focus page")]
    [Tooltip("Exact name of the focus scene (must be in Build Settings). Leave empty to use the detail panel below instead.")]
    [SerializeField] private string focusSceneName = "Focus";
    [SerializeField] private FishDetailPanel detailPanel;
    [Tooltip("Close the focus panel whenever the Collection page is opened. Only used when there is no focus scene.")]
    [SerializeField] private bool hideDetailOnOpen = true;

    [Header("Messages")]
    [SerializeField] private TMP_Text statusText;

    private List<FishSpecies> species = new List<FishSpecies>();
    private Dictionary<string, SpeciesRecord> records = new Dictionary<string, SpeciesRecord>();
    private List<FishInstance> myFish = new List<FishInstance>();
    private int page;
    private bool isRefreshing;

    private int PageCount => Mathf.Max(1, Mathf.CeilToInt(species.Count / (float)Mathf.Max(1, slotsPerPage)));

    private void Awake()
    {
        if (backButton != null) backButton.onClick.AddListener(() => ChangePage(-1));
        if (nextButton != null) nextButton.onClick.AddListener(() => ChangePage(1));
    }

    private async void OnEnable()
    {
        if (hideDetailOnOpen && detailPanel != null) detailPanel.Hide();
        await Refresh();
    }

    public async Task Refresh()
    {
        if (isRefreshing) return;

        if (FirebaseManager.Instance == null)
        {
            Debug.LogWarning("[CollectionUI] FirebaseManager.Instance is null. Start the game from the Login scene.");
            SetStatus("Setup error: start the game from the Login scene.");
            return;
        }

        isRefreshing = true;
        SetStatus("Loading...");

        try
        {
            await FirebaseManager.Instance.EnsureReady();
            if (!FirebaseManager.Instance.IsLoggedIn)
            {
                Debug.LogWarning("[CollectionUI] Nobody is logged in.");
                SetStatus("Please log in to see your collection.");
                return;
            }

            species = (await FirebaseManager.Instance.GetAllSpecies())
                .OrderBy(x => x.baitCost).ThenBy(x => x.name).ToList();
            records = await FirebaseManager.Instance.GetRecords();
            myFish = await FirebaseManager.Instance.GetMyFish();
            FillMissingRecords();
            Debug.Log($"[CollectionUI] Loaded {species.Count} species, {records.Count} records, {myFish.Count} fish.");

            page = Mathf.Clamp(page, 0, PageCount - 1);
            ShowPage();
            SetStatus("");
        }
        catch (Exception e)
        {
            Debug.LogWarning(e);
            SetStatus("Couldn't load your collection. Check your connection.");
        }
        finally
        {
            isRefreshing = false;
        }
    }

    // Fish caught before records existed still count: build their record from the fish list (display only).
    private void FillMissingRecords()
    {
        foreach (var group in myFish.GroupBy(f => f.speciesId))
        {
            if (records.ContainsKey(group.Key)) continue;

            var heaviest = group.OrderByDescending(f => f.weightKg).First();
            records[group.Key] = new SpeciesRecord
            {
                speciesId = group.Key,
                maxWeightKg = heaviest.weightKg,
                colorId = heaviest.colorId,
                skinId = heaviest.skinId,
                caughtAt = heaviest.caughtAt,
                timesCaught = group.Count()
            };
        }
    }

    private void ChangePage(int delta)
    {
        page = Mathf.Clamp(page + delta, 0, PageCount - 1);
        ShowPage();
        SetStatus("");
    }

    private void ShowPage()
    {
        if (gridParent == null || entryPrefab == null)
        {
            Debug.LogError("[CollectionUI] Grid Parent or Entry Prefab is not assigned.");
            SetStatus("Setup error: assign Grid Parent and Entry Prefab.");
            return;
        }

        // Deactivate first so the layout updates straight away; Destroy only happens at the end of the frame.
        foreach (Transform child in gridParent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        int start = page * slotsPerPage;
        int end = Mathf.Min(start + slotsPerPage, species.Count);

        for (int i = start; i < end; i++)
        {
            var s = species[i];
            records.TryGetValue(s.id, out SpeciesRecord record);   // null if never caught
            var entry = Instantiate(entryPrefab, gridParent);
            entry.Set(s, record, OnEntryClicked);
        }

        // Pad the page with empty slots so the last page still fills the 3 x 3 grid.
        int slotEnd = start + slotsPerPage;
        for (int i = end; i < slotEnd; i++)
        {
            var entry = Instantiate(entryPrefab, gridParent);
            entry.SetEmpty();
        }

        if (backButton != null) backButton.interactable = page > 0;
        if (nextButton != null) nextButton.interactable = page < PageCount - 1;
        if (pageText != null) pageText.text = $"{page + 1} / {PageCount}";

        Debug.Log($"[CollectionUI] Showing page {page + 1}/{PageCount} with {end - start} fish and {slotEnd - end} empty slots.");
    }

    private void OnEntryClicked(FishSpecies s, SpeciesRecord record)
    {
        if (s == null) return;
        Debug.Log($"[CollectionUI] Tapped {s.id}");

        if (s.comingSoon)
        {
            SetStatus("Coming soon - this fish isn't in the water yet.");
            return;
        }

        bool caught = record != null && record.timesCaught > 0;
        if (!caught)
        {
            SetStatus("Catch this fish to unlock its details.");
            return;
        }

        SetStatus("");

        // Separate focus scene: remember which fish was tapped, then switch scene.
        if (!string.IsNullOrEmpty(focusSceneName))
        {
            FishFocusRequest.SpeciesId = s.id;
            SceneManager.LoadScene(focusSceneName);
            return;
        }

        // Fallback: show the panel inside this scene.
        if (detailPanel != null)
            detailPanel.Show(s, record, myFish.Where(f => f.speciesId == s.id).ToList());
    }

    private void SetStatus(string text)
    {
        if (statusText != null) statusText.text = text;
    }
}
