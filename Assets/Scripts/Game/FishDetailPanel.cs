using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The focus page for one fish. Put this on the page object.
// Every field is optional: leave a slot empty and that stat is simply not shown.
public class FishDetailPanel : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private Image icon;                  // the fish picture
    [SerializeField] private TMP_Text nameText;           // "Whale"
    [SerializeField] private TMP_Text rarityText;         // "Legendary"
    [SerializeField] private TMP_Text descriptionText;    // short blurb

    [Header("Your stats")]
    [SerializeField] private TMP_Text largestText;        // "21.00 kg"
    [SerializeField] private TMP_Text largestDetailText;  // "Gold Sunset"
    [SerializeField] private Slider sizeBar;
    [SerializeField] private TMP_Text rangeText;          // "0.40 - 2.50 kg"
    [SerializeField] private TMP_Text timesCaughtText;    // "Caught x3"
    [SerializeField] private TMP_Text colorsFoundText;    // "2 / 3"
    [SerializeField] private TMP_Text skinsFoundText;     // "1 / 2"
    [SerializeField] private TMP_Text baitCostText;       // "1"

    [Header("Label prefixes (typed in front of the value)")]
    [SerializeField] private string rarityPrefix = "";
    [SerializeField] private string weightPrefix = "";
    [SerializeField] private string rangePrefix = "";
    [SerializeField] private string timesCaughtPrefix = "";
    [SerializeField] private string colorsFoundPrefix = "";
    [SerializeField] private string skinsFoundPrefix = "";
    [SerializeField] private string baitCostPrefix = "";

    [Header("Buttons (optional)")]
    [SerializeField] private Button closeButton;

    private void Awake()
    {
        if (closeButton != null) closeButton.onClick.AddListener(Hide);
    }

    public void Show(FishSpecies species, SpeciesRecord record, List<FishInstance> ownedOfSpecies)
    {
        gameObject.SetActive(true);

        SetText(nameText, species.name);
        SetText(rarityText, rarityPrefix + Pretty(species.rarity));
        SetText(descriptionText, species.description);

        SetText(largestText, weightPrefix + $"{record.maxWeightKg:0.00} kg");
        SetText(largestDetailText, $"{Pretty(record.colorId)} {Pretty(record.skinId)}");
        SetText(rangeText, rangePrefix + $"{species.weightMinKg:0.00} - {species.weightMaxKg:0.00} kg");
        SetText(timesCaughtText, timesCaughtPrefix + $"x{record.timesCaught}");
        SetText(baitCostText, baitCostPrefix + $"{species.baitCost}");

        var colors = new HashSet<string>(ownedOfSpecies.Select(f => f.colorId)) { record.colorId };
        var skins = new HashSet<string>(ownedOfSpecies.Select(f => f.skinId)) { record.skinId };
        colors.IntersectWith(species.colorIds);
        skins.IntersectWith(species.skinIds);
        SetText(colorsFoundText, colorsFoundPrefix + $"{colors.Count} / {species.colorIds.Count}");
        SetText(skinsFoundText, skinsFoundPrefix + $"{skins.Count} / {species.skinIds.Count}");

        if (sizeBar != null)
        {
            sizeBar.interactable = false;
            sizeBar.minValue = 0f;
            sizeBar.maxValue = 1f;
            sizeBar.value = Mathf.InverseLerp(species.weightMinKg, species.weightMaxKg, record.maxWeightKg);
        }

        if (icon != null)
        {
            var sprite = FishIcons.Get(species.id, true, out _);
            icon.sprite = sprite != null ? sprite : icon.sprite;
            icon.color = Color.white;
            icon.enabled = sprite != null;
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