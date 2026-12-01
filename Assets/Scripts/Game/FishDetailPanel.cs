using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The focus page for one fish. Put this on the panel's root object.
// Every field is optional: leave a slot empty and that stat is simply not shown.
// Use it as a full-screen overlay (hidden until a fish is tapped), or as the book's left page.
public class FishDetailPanel : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text rarityText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Your stats")]
    [SerializeField] private TMP_Text largestText;          // "1.20 kg"
    [SerializeField] private TMP_Text largestDetailText;    // "Gold Spotted"
    [SerializeField] private Slider sizeBar;                // how big your record is within the species' range
    [SerializeField] private TMP_Text rangeText;            // "Size range: 0.30 - 1.20 kg"
    [SerializeField] private TMP_Text timesCaughtText;      // "Caught x3"
    [SerializeField] private TMP_Text colorsFoundText;      // "Colours found: 2 / 3"
    [SerializeField] private TMP_Text skinsFoundText;       // "Skins found: 1 / 2"
    [SerializeField] private TMP_Text baitCostText;         // "Bait cost: 20"

    [Header("Buttons")]
    [SerializeField] private Button closeButton;

    private void Awake()
    {
        if (closeButton != null) closeButton.onClick.AddListener(Hide);
    }

    public void Show(FishSpecies species, SpeciesRecord record, List<FishInstance> ownedOfSpecies)
    {
        gameObject.SetActive(true);

        SetText(nameText, species.name);
        SetText(rarityText, Pretty(species.rarity));
        SetText(descriptionText, species.description);

        SetText(largestText, $"{record.maxWeightKg:0.00} kg");
        SetText(largestDetailText, $"{Pretty(record.colorId)} {Pretty(record.skinId)}");
        SetText(rangeText, $"Size range: {species.weightMinKg:0.00} - {species.weightMaxKg:0.00} kg");
        SetText(timesCaughtText, $"Caught x{record.timesCaught}");
        SetText(baitCostText, $"Bait cost: {species.baitCost}");

        // Variants found = distinct colours / skins you've owned (plus the record fish itself).
        var colors = new HashSet<string>(ownedOfSpecies.Select(f => f.colorId)) { record.colorId };
        var skins = new HashSet<string>(ownedOfSpecies.Select(f => f.skinId)) { record.skinId };
        colors.IntersectWith(species.colorIds);
        skins.IntersectWith(species.skinIds);
        SetText(colorsFoundText, $"Colours found: {colors.Count} / {species.colorIds.Count}");
        SetText(skinsFoundText, $"Skins found: {skins.Count} / {species.skinIds.Count}");

        if (sizeBar != null)
        {
            sizeBar.interactable = false;   // display only
            sizeBar.minValue = 0f;
            sizeBar.maxValue = 1f;
            sizeBar.value = FishSize.WeightToFraction(species, record.maxWeightKg);
        }

        if (icon != null)
        {
            var sprite = FishIcons.Get(species.id, true, out _);
            if (sprite != null) icon.sprite = sprite;
            icon.color = Color.white;
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private static void SetText(TMP_Text label, string value)
    {
        if (label != null) label.text = value;
    }

    private static string Pretty(string id)
    {
        return string.IsNullOrEmpty(id) ? "" : char.ToUpper(id[0]) + id.Substring(1);
    }
}
