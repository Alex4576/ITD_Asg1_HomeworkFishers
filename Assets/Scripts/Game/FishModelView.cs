using UnityEngine;

// Put this on the ROOT of each fish prefab (Clownfish, Goldfish, ...).
// After you spawn the prefab, call Apply(species, fish) and the model is scaled by weight.
public class FishModelView : MonoBehaviour
{
    [Header("Size range (a multiplier on the prefab's own scale)")]
    [Tooltip("Scale of the lightest possible fish of this species.")]
    [SerializeField] private float smallestScale = 0.6f;
    [Tooltip("Scale of the heaviest possible fish of this species.")]
    [SerializeField] private float largestScale = 1.5f;

    private Vector3 baseScale;
    private bool baseScaleCaptured;

    private void Awake()
    {
        CaptureBaseScale();
    }

    private void CaptureBaseScale()
    {
        if (baseScaleCaptured) return;
        baseScale = transform.localScale;   // whatever scale you authored the prefab at
        baseScaleCaptured = true;
    }

    public void Apply(FishSpecies species, FishInstance fish)
    {
        CaptureBaseScale();
        float factor = FishSize.WeightToScale(species, fish.weightKg, smallestScale, largestScale);
        transform.localScale = baseScale * factor;
    }
}
