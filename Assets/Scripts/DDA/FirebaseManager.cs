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

    // ---------- Gameplay actions ----------

    public async Task<(bool ok, string message, FishInstance fish)> CatchFish(string speciesId)
    {
        try
        {
            var species = await GetSpecies(speciesId);
            if (species == null) return (false, "That fish doesn't exist.", null);

            var wallet = await GetWallet();
            if (wallet.baits < species.baitCost)
                return (false, $"Not enough baits. Need {species.baitCost}, you have {wallet.baits}.", null);

            float weight = UnityEngine.Random.Range(species.weightMinKg, species.weightMaxKg);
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

            return (true, $"You caught a {fish.colorId} {fish.skinId} {species.name} ({fish.weightKg} kg)!", fish);
        }
        catch (Exception e)
        {
            return (false, FriendlyDbError(e), null);
        }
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
}
