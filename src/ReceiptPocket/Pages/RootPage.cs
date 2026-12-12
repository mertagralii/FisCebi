using Microsoft.Maui.Controls.Shapes;
using ReceiptPocket.Controls;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public interface ITabView
{
    void Refresh();

    void Enter();
}

public sealed class RootPage : AppPage
{
    private readonly ContentView host = new();
    private readonly List<(string Key, IconView Icon, Label Label)> navItems = [];
    private readonly Dictionary<string, View> tabs = new();
    private string currentKey = "home";

    public RootPage(string startTab = "home")
    {
        tabs["home"] = new HomeView(this);
        tabs["summary"] = new SummaryView(this);
        tabs["split"] = new SplitListView(this);
        tabs["settings"] = new SettingsView(this);

        Root.Add(host, 0, 1);
        Root.Add(BuildNavigation(), 0, 2);
        var fab = BuildScanButton();
        Grid.SetRowSpan(fab, 2);
        Root.Add(fab, 0, 1);
        ShowTab(startTab, animate: false);
    }

    protected override void OnAppearing()
    {
        if (App.ApplyPendingTheme())
        {
            return;
        }

        if (AppState.ShowHomeOnReturn)
        {
            AppState.ShowHomeOnReturn = false;
            if (currentKey != "home")
            {
                ShowTab("home", animate: false);
            }
        }

        CurrentTab.Refresh();
        base.OnAppearing();
    }

    protected override void OnFirstAppearing() => CurrentTab.Enter();

    private ITabView CurrentTab => (ITabView)tabs[currentKey];

    public Task OpenAsync(Page page) => Navigation.PushAsync(page);

    public Task StartScanAsync() => Navigation.PushAsync(new ScanPage(ScanTarget.Personal));

    public void ShowTab(string key, bool animate = true)
    {
        currentKey = key;
        var view = tabs[key];
        host.Content = view;
        foreach (var (itemKey, icon, label) in navItems)
        {
            var active = itemKey == key;
            icon.SetColor(active ? Theme.Primary : Theme.TextSecondary);
            label.TextColor = active ? Theme.Primary : Theme.TextSecondary;
            label.FontFamily = active ? Theme.SansMedium : Theme.Sans;
        }

        CurrentTab.Refresh();
        if (animate)
        {
            _ = Motion.FadeIn(view, 200);
            CurrentTab.Enter();
        }
    }

    public async Task PickMonthAsync()
    {
        var months = AppState.AvailableMonths();
        var titles = months.Select(Theme.MonthTitle).ToArray();
        var choice = await DisplayActionSheetAsync("Ay seç", "Vazgeç", null, titles);
        var index = Array.IndexOf(titles, choice);
        if (index < 0)
        {
            return;
        }

        AppState.Month = months[index];
        CurrentTab.Refresh();
        CurrentTab.Enter();
    }

    private View BuildNavigation()
    {
        var grid = new Grid
        {
            HeightRequest = 72,
            BackgroundColor = Theme.Surface,
            Padding = new Thickness(8, 0),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(76)),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };

        var entries = new[]
        {
            ("home", "home", "Ana sayfa", 0),
            ("summary", "chart", "Özet", 1),
            ("split", "users", "Ortak hesap", 3),
            ("settings", "settings", "Ayarlar", 4)
        };

        foreach (var (key, iconName, text, column) in entries)
        {
            var icon = new IconView(iconName, 24, Theme.TextSecondary, 1.9f);
            var label = new Label
            {
                Text = text,
                FontSize = 11,
                FontFamily = Theme.Sans,
                TextColor = Theme.TextSecondary,
                HorizontalOptions = LayoutOptions.Center
            };
            var item = new VerticalStackLayout
            {
                Spacing = 3,
                Padding = new Thickness(0, 9, 0, 0),
                Children = { icon, label }
            };
            SemanticProperties.SetDescription(item, text);
            navItems.Add((key, icon, label));
            grid.Add(Ui.OnTap(new ContentView { Content = item }, () =>
            {
                if (currentKey != key)
                {
                    ShowTab(key);
                }
            }, pressEffect: false), column, 0);
        }

        return new VerticalStackLayout
        {
            Spacing = 0,
            Children = { new BoxView { HeightRequest = 1, Color = Theme.CardBorder }, grid }
        };
    }

    private View BuildScanButton()
    {
        var button = new Border
        {
            WidthRequest = 62,
            HeightRequest = 62,
            BackgroundColor = Theme.Primary,
            Stroke = new SolidColorBrush(Theme.Surface),
            StrokeThickness = 5,
            StrokeShape = new Ellipse(),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.End,
            Margin = new Thickness(0, 0, 0, 39),
            Shadow = new Shadow
            {
                Brush = new SolidColorBrush(Theme.Primary),
                Offset = new Point(0, 6),
                Radius = 14,
                Opacity = 0.35f
            },
            Content = new IconView("scan", 26, Colors.White, 2.1f)
        };
        SemanticProperties.SetDescription(button, "Fiş tara");
        return Ui.OnTap(button, StartScanAsync);
    }
}
