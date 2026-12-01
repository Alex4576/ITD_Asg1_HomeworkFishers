using System;
using System.Collections.Generic;

// Plain data classes that mirror the Firebase Realtime Database structure.
// JsonUtility needs public fields and [Serializable]; it cannot handle Dictionary,
// so collections (fish, submissions) are read child by child in FirebaseManager.

[Serializable]
public class ProfileData
{
    public string displayName;
    public string email;
    public long createdAt;
    public long lastLoginAt;
}

[Serializable]
public class WalletData
{
    public int baits;
    public int totalEarned;
    public int totalSpent;
}

[Serializable]
public class FishSpecies
{
    [NonSerialized] public string id;   // the database key, e.g. "clownfish"
    public string name;
    public string rarity;
    public int baitCost;
    public float weightMinKg;
    public float weightMaxKg;
    public List<string> colorIds;
    public List<string> skinIds;
    public string modelName;
    public string description;
    public bool comingSoon;             // true = visible in the collection but not catchable yet
}

[Serializable]
public class FishInstance
{
    [NonSerialized] public string key;  // the push ID, e.g. "-Nfish001"
    public string speciesId;
    public string colorId;
    public string skinId;
    public float weightKg;
    public string nickname;
    public long caughtAt;
    public bool isFavourite;
}

[Serializable]
public class SubmissionData
{
    public string assignmentId;
    public long submittedAt;
    public float hoursEarly;
    public int baitsAwarded;
    public string status;               // "pending" or "approved"
}

[Serializable]
public class BaitTransaction
{
    public string type;                 // "earn" or "spend"
    public string reason;               // e.g. "catch_fish", "early_submission"
    public int amount;
    public long at;
}

// The player's personal best for one species: users/{uid}/records/{speciesId}
[Serializable]
public class SpeciesRecord
{
    [NonSerialized] public string speciesId;   // the database key
    public float maxWeightKg;                  // heaviest one ever caught
    public string colorId;                     // colour of that fish
    public string skinId;                      // skin of that fish
    public long caughtAt;                      // when it was caught
    public int timesCaught;                    // how many of this species so far
}