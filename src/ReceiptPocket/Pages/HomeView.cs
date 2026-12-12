using Microsoft.Maui.Controls.Shapes;
using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class HomeView : ContentView, ITabView
{
    private const int CollapsedCount = 5;

    private readonly RootPage root;
    private readonly List<VisualElement> animated = [];
    private Label? amountLabel;
    private decimal monthTotal;
    private bool showAll;

    public HomeView(RootPage root)
    {
        this.root = root;
    }

    public void Refresh()
    {
        animated.Clear();
        var receipts = ReceiptStore.Instance.ForMonth(AppState.Month);
        var previous = ReceiptStore.Instance.ForMonth(AppState.Month.AddMonths(-1));
        monthTotal = receipts.Sum(r => r.Total);

        var stack = Ui.Stack(0, new Thickness(0, 0, 0, 40));
        stack.Add(BuildGreeting());
        stack.Add(Track(BuildBalanceCard(receipts, previous)));
        stack.Add(Track(BuildQuickActions()));
        if (receipts.Count == 0)
        {
            stack.Add(Track(BuildEmptyState()));
        }
        else
        {
            var canExpand = receipts.Count > CollapsedCount;
            stack.Add(Ui.SectionHeader("Son fişler", canExpand ? (showAll ? "Daha az" : "Tümü") : null, () =>
            {
                showAll = !showAll;
                Refresh();
                return Task.CompletedTask;
            }));
            stack.Add(Track(BuildReceiptList(showAll ? receipts : receipts.Take(CollapsedCount).ToList())));
        }

        Content = Ui.Scroll(stack);
    }

    public void Enter()
    {
        Motion.Enter(animated);
        if (amountLabel is not null)
        {
            Motion.CountUp(amountLabel, monthTotal, Theme.Money, 750);
        }
    }

    private T Track<T>(T view) where T : VisualElement
    {
        animated.Add(view);
        return view;
    }

    private View BuildGreeting()
    {
        var name = AppState.UserName;
        var grid = new Grid
        {
            HeightRequest = 68,
            Padding = new Thickness(20, 0, 16, 0),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        grid.Add(new VerticalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Caption("Merhaba,"), Ui.Text(name, 19, medium: true) }
        }, 0, 0);
        var assistant = new Border
        {
            WidthRequest = 40,
            HeightRequest = 40,
            BackgroundColor = Theme.PrimaryTint,
            StrokeThickness = 0,
            StrokeShape = new Ellipse(),
            Content = new IconView("sparkle", 20, Theme.Primary, 2f)
        };
        SemanticProperties.SetDescription(assistant, "Asistan");
        grid.Add(new HorizontalStackLayout
        {
            Spacing = 10,
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.OnTap(assistant, () => root.OpenAsync(new AssistantPage())), Ui.Avatar(name, 0, 40) }
        }, 1, 0);
        return grid;
    }

    private View BuildBalanceCard(IReadOnlyList<Receipt> receipts, IReadOnlyList<Receipt> previous)
    {
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        header.Add(Ui.Text("Bu ay harcadığın", 13, Theme.OnDarkMuted, medium: true), 0, 0);
        header.Add(MonthPill(), 1, 0);

        amountLabel = new Label
        {
            Text = Theme.Money(monthTotal),
            FontFamily = Theme.MonoBold,
            FontSize = 36,
            TextColor = Colors.White,
            CharacterSpacing = -0.5,
            VerticalOptions = LayoutOptions.End
        };
        var amountRow = new HorizontalStackLayout
        {
            Spacing = 6,
            Margin = new Thickness(0, 8, 0, 0),
            Children =
            {
                amountLabel,
                new Label
                {
                    Text = "TL",
                    FontSize = 17,
                    FontFamily = Theme.SansMedium,
                    TextColor = Theme.OnDarkMuted,
                    VerticalOptions = LayoutOptions.End,
                    Margin = new Thickness(0, 0, 0, 7)
                }
            }
        };

        var total = monthTotal;
        var previousTotal = previous.Sum(r => r.Total);
        string pillText;
        string? pillIcon = null;
        var pillColor = Theme.OnDarkSoft;
        if (receipts.Count == 0)
        {
            pillText = "Henüz fiş yok";
        }
        else if (previousTotal == 0)
        {
            pillText = "Geçen ay kayıt yok";
        }
        else
        {
            var change = (total - previousTotal) / previousTotal * 100;
            var more = change > 0;
            pillText = $"Geçen aya göre %{Math.Abs(change):0} {(more ? "fazla" : "az")}";
            pillIcon = more ? "up" : "down";
            pillColor = more ? Theme.Peach : Theme.MintSoft;
        }

        var pill = Ui.Badge(pillText, pillColor, Theme.OnDarkGlass, pillIcon);
        pill.Margin = new Thickness(0, 6, 0, 0);

        var daysElapsed = AppState.Month.Year == DateTime.Today.Year && AppState.Month.Month == DateTime.Today.Month
            ? DateTime.Today.Day
            : DateTime.DaysInMonth(AppState.Month.Year, AppState.Month.Month);
        var topCategory = receipts.GroupBy(r => r.Category).OrderByDescending(g => g.Sum(r => r.Total)).FirstOrDefault()?.Key ?? "-";

        var stats = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };
        stats.Add(Stat("Fiş", receipts.Count.ToString(Theme.Culture), mono: true), 0, 0);
        stats.Add(Stat("Günlük ort.", Theme.Money(total / Math.Max(1, daysElapsed)), mono: true), 1, 0);
        stats.Add(Stat("En çok", topCategory, mono: false), 2, 0);

        var content = new VerticalStackLayout
        {
            Spacing = 0,
            Children =
            {
                header,
                amountRow,
                pill,
                new BoxView { HeightRequest = 1, Color = Theme.OnDarkLine, Margin = new Thickness(0, 16, 0, 14) },
                stats
            }
        };

        var card = Ui.DarkHero(content);
        card.Margin = new Thickness(16, 0);
        return card;
    }

    private View MonthPill()
    {
        var pill = new Border
        {
            HeightRequest = 30,
            Padding = new Thickness(10, 0, 8, 0),
            BackgroundColor = Theme.OnDarkGlass,
            StrokeThickness = 0,
            StrokeShape = Ui.Rounded(15),
            Content = new HorizontalStackLayout
            {
                Spacing = 4,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Text(Theme.MonthTitle(AppState.Month), 13, Colors.White, medium: true),
                    new IconView("chevD", 16, Colors.White, 2.2f)
                }
            }
        };
        return Ui.OnTap(pill, root.PickMonthAsync);
    }

    private static View Stat(string label, string value, bool mono) => new VerticalStackLayout
    {
        Spacing = 2,
        Children =
        {
            Ui.Text(label, 12, Theme.OnDarkMuted),
            mono
                ? Ui.MonoText(value, 15, Colors.White)
                : Ui.Text(value, 15, Colors.White, medium: true)
        }
    };

    private View BuildQuickActions()
    {
        var grid = new Grid
        {
            Padding = new Thickness(16, 18, 16, 2),
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };

        var actions = new (string Icon, string Text, Func<Task> Action)[]
        {
            ("scan", "Fiş tara", root.StartScanAsync),
            ("users", "Hesap böl", () =>
            {
                root.ShowTab("split");
                return Task.CompletedTask;
            }),
            ("sparkle", "Asistan", () => root.OpenAsync(new AssistantPage())),
            ("pen", "Elle ekle", () => root.OpenAsync(new ReceiptEditPage(null)))
        };

        for (var i = 0; i < actions.Length; i++)
        {
            var (icon, text, action) = actions[i];
            var tile = new Border
            {
                WidthRequest = 54,
                HeightRequest = 54,
                BackgroundColor = Theme.Surface,
                Stroke = new SolidColorBrush(Theme.CardBorder),
                StrokeThickness = 1,
                StrokeShape = Ui.Rounded(17),
                HorizontalOptions = LayoutOptions.Center,
                Content = new IconView(icon, 24, Theme.Primary, 2f)
            };
            var item = new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    tile,
                    new Label
                    {
                        Text = text,
                        FontSize = 12,
                        FontFamily = Theme.SansMedium,
                        TextColor = Theme.Text,
                        HorizontalOptions = LayoutOptions.Center
                    }
                }
            };
            SemanticProperties.SetDescription(item, text);
            grid.Add(Ui.OnTap(new ContentView { Content = item }, action), i, 0);
        }

        return grid;
    }

    private View BuildReceiptList(IReadOnlyList<Receipt> receipts)
    {
        var list = new VerticalStackLayout { Spacing = 0 };
        for (var i = 0; i < receipts.Count; i++)
        {
            if (i > 0)
            {
                list.Add(Ui.Divider(72));
            }

            var receipt = receipts[i];
            list.Add(ReceiptRow(receipt, () => root.OpenAsync(new ReceiptDetailPage(receipt.Id))));
        }

        var card = Ui.Card(list, new Thickness(0));
        card.Margin = new Thickness(16, 0);
        return card;
    }

    public static View ReceiptRow(Receipt receipt, Func<Task> onTap)
    {
        var grid = new Grid
        {
            Padding = new Thickness(16, 11),
            ColumnSpacing = 12,
            MinimumHeightRequest = 66,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(112))
            }
        };
        grid.Add(Ui.Tile(receipt.Category), 0, 0);

        var merchant = Ui.Text(receipt.Merchant, 16, medium: true);
        merchant.LineBreakMode = LineBreakMode.TailTruncation;
        grid.Add(new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children = { merchant, Ui.Caption($"{receipt.Category} · {Theme.DayLabel(receipt.Date, receipt.HasTime)}") }
        }, 1, 0);

        var amount = Ui.Money(receipt.Total);
        amount.HorizontalOptions = LayoutOptions.End;
        amount.HorizontalTextAlignment = TextAlignment.End;
        grid.Add(amount, 2, 0);
        SemanticProperties.SetDescription(grid, $"{receipt.Merchant}, {Theme.Money(receipt.Total)} TL");
        return Ui.OnTap(grid, onTap);
    }

    private View BuildEmptyState()
    {
        var badge = new Border
        {
            WidthRequest = 36,
            HeightRequest = 36,
            BackgroundColor = Theme.Primary,
            Stroke = new SolidColorBrush(Theme.PageBackground),
            StrokeThickness = 3,
            StrokeShape = new Ellipse(),
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.End,
            Margin = new Thickness(0, 0, -8, -8),
            Content = new IconView("plus", 18, Colors.White, 2.6f)
        };
        var illustration = new Grid
        {
            WidthRequest = 96,
            HeightRequest = 96,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                new Border
                {
                    BackgroundColor = Theme.PrimaryTint,
                    StrokeThickness = 0,
                    StrokeShape = Ui.Rounded(28),
                    Content = new IconView("receipt", 44, Theme.Primary, 1.7f)
                },
                badge
            }
        };

        var title = Ui.Text("İlk fişini tara", 20, medium: true);
        title.HorizontalOptions = LayoutOptions.Center;
        var body = Ui.Text("Fotoğrafını çek; mağaza, tutar ve kategoriyi yapay zekâ doldursun.", 15, Theme.TextSecondary);
        body.HorizontalTextAlignment = TextAlignment.Center;

        return new VerticalStackLayout
        {
            Spacing = 10,
            Padding = new Thickness(44, 56, 44, 0),
            Children = { illustration, title, body }
        };
    }
}
