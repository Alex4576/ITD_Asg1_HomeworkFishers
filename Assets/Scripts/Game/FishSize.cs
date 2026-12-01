using UnityEngine;

// Helpers for rolling a fish's weight and turning that weight into a model scale.
public static class FishSize
{
    // 1 = every weight between min and max is equally likely.
    // Higher = small fish are more common and big fish are rarer. 2 is a good start.
    private const float RarityCurve = 2f;

    // Picks a random weight between the species' min and max, biased towards small fish.
    public static float RollWeight(FishSpecies species)
    {
        float t = Mathf.Pow(Random.value, RarityCurve);
        float weight = Mathf.Lerp(species.weightMinKg, species.weightMaxKg, t);
        return Mathf.Round(weight * 100f) / 100f;   // 2 decimal places
    }

    // 0 = lightest possible fish of the species, 1 = heaviest possible.
    public static float WeightToFraction(FishSpecies species, float weightKg)
    {
        return Mathf.InverseLerp(species.weightMinKg, species.weightMaxKg, weightKg);
    }

    // Converts a weight to a scale multiplier between smallestScale and largestScale.
    public static float WeightToScale(FishSpecies species, float weightKg, float smallestScale, float largestScale)
    {
        return Mathf.Lerp(smallestScale, largestScale, WeightToFraction(species, weightKg));
    }
}
