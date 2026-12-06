using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Remembers which fish is being fished for while the AR scene loads.
public static class FishingSession
{
    public static string SpeciesId;
}

// The link between the fishing pages and Firebase. Put this on ONE empty GameObject ("FishingFlow").
// Your buttons / minigame just call its public methods:
//   Prepare()      when the "Are you sure?" page opens   -> fills in the cost text
//   ConfirmYes()   YES button                           -> checks you have enough baits
//   MinigameWon()  when the taps are finished in time   -> saves the catch, shows the result page
//   MinigameLost() when the timer runs out              -> fish escapes (nothing is saved or spent)
// Baits are only spent when the catch is saved (on a win).
public class FishingFlow : MonoBehaviour
{
    [Header("Which fish")]
    [Tooltip("Species id from the database. Use 'whale' for testing; the AR card script can call SetSpecies later.")]
    [SerializeField] private string speciesId = "whale";

    [Header("Confirm page")]
    [Tooltip("The 'Cost to catch...' text. {name} and {cost} are filled in.")]
    [SerializeField] private TMP_Text costText;
    [SerializeField] private string costFormat = "COST TO CATCH A {name} IS {cost} BAIT";
    [Tooltip("Optional: shows 'Not enough baits' and other messages.")]
    [SerializeField] private TMP_Text messageText;

    [Header("Result page")]
    [Tooltip("A FishDetailPanel on the result page root (same setup as the Focus page).")]
    [SerializeField] private FishDetailPanel resultPanel;
    [Tooltip("The 'YOU HAVE CAUGHT A WHALE SHARK!' text (optional).")]
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private string resultTitleFormat = "YOU HAVE CAUGHT A {name}!";
    [Tooltip("Optional: shows the weight of THIS catch, e.g. '12.40 kg - New personal best!'")]
    [SerializeField] private TMP_Text thisCatchText;

    [Header("What happens next (hook these up in the Inspector)")]
    [Tooltip("YES pressed and the player has enough baits: start the AR / minigame here.")]
    public UnityEvent onConfirmed;
    public UnityEvent onNotEnoughBaits;
    [Tooltip("Catch saved: open the result page here (the panel also turns itself on).")]
    public UnityEvent onCaught;
    public UnityEvent onEscaped;

    private FishSpecies species;
    private bool busy;

    // Call this from the AR card script once it knows which fish was scanned.
    public void SetSpecies(string id)
    {
        speciesId = id;
        species = null;
        FishingSession.SpeciesId = id;
    }

    // In the AR scene, pick up the fish that was chosen in the Home scene.
    private void Awake()
    {
        if (!string.IsNullOrEmpty(FishingSession.SpeciesId))
            speciesId = FishingSession.SpeciesId;
    }

    // Called by TapGame: the fishing rod is spawned at runtime, so its result page
    // can't be dragged into this slot in the Inspector.
    public void SetResultPanel(FishDetailPanel panel)
    {
        resultPanel = panel;
    }

    public async void Prepare()
    {
        if (!await LoadSpecies()) return;
        Say("");
        if (costText != null)
            costText.text = costFormat.Replace("{name}", species.name.ToUpper())
                                      .Replace("{cost}", species.baitCost.ToString());
    }

    public async void ConfirmYes()
    {
        if (busy) return;
        busy = true;
        try
        {
            if (!await LoadSpecies()) return;

            if (species.comingSoon)
            {
                Say("This fish isn't in the water yet. Coming soon!");
                onEscaped.Invoke();
                return;
            }

            var wallet = await FirebaseManager.Instance.GetWallet();
            if (wallet.baits < species.baitCost)
            {
                Say($"Not enough baits. Need {species.baitCost}, you have {wallet.baits}.");
                onNotEnoughBaits.Invoke();
                return;
            }

            Say("");
            FishingSession.SpeciesId = speciesId;   // so the AR scene knows which fish
            onConfirmed.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogWarning(e);
            Say("Couldn't reach the database. Check your connection.");
        }
        finally { busy = false; }
    }

    public async void MinigameWon()
    {
        Debug.Log($"[FishingFlow] MinigameWon called (fish: {speciesId}, busy: {busy}).");
        if (busy) return;
        busy = true;
        try
        {
            if (!await LoadSpecies()) return;

            var (ok, message, fish) = await FirebaseManager.Instance.CatchFish(speciesId);
            Debug.Log("[FishingFlow] " + message);
            if (!ok)
            {
                Say(message);
                onEscaped.Invoke();
                return;
            }

            var records = await FirebaseManager.Instance.GetRecords();
            var owned = (await FirebaseManager.Instance.GetMyFish())
                .Where(f => f.speciesId == speciesId).ToList();
            records.TryGetValue(speciesId, out SpeciesRecord record);
            if (record == null)
            {
                record = new SpeciesRecord
                {
                    speciesId = speciesId, maxWeightKg = fish.weightKg, colorId = fish.colorId,
                    skinId = fish.skinId, caughtAt = fish.caughtAt, timesCaught = owned.Count
                };
            }

            if (resultTitleText != null)
                resultTitleText.text = resultTitleFormat.Replace("{name}", species.name.ToUpper());
            if (thisCatchText != null)
            {
                bool newBest = message.Contains("New personal best");
                thisCatchText.text = $"{fish.weightKg:0.00} kg" + (newBest ? " - New personal best!" : "");
            }
            if (resultPanel != null) resultPanel.Show(species, record, owned);
            else Debug.LogWarning("[FishingFlow] No Fish Detail Panel was found for the result page, so its values can't be filled in.");

            onCaught.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogWarning(e);
            Say("Couldn't save your catch. Check your connection.");
        }
        finally { busy = false; }
    }

    // Right-click the "Fishing Flow (Script)" title in the Inspector while the game is running
    // and choose this to test the database save without playing the minigame.
    [ContextMenu("TEST: pretend the minigame was won")]
    private void TestWin()
    {
        MinigameWon();
    }

    public void MinigameLost()
    {
        onEscaped.Invoke();
    }

    // ---------- helpers ----------

    private async System.Threading.Tasks.Task<bool> LoadSpecies()
    {
        if (FirebaseManager.Instance == null)
        {
            Debug.LogWarning("[FishingFlow] FirebaseManager.Instance is null. Start the game from the Login scene.");
            Say("Setup error: start the game from the Login scene.");
            return false;
        }

        await FirebaseManager.Instance.EnsureReady();
        if (!FirebaseManager.Instance.IsLoggedIn)
        {
            Say("Please log in again.");
            return false;
        }

        if (species != null && species.id == speciesId) return true;

        species = await FirebaseManager.Instance.GetSpecies(speciesId);
        if (species == null)
        {
            Debug.LogWarning($"[FishingFlow] Species '{speciesId}' not found in the catalog.");
            Say("That fish doesn't exist.");
            return false;
        }
        return true;
    }

    private void Say(string text)
    {
        // Always log, so failures are visible even when no message label is assigned.
        if (!string.IsNullOrEmpty(text)) Debug.Log("[FishingFlow] " + text);
        if (messageText != null) messageText.text = text;
    }
}