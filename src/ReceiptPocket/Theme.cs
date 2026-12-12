using System.Globalization;

namespace ReceiptPocket;

public static class Theme
{
    public static bool IsDark { get; set; }

    public static readonly Color AccentOnDark = Color.FromArgb("#4FCB93");

    public static Color PaperBackdrop => IsDark ? Color.FromArgb("#222826") : Color.FromArgb("#EEEEEA");

    public static Color PrimaryTintLine => IsDark ? Color.FromArgb("#24473A") : Color.FromArgb("#D3E7DD");

    public static Color PrimaryTintBody => IsDark ? Color.FromArgb("#CFE6DB") : Color.FromArgb("#1E3B30");

    public static Color CheckboxBorder => IsDark ? Color.FromArgb("#4A544F") : Color.FromArgb("#C9C9C9");

    public static Color PrimaryStrongText => IsDark ? Color.FromArgb("#BFE8D3") : Color.FromArgb("#0A4D37");

    public static Color ChevronMuted => IsDark ? Color.FromArgb("#6F7A75") : Color.FromArgb("#9A9A9A");

    public static Color Primary => IsDark ? Color.FromArgb("#1E9266") : Color.FromArgb("#0B6B4B");
    public static Color PrimaryDark => IsDark ? Color.FromArgb("#0F3B2C") : Color.FromArgb("#0A4D37");
    public static Color PrimaryTint => IsDark ? Color.FromArgb("#173328") : Color.FromArgb("#E8F3EE");
    public static Color PrimaryTintText => IsDark ? Color.FromArgb("#A9D9C2") : Color.FromArgb("#2E5A48");
    public static readonly Color Mint = Color.FromArgb("#5FE0A5");
    public static readonly Color MintSoft = Color.FromArgb("#BFF0D6");
    public static readonly Color Peach = Color.FromArgb("#FFD3BF");
    public static readonly Color OnDarkMuted = Color.FromArgb("#B9DCCB");
    public static readonly Color OnDarkSoft = Color.FromArgb("#CFE6DB");
    public static readonly Color OnDarkGlass = Color.FromRgba(255, 255, 255, 31);
    public static readonly Color OnDarkLine = Color.FromRgba(255, 255, 255, 36);
    public static readonly Color OnDarkBubble = Color.FromRgba(255, 255, 255, 15);
    public static Color PageBackground => IsDark ? Color.FromArgb("#0E1211") : Color.FromArgb("#F6F7F6");
    public static Color Surface => IsDark ? Color.FromArgb("#181D1B") : Colors.White;
    public static Color Text => IsDark ? Color.FromArgb("#ECEFED") : Color.FromArgb("#111111");
    public static Color TextSecondary => IsDark ? Color.FromArgb("#9EA8A3") : Color.FromArgb("#5E5E5E");
    public static Color TextMuted => IsDark ? Color.FromArgb("#6F7A75") : Color.FromArgb("#8A8A8A");
    public static Color CardBorder => IsDark ? Color.FromArgb("#262E2A") : Color.FromArgb("#ECECEC");
    public static Color Divider => IsDark ? Color.FromArgb("#232B27") : Color.FromArgb("#F0F0F0");
    public static Color InputBorder => IsDark ? Color.FromArgb("#36403B") : Color.FromArgb("#D6D6D6");
    public static Color Danger => IsDark ? Color.FromArgb("#E0533F") : Color.FromArgb("#B42318");
    public static Color DangerTint => IsDark ? Color.FromArgb("#3A1D1A") : Color.FromArgb("#FDECEA");
    public static Color WarningTint => IsDark ? Color.FromArgb("#3A2418") : Color.FromArgb("#FFF1E6");
    public static Color WarningText => IsDark ? Color.FromArgb("#F5C7A6") : Color.FromArgb("#6B300A");
    public static Color WarningStrong => IsDark ? Color.FromArgb("#F0975F") : Color.FromArgb("#8A3F0E");
    public static Color WarningIcon => IsDark ? Color.FromArgb("#F0975F") : Color.FromArgb("#B4561F");
    public static Color NeutralTint => IsDark ? Color.FromArgb("#232B27") : Color.FromArgb("#F2F2F2");
    public static Color NeutralIcon => IsDark ? Color.FromArgb("#B8C0BC") : Color.FromArgb("#444444");
    public static readonly Color CameraBackground = Color.FromArgb("#0E100F");
    public static readonly Color CameraFrame = Color.FromArgb("#1C1F1D");
    public static readonly Color CameraButton = Color.FromArgb("#2A2D2B");
    public static readonly Color Dim = Color.FromRgba(17, 17, 17, 128);

    public const string Sans = "sans-serif";
    public const string SansMedium = "sans-serif-medium";
    public const string Mono = "PlexMono";
    public const string MonoBold = "PlexMonoBold";

    public static readonly CultureInfo Culture = new("tr-TR");

    public static readonly string[] Categories = ["Market", "Yemek", "Ulaşım", "Fatura", "Giyim", "Diğer"];

    public static readonly string[] SplitCategories = ["Market", "Manav", "Şarküteri", "Yemek", "Diğer"];

    private static readonly Dictionary<string, (string Foreground, string Background)> DarkCategoryPalette = new()
    {
        ["Market"] = ("#4FCB93", "#163126"),
        ["Yemek"] = ("#F0975F", "#3A2418"),
        ["Ulaşım"] = ("#7FA8E0", "#1A2535"),
        ["Fatura"] = ("#C79BDA", "#2C2032"),
        ["Giyim"] = ("#D9B85C", "#302A17"),
        ["Manav"] = ("#8FCB63", "#1E2E15"),
        ["Şarküteri"] = ("#E58AA6", "#36202A"),
        ["Diğer"] = ("#9EA8A3", "#252B28")
    };

    private static readonly (string Foreground, string Background)[] DarkPersonPalette =
    [
        ("#4FCB93", "#173328"),
        ("#7FA8E0", "#1A2535"),
        ("#F0975F", "#3A2418"),
        ("#C79BDA", "#2C2032"),
        ("#D9B85C", "#302A17"),
        ("#E58AA6", "#36202A")
    ];

    private static readonly Dictionary<string, (string Foreground, string Background)> LightCategoryPalette = new()
    {
        ["Market"] = ("#0B6B4B", "#E6F2EC"),
        ["Yemek"] = ("#B4561F", "#FBEDE4"),
        ["Ulaşım"] = ("#2F5D9B", "#E8EFF8"),
        ["Fatura"] = ("#7A4E8C", "#F2EAF5"),
        ["Giyim"] = ("#8A6D1F", "#F6F0E0"),
        ["Manav"] = ("#3F7A1E", "#ECF4E4"),
        ["Şarküteri"] = ("#A23B5A", "#F8E7ED"),
        ["Diğer"] = ("#5E5E5E", "#F0F0F0")
    };

    private static readonly (string Foreground, string Background)[] LightPersonPalette =
    [
        ("#0B6B4B", "#DDEFE6"),
        ("#2F5D9B", "#E1EAF6"),
        ("#B4561F", "#FBE6D8"),
        ("#7A4E8C", "#EFE3F3"),
        ("#7A5F14", "#F3EBD3"),
        ("#A23B5A", "#F6E0E7")
    ];

    private static Dictionary<string, (string Foreground, string Background)> CategoryPalette =>
        IsDark ? DarkCategoryPalette : LightCategoryPalette;

    private static (string Foreground, string Background)[] PersonPalette => IsDark ? DarkPersonPalette : LightPersonPalette;

    public static Color CategoryColor(string category) =>
        Color.FromArgb(CategoryPalette.GetValueOrDefault(category, CategoryPalette["Diğer"]).Foreground);

    public static Color CategoryTint(string category) =>
        Color.FromArgb(CategoryPalette.GetValueOrDefault(category, CategoryPalette["Diğer"]).Background);

    public static string CategoryIcon(string category) =>
        CategoryPalette.ContainsKey(category) ? category : "Diğer";

    public static (Color Foreground, Color Background) PersonColors(int index)
    {
        var entry = PersonPalette[Math.Abs(index) % PersonPalette.Length];
        return (Color.FromArgb(entry.Foreground), Color.FromArgb(entry.Background));
    }

    public static string Money(decimal amount) => amount.ToString("N2", Culture);

    public static string MonthTitle(DateTime month) => month.ToString("MMMM yyyy", Culture);

    public static string ShortDate(DateTime date) => date.ToString("d MMMM", Culture);

    public static string LongDate(DateTime date, bool hasTime) =>
        hasTime ? date.ToString("d MMMM yyyy, HH:mm", Culture) : date.ToString("d MMMM yyyy", Culture);

    public static string DayLabel(DateTime date, bool hasTime)
    {
        var time = hasTime ? " " + date.ToString("HH:mm", Culture) : "";
        if (date.Date == DateTime.Today)
        {
            return "Bugün" + time;
        }

        if (date.Date == DateTime.Today.AddDays(-1))
        {
            return "Dün" + time;
        }

        return date.ToString("d MMM", Culture);
    }

    public static bool TryParseAmount(string? text, out decimal amount)
    {
        amount = 0m;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var cleaned = text.Trim().Replace("TL", "", StringComparison.OrdinalIgnoreCase).Replace(" ", "");
        var lastDot = cleaned.LastIndexOf('.');
        if (!cleaned.Contains(',') && lastDot >= 0 && cleaned.Length - lastDot - 1 <= 2)
        {
            cleaned = cleaned[..lastDot].Replace(".", "") + "," + cleaned[(lastDot + 1)..];
        }

        return decimal.TryParse(cleaned, NumberStyles.Number, Culture, out amount) && amount >= 0;
    }

    public static string Dative(string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return trimmed;
        }

        const string backVowels = "aıouAIOU";
        const string frontVowels = "eiöüEİÖÜ";
        var suffixVowel = 'e';
        for (var i = trimmed.Length - 1; i >= 0; i--)
        {
            if (backVowels.Contains(trimmed[i]))
            {
                suffixVowel = 'a';
                break;
            }

            if (frontVowels.Contains(trimmed[i]))
            {
                suffixVowel = 'e';
                break;
            }
        }

        var endsWithVowel = backVowels.Contains(trimmed[^1]) || frontVowels.Contains(trimmed[^1]);
        return $"{trimmed}'{(endsWithVowel ? "y" : "")}{suffixVowel}";
    }
}
