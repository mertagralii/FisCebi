namespace ReceiptPocket.Services;

public static class AppState
{
    private const int CurrentSeedVersion = 2;
    private const string SeedVersionKey = "seed_version";
    private const string UserNameKey = "user_name";

    public static DateTime Month { get; set; } = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public static string UserName
    {
        get => Preferences.Default.Get(UserNameKey, "Mert");
        set => Preferences.Default.Set(UserNameKey, string.IsNullOrWhiteSpace(value) ? "Mert" : value.Trim());
    }

    public static Dictionary<DateTime, string> MonthComments { get; } = new();

    public static bool ShowHomeOnReturn { get; set; }

    public static void EnsureSeedData()
    {
        var storedVersion = Preferences.Default.Get(SeedVersionKey, 0);
        if (storedVersion == CurrentSeedVersion)
        {
            return;
        }

        if (storedVersion == 0)
        {
            Preferences.Default.Set(SeedVersionKey, CurrentSeedVersion);
            return;
        }

        ResetData();
    }

    public static void ResetData()
    {
        ReceiptStore.Instance.Reset();
        PhotoStore.DeleteAll();
        SplitStore.Instance.Reset();
        MonthComments.Clear();
        Preferences.Default.Set(SeedVersionKey, CurrentSeedVersion);
    }

    public static IReadOnlyList<DateTime> AvailableMonths()
    {
        var current = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        return ReceiptStore.Instance.All
            .Select(r => new DateTime(r.Date.Year, r.Date.Month, 1))
            .Append(current)
            .Distinct()
            .OrderByDescending(m => m)
            .Take(12)
            .ToList();
    }
}
