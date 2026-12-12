namespace ReceiptPocket.Services;

public enum ThemeMode
{
    Light,
    Dark,
    System
}

public sealed record AiModel(string Id, string Name, string Description, decimal InputPrice, decimal OutputPrice);

public sealed record AiEffort(string Id, string Name);

public static class AppSettings
{
    private const string ThemeKey = "theme_mode";
    private const string ModelKey = "ai_model";
    private const string EffortKey = "ai_effort";

    public static readonly AiModel[] Models =
    [
        new("claude-haiku-5-5", "Haiku", "En hızlı ve en ucuz. Fiş okumaya yeter.", 0.10m, 0.50m),
        new("claude-sonnet-5-5", "Sonnet", "Dengeli. Yorum ve sohbette iyi.", 2m, 10m),
        new("claude-opus-5-5", "Opus", "En güçlü, en yavaş ve en pahalı.", 4m, 20m)
    ];

    public static readonly AiEffort[] Efforts =
    [
        new("low", "Düşük"),
        new("medium", "Orta"),
        new("high", "Yüksek")
    ];

    public const string RecommendedModelId = "claude-sonnet-5-5";

    public static ThemeMode ThemeMode
    {
        get => (ThemeMode)Preferences.Default.Get(ThemeKey, (int)ThemeMode.Light);
        set => Preferences.Default.Set(ThemeKey, (int)value);
    }

    public static AiModel Model
    {
        get
        {
            var id = Preferences.Default.Get(ModelKey, RecommendedModelId);
            return Models.FirstOrDefault(m => m.Id == id) ?? Models[1];
        }
        set => Preferences.Default.Set(ModelKey, value.Id);
    }

    public static AiEffort Effort
    {
        get
        {
            var id = Preferences.Default.Get(EffortKey, "medium");
            return Efforts.FirstOrDefault(e => e.Id == id) ?? Efforts[1];
        }
        set => Preferences.Default.Set(EffortKey, value.Id);
    }

    public static AiModel FindModel(string id) => Models.FirstOrDefault(m => m.Id == id) ?? Model;

    public static AppTheme AppThemeValue => ThemeMode switch
    {
        ThemeMode.Dark => AppTheme.Dark,
        ThemeMode.System => AppTheme.Unspecified,
        _ => AppTheme.Light
    };
}
