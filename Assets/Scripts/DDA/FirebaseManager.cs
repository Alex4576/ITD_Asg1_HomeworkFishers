using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using UnityEngine;

// Single entry point for Firebase Auth + Realtime Database.
// Put this on one GameObject in your first scene. It survives scene loads.
public class FirebaseManager : MonoBehaviour
{
    public static FirebaseManager Instance { get; private set; }

    [Header("Copy this from the Realtime Database page in the Firebase console")]
    [SerializeField] private string databaseUrl =
        "https://itd-exd-asg-1-default-rtdb.asia-southeast1.firebasedatabase.app";

    private const int WelcomeBaits = 10;

    private FirebaseAuth auth;
    private DatabaseReference root;

    public bool IsReady { get; private set; }
    public bool IsLoggedIn => auth != null && auth.CurrentUser != null;
    public string Uid => IsLoggedIn ? auth.CurrentUser.UserId : null;

    // Fired after baits change so UI can refresh.
    public event Action OnWalletChanged;

    private async void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        var status = await FirebaseApp.CheckAndFixDependenciesAsync();
        if (status != DependencyStatus.Available)
        {
            Debug.LogError("Firebase dependencies not available: " + status);
            return;
        }

        auth = FirebaseAuth.DefaultInstance;
        root = FirebaseDatabase.GetInstance(FirebaseApp.DefaultInstance, databaseUrl).RootReference;
        IsReady = true;
        Debug.Log("Firebase ready.");
    }

    public async Task EnsureReady()
    {
        while (!IsReady) await Task.Yield();
    }

    // ---------- Helpers ----------

    private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private DatabaseReference UserRef(string subPath)
    {
        if (!IsLoggedIn) throw new InvalidOperationException("Not logged in.");
        return root.Child("users").Child(Uid).Child(subPath);
    }

    private static string FriendlyAuthError(Exception e)
    {
        if (e.GetBaseException() is FirebaseException fe)
        {
            switch ((AuthError)fe.ErrorCode)
            {
                case AuthError.EmailAlreadyInUse: return "That email is already registered. Try logging in.";
                case AuthError.WeakPassword: return "Password is too weak. Use at least 6 characters.";
                case AuthError.InvalidEmail: return "That email address doesn't look right.";
                case AuthError.MissingEmail: return "Please enter your email.";
                case AuthError.MissingPassword: return "Please enter your password.";
                case AuthError.WrongPassword:
                case AuthError.UserNotFound: return "Email or password is incorrect.";
                case AuthError.TooManyRequests: return "Too many attempts. Please wait a moment and try again.";
                case AuthError.NetworkRequestFailed: return "No internet connection. Check your Wi-Fi or data.";
            }
        }
        Debug.LogWarning(e);
        return "Something went wrong. Please try again.";
    }

    private static string FriendlyDbError(Exception e)
    {
        Debug.LogWarning(e);
        return "Couldn't reach the database. Check your connection and try again.";
    }

    private async Task LogTransaction(string type, string reason, int amount)
    {
        var tx = new BaitTransaction { type = type, reason = reason, amount = amount, at = NowMs() };
        await UserRef("transactions").Push().SetRawJsonValueAsync(JsonUtility.ToJson(tx));
    }

    // Adds (or subtracts) a number at a database path using a transaction,
    // so two quick writes can't overwrite each other.
    private Task IncrementAsync(DatabaseReference target, long delta)
    {
        return target.RunTransaction(data =>
        {
            long current = data.Value == null ? 0 : Convert.ToInt64(data.Value);
            data.Value = current + delta;
            return TransactionResult.Success(data);
        });
    }

    private async Task AddBaits(int amount, string reason)
    {
        await IncrementAsync(UserRef("wallet/baits"), amount);
        await IncrementAsync(UserRef("wallet/totalEarned"), amount);
        await LogTransaction("earn", reason, amount);
        OnWalletChanged?.Invoke();
    }

    private async Task SpendBaits(int amount, string reason)
    {
        await IncrementAsync(UserRef("wallet/baits"), -amount);
        await IncrementAsync(UserRef("wallet/totalSpent"), amount);
        await LogTransaction("spend", reason, amount);
        OnWalletChanged?.Invoke();
    }

    // ---------- Auth ----------

    public async Task<(bool ok, string message)> Register(string displayName, string email, string password)
    {
        await EnsureReady();
        try
        {
            await auth.CreateUserWithEmailAndPasswordAsync(email, password);
        }
        catch (Exception e)
        {
            return (false, FriendlyAuthError(e));
        }

        try
        {
            long now = NowMs();
            var profile = new ProfileData { displayName = displayName, email = email, createdAt = now, lastLoginAt = now };
            await UserRef("profile").SetRawJsonValueAsync(JsonUtility.ToJson(profile));

            var wallet = new WalletData { baits = WelcomeBaits, totalEarned = WelcomeBaits, totalSpent = 0 };
            await UserRef("wallet").SetRawJsonValueAsync(JsonUtility.ToJson(wallet));

            await UserRef("aquarium/tier").SetValueAsync(1);
            await LogTransaction("earn", "welcome_bonus", WelcomeBaits);
            OnWalletChanged?.Invoke();
            return (true, "Account created! You got " + WelcomeBaits + " welcome baits.");
        }
        catch (Exception e)
        {
            return (false, FriendlyDbError(e));
        }
    }

    public async Task<(bool ok, string message)> Login(string email, string password)
    {
        await EnsureReady();
        try
        {
            await auth.SignInWithEmailAndPasswordAsync(email, password);
        }
        catch (Exception e)
        {
            return (false, FriendlyAuthError(e));
        }

        try { await UserRef("profile/lastLoginAt").SetValueAsync(NowMs()); }
        catch (Exception e) { Debug.LogWarning(e); } // not fatal, the player is still logged in

        return (true, "Welcome back!");
    }

    public void Logout()
    {
        if (auth != null) auth.SignOut();
    }

    public async Task<(bool ok, string message)> ResetPassword(string email)
    {
        await EnsureReady();
        try
        {
            await auth.SendPasswordResetEmailAsync(email);
            return (true, "Reset link sent. Check your inbox (and spam folder).");
        }
        catch (Exception e)
        {
            return (false, FriendlyAuthError(e));
        }
    }

    public async Task<ProfileData> GetMyProfile()
    {
        var snap = await UserRef("profile").GetValueAsync();
        return snap.Exists ? JsonUtility.FromJson<ProfileData>(snap.GetRawJsonValue()) : null;
    }

    // ---------- Reading data ----------

    public async Task<WalletData> GetWallet()
    {
        var snap = await UserRef("wallet").GetValueAsync();
        return snap.Exists ? JsonUtility.FromJson<WalletData>(snap.GetRawJsonValue()) : new WalletData();
    }

    public async Task<FishSpecies> GetSpecies(string speciesId)
    {
        await EnsureReady();
        var snap = await root.Child("catalog").Child("fishSpecies").Child(speciesId).GetValueAsync();
        if (!snap.Exists) return null;
        var species = JsonUtility.FromJson<FishSpecies>(snap.GetRawJsonValue());
        species.id = snap.Key;
        return species;
    }

    public async Task<List<FishSpecies>> GetAllSpecies()
    {
        await EnsureReady();
        var snap = await root.Child("catalog").Child("fishSpecies").GetValueAsync();
        var list = new List<FishSpecies>();
        foreach (var child in snap.Children)
        {
            var s = JsonUtility.FromJson<FishSpecies>(child.GetRawJsonValue());
            s.id = child.Key;
            list.Add(s);
        }
        return list;
    }

    public async Task<List<FishInstance>> GetMyFish()
    {
        var snap = await UserRef("fish").GetValueAsync();
        var list = new List<FishInstance>();
        foreach (var child in snap.Children)
        {
            var f = JsonUtility.FromJson<FishInstance>(child.GetRawJsonValue());
            f.key = child.Key;
            list.Add(f);
        }
        return list;
    }

    // Used later by AR image tracking: tracked image name -> species id (or null).
    public async Task<string> GetSpeciesIdForCard(string imageTargetName)
    {
        await EnsureReady();
        var snap = await root.Child("cards").GetValueAsync();
        foreach (var card in snap.Children)
        {
            if (card.Child("imageTargetName").Value?.ToString() == imageTargetName)
                return card.Child("speciesId").Value?.ToString();
        }
        return null;
    }

    // ---------- Personal-best records ----------

    // Saves the fish as the species' record if it's the heaviest so far, and counts the catch.
    // Returns true if this fish is a new personal best.
    private async Task<bool> UpdateRecord(FishInstance fish)
    {
        bool isNewBest = false;

        await UserRef("records/" + fish.speciesId).RunTransaction(data =>
        {
            isNewBest = false;   // a transaction can run more than once, so reset every time

            var rec = data.Value as Dictionary<string, object> ?? new Dictionary<string, object>();
            double oldMax = rec.ContainsKey("maxWeightKg") ? Convert.ToDouble(rec["maxWeightKg"]) : 0.0;
            long count = rec.ContainsKey("timesCaught") ? Convert.ToInt64(rec["timesCaught"]) : 0L;

            rec["timesCaught"] = count + 1;

            if (fish.weightKg > oldMax)
            {
                rec["maxWeightKg"] = Math.Round((double)fish.weightKg, 2);
                rec["colorId"] = fish.colorId;
                rec["skinId"] = fish.skinId;
                rec["caughtAt"] = fish.caughtAt;
                isNewBest = true;
            }

            data.Value = rec;
            return TransactionResult.Success(data);
        });

        return isNewBest;
    }

    public async Task<Dictionary<string, SpeciesRecord>> GetRecords()
    {
        var snap = await UserRef("records").GetValueAsync();
        var records = new Dictionary<string, SpeciesRecord>();
        foreach (var child in snap.Children)
        {
            var rec = JsonUtility.FromJson<SpeciesRecord>(child.GetRawJsonValue());
            rec.speciesId = child.Key;
            records[child.Key] = rec;
        }
        return records;
    }

    // ---------- Gameplay actions ----------

    public async Task<(bool ok, string message, FishInstance fish)> CatchFish(string speciesId)
    {
        try
        {
            var species = await GetSpecies(speciesId);
            if (species == null) return (false, "That fish doesn't exist.", null);

            // Not released yet: block the catch even if an AR card points at this species.
            if (species.comingSoon)
                return (false, "This fish isn't in the water yet. Coming soon!", null);

            var wallet = await GetWallet();
            if (wallet.baits < species.baitCost)
                return (false, $"Not enough baits. Need {species.baitCost}, you have {wallet.baits}.", null);

            float weight = FishSize.RollWeight(species);   // biased so big fish are rarer
            var fish = new FishInstance
            {
                speciesId = species.id,
                colorId = species.colorIds[UnityEngine.Random.Range(0, species.colorIds.Count)],
                skinId = species.skinIds[UnityEngine.Random.Range(0, species.skinIds.Count)],
                weightKg = Mathf.Round(weight * 100f) / 100f,
                nickname = species.name,
                caughtAt = NowMs(),
                isFavourite = false
            };

            var fishRef = UserRef("fish").Push();
            await fishRef.SetRawJsonValueAsync(JsonUtility.ToJson(fish));
            fish.key = fishRef.Key;

            await SpendBaits(species.baitCost, "catch_fish");
            await IncrementAsync(UserRef("stats/fishCaught"), 1);
            bool isNewBest = await UpdateRecord(fish);
            if (isNewBest) await SyncMyPublicData(true);

            string message = $"You caught a {fish.colorId} {fish.skinId} {species.name} ({fish.weightKg} kg)!";
            if (isNewBest) message += " New personal best!";
            return (true, message, fish);
        }
        catch (Exception e)
        {
            return (false, FriendlyDbError(e), null);
        }
    }

    // Spends baits if the player has enough. notEnough = true means they can't afford it.
    public async Task<(bool ok, bool notEnough, string message)> TrySpendBaits(int amount, string reason)
    {
        try
        {
            await EnsureReady();
            if (!IsLoggedIn) return (false, false, "Please log in first.");

            var wallet = await GetWallet();
            if (wallet.baits < amount)
                return (false, true, $"Not enough baits. Need {amount}, you have {wallet.baits}.");

            await SpendBaits(amount, reason);
            return (true, false, $"Purchased! -{amount} bait{(amount == 1 ? "" : "s")}.");
        }
        catch (Exception e) { return (false, false, FriendlyDbError(e)); }
    }

    // Changes the logged-in player's password after checking their name and current password.
    public async Task<(bool ok, string message)> ChangePassword(string name, string currentPassword, string newPassword)
    {
        await EnsureReady();
        if (!IsLoggedIn) return (false, "Please log in first.");

        // 1. The name must match the one on this account.
        try
        {
            var profile = await GetMyProfile();
            if (profile == null || !string.Equals(profile.displayName?.Trim(), name?.Trim(), StringComparison.OrdinalIgnoreCase))
                return (false, "That name doesn't match this account.");
        }
        catch (Exception e) { return (false, FriendlyDbError(e)); }

        // 2. The current password must be right (Firebase checks it).
        var user = auth.CurrentUser;
        try
        {
            var credential = EmailAuthProvider.GetCredential(user.Email, currentPassword);
            await user.ReauthenticateAsync(credential);
        }
        catch (Exception e)
        {
            if (e.GetBaseException() is FirebaseException fe)
            {
                var code = (AuthError)fe.ErrorCode;
                if (code == AuthError.TooManyRequests || code == AuthError.NetworkRequestFailed)
                    return (false, FriendlyAuthError(e));
            }
            Debug.LogWarning(e);
            return (false, "Your current password is incorrect.");
        }

        // 3. Set the new password.
        try
        {
            await user.UpdatePasswordAsync(newPassword);
            return (true, "Password updated!");
        }
        catch (Exception e) { return (false, FriendlyAuthError(e)); }
    }

    // Works from the login screen (not logged in) or when already logged in.
    public async Task<(bool ok, string message)> ChangePasswordWithEmail(string email, string name, string currentPassword, string newPassword)
    {
        await EnsureReady();
        bool wasLoggedIn = IsLoggedIn;

        if (!wasLoggedIn)
        {
            // Signing in also proves the current password is right.
            try { await auth.SignInWithEmailAndPasswordAsync(email, currentPassword); }
            catch (Exception e)
            {
                if (e.GetBaseException() is FirebaseException fe)
                {
                    var code = (AuthError)fe.ErrorCode;
                    if (code == AuthError.TooManyRequests || code == AuthError.NetworkRequestFailed || code == AuthError.InvalidEmail)
                        return (false, FriendlyAuthError(e));
                }
                Debug.LogWarning(e);
                return (false, "Email or current password is incorrect.");
            }
        }
        else if (!string.IsNullOrEmpty(email) &&
                !string.Equals(auth.CurrentUser.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            return (false, "That email doesn't match the account you're logged in to.");
        }

        var result = await ChangePassword(name, currentPassword, newPassword);

        if (!wasLoggedIn)
        {
            auth.SignOut();   // they came from the login screen, so they log in again with the new password
            if (result.ok) return (true, "Password updated! Please log in with your new password.");
        }
        return result;
    }

    // Reward = 1 bait per full hour early, capped by the assignment's maxBaits.
    public async Task<(bool ok, string message, int baits)> SubmitAssignment(string assignmentId)
    {
        try
        {
            await EnsureReady();
            var asg = await root.Child("assignments").Child(assignmentId).GetValueAsync();
            if (!asg.Exists) return (false, "That assignment doesn't exist.", 0);

            var existing = await UserRef("submissions/" + assignmentId).GetValueAsync();
            if (existing.Exists) return (false, "You've already submitted this assignment.", 0);

            long dueAt = Convert.ToInt64(asg.Child("dueAt").Value);
            int maxBaits = Convert.ToInt32(asg.Child("maxBaits").Value);
            long now = NowMs();

            double hoursEarly = (dueAt - now) / 3600000.0;
            int baits = Mathf.Min(maxBaits, Mathf.FloorToInt((float)hoursEarly));
            if (baits <= 0)
                return (false, "Submit at least 1 hour before the due date to earn baits.", 0);

            var sub = new SubmissionData
            {
                assignmentId = assignmentId,
                submittedAt = now,
                hoursEarly = (float)Math.Round(hoursEarly, 1),
                baitsAwarded = baits,
                status = "approved" // TODO: change to "pending" once the admin dashboard approves submissions
            };
            await UserRef("submissions/" + assignmentId).SetRawJsonValueAsync(JsonUtility.ToJson(sub));
            await AddBaits(baits, "early_submission");

            return (true, $"Submitted {sub.hoursEarly} hours early. You earned {baits} baits!", baits);
        }
        catch (Exception e)
        {
            return (false, FriendlyDbError(e), 0);
        }
    }
   // TEMPORARY: 1 bait per press so you can test fishing. Remove before submission.
public async Task<(bool ok, string message)> GrantTestBait()
{
    try
    {
        await EnsureReady();
        if (!IsLoggedIn) return (false, "Please log in first.");
        await AddBaits(1, "test_scan");
        return (true, "You earned 1 bait!");
    }
    catch (Exception e) { return (false, FriendlyDbError(e)); }
}

// Real version: each QR code works once per player.
    public async Task<(bool ok, string message)> ClaimQrCode(string code)
    {
        try
        {
            await EnsureReady();
            if (!IsLoggedIn) return (false, "Please log in first.");

            code = (code ?? "").Trim();
            if (code.Length == 0 || code.IndexOfAny(new[] { '.', '#', '$', '[', ']', '/' }) >= 0)
                return (false, "That QR code isn't valid.");

            var def = await root.Child("qrCodes").Child(code).GetValueAsync();
            if (!def.Exists) return (false, "That QR code isn't valid.");

            var claim = UserRef("claims/" + code);
            if ((await claim.GetValueAsync()).Exists)
                return (false, "You've already used this QR code.");

            int baits = Convert.ToInt32(def.Child("baits").Value);
            await claim.SetValueAsync(NowMs());
            await AddBaits(baits, "qr_code");
            return (true, $"You earned {baits} bait{(baits == 1 ? "" : "s")}!");
        }
        catch (Exception e) { return (false, FriendlyDbError(e)); }
    }
    private string _syncedUid;
    public async Task SyncMyPublicData(bool force = false)
    {
        if (!force && _syncedUid == Uid) return;
        _syncedUid = Uid;
        Debug.Log("[Sync] starting for " + Uid);
        try {
            var profile = await GetMyProfile();
            string name = profile?.displayName ?? "Player";
            Debug.Log("[Sync] 1 got name: " + name);

            await root.Child("players").Child(Uid).Child("displayName").SetValueAsync(name);
            Debug.Log("[Sync] 2 wrote players");

            var snap = await root.Child("users").Child(Uid).Child("records").GetValueAsync();
            Debug.Log("[Sync] 3 read records: " + snap.ChildrenCount);

            foreach (var rec in snap.Children) {
                if (!rec.HasChild("maxWeightKg")) continue;
                var entry = new Dictionary<string, object> {
                    {"displayName", name},
                    {"maxWeightKg", Convert.ToDouble(rec.Child("maxWeightKg").Value)},
                    {"colorId", rec.Child("colorId").Value ?? ""},
                    {"skinId", rec.Child("skinId").Value ?? ""},
                    {"caughtAt", rec.Child("caughtAt").Value ?? 0} };
                await root.Child("leaderboard").Child(rec.Key).Child(Uid).SetValueAsync(entry);
                Debug.Log("[Sync] 4 wrote leaderboard/" + rec.Key);
            }
            Debug.Log("[Sync] finished");
        } catch (Exception e) { Debug.LogError("[Sync] FAILED: " + e); }
    }

}