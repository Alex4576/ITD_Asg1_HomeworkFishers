using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Loads fish pictures from Assets/Resources/FishIcons/.
//   <speciesId>          picture shown once the fish is caught   (e.g. whale.png)
//   <speciesId>_locked   optional picture shown before it's caught (e.g. whale_locked.png)
// If there is no _locked picture, the normal picture is shown darkened instead.
public static class FishIcons
{
    public static Sprite Get(string speciesId, bool found, out bool usedLockedArt)
    {
        usedLockedArt = false;
        if (!found)
        {
            var locked = Resources.Load<Sprite>("FishIcons/" + speciesId + "_locked");
            if (locked != null)
            {
                usedLockedArt = true;
                return locked;
            }
        }
        return Resources.Load<Sprite>("FishIcons/" + speciesId);
    }
}

// Put this on the root of ONE grid slot prefab (picture + name label).
// The root needs an Image (it can be fully transparent) so taps register.
[RequireComponent(typeof(Button))]
public class CollectionEntry : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private string notFoundLabel = "Not Found";
    [Tooltip("Shown for species marked comingSoon in the database.")]
    [SerializeField] private string comingSoonLabel = "Coming Soon";
    [Tooltip("Applied to the picture of fish you haven't caught, only if there is no _locked picture.")]
    [SerializeField] private Color notFoundTint = new Color(0.12f, 0.12f, 0.12f, 1f);

    private FishSpecies species;
    private SpeciesRecord record;
    private Action<FishSpecies, SpeciesRecord> onClicked;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(() => onClicked?.Invoke(species, record));
    }

    public void Set(FishSpecies fishSpecies, SpeciesRecord fishRecord, Action<FishSpecies, SpeciesRecord> clicked)
    {
        species = fishSpecies;
        record = fishRecord;
        onClicked = clicked;

        bool caught = record != null && record.timesCaught > 0;

        if (nameText != null)
        {
            if (species.comingSoon) nameText.text = comingSoonLabel;
            else nameText.text = caught ? species.name : notFoundLabel;
        }

        if (icon != null)
        {
            icon.enabled = true;
            var sprite = FishIcons.Get(species.id, caught, out bool usedLockedArt);
            if (sprite != null) icon.sprite = sprite;
            icon.color = (caught || usedLockedArt) ? Color.white : notFoundTint;
        }
    }

    // Used to pad a page up to slotsPerPage so the grid always shows a tidy 3 x 3.
    public void SetEmpty()
    {
        species = null;
        record = null;
        onClicked = null;

        if (nameText != null) nameText.text = "";
        if (icon != null) icon.enabled = false;

        var button = GetComponent<Button>();
        if (button != null) button.interactable = false;
    }
}