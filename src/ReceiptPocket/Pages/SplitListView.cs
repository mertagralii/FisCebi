using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class SplitListView : ContentView, ITabView
{
    private readonly RootPage root;
    private readonly List<VisualElement> animated = [];

    public SplitListView(RootPage root)
    {
        this.root = root;
    }

    public void Refresh()
    {
        animated.Clear();
        var stack = Ui.Stack(14, new Thickness(16, 0, 16, 48));
        stack.Add(Track(BuildHero()));

        var events = SplitStore.Instance.All;
        if (events.Count > 0)
        {
            stack.Add(new Label
            {
                Text = "Etkinlikler",
                FontSize = 15,
                FontFamily = Theme.SansMedium,
                TextColor = Theme.Text,
                Margin = new Thickness(4, 6, 0, 0)
            });
            foreach (var splitEvent in events)
            {
                stack.Add(Track(EventCard(splitEvent)));
            }
        }

        var page = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        page.Add(Ui.TopBar("Ortak hesap", leading: null), 0, 0);
        page.Add(Ui.Scroll(stack), 0, 1);
        Content = page;
    }

    public void Enter() => Motion.Enter(animated);

    private T Track<T>(T view) where T : VisualElement
    {
        animated.Add(view);
        return view;
    }

    private View BuildHero()
    {
        var title = Ui.Text("Fişleri at, hesabı yapay zekâ bölsün", 18, Colors.White, medium: true);
        var body = Ui.Text("Ortak ve kişisel kalemler ayrılır, kim kime ne kadar göndereceği hesaplanır.", 14, Theme.OnDarkSoft);
        body.LineHeight = 1.2;
        var button = new Border
        {
            HeightRequest = 44,
            Padding = new Thickness(14, 0, 16, 0),
            BackgroundColor = Colors.White,
            StrokeThickness = 0,
            StrokeShape = Ui.Rounded(12),
            HorizontalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 6, 0, 0),
            Content = new HorizontalStackLayout
            {
                Spacing = 6,
                VerticalOptions = LayoutOptions.Center,
                Children = { new IconView("plus", 20, Theme.PrimaryDark, 2.4f), Ui.Text("Yeni ortak hesap", 15, Theme.PrimaryDark, medium: true) }
            }
        };
        Ui.OnTap(button, () => root.OpenAsync(new SplitNewPage()));
        return Ui.DarkHero(new VerticalStackLayout { Spacing = 10, Children = { title, body, button } }, new Thickness(20));
    }

    private View EventCard(SplitEvent splitEvent)
    {
        var header = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        var name = Ui.Text(splitEvent.Name, 17, medium: true);
        name.LineBreakMode = LineBreakMode.TailTruncation;
        header.Add(new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                name,
                Ui.Caption($"{Theme.ShortDate(splitEvent.Date)} · {splitEvent.People.Count} kişi · {splitEvent.Receipts.Count} fiş")
            }
        }, 0, 0);
        var badge = splitEvent.Calculated
            ? Ui.Badge("Hesaplandı", Theme.Primary, Theme.PrimaryTint)
            : Ui.Badge("Açık", Theme.WarningStrong, Theme.WarningTint);
        badge.VerticalOptions = LayoutOptions.Start;
        header.Add(badge, 1, 0);

        var footer = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        footer.Add(Ui.AvatarStack(splitEvent.People), 0, 0);
        footer.Add(Ui.Money(splitEvent.Total, 18, bold: true), 1, 0);

        var card = Ui.Card(new VerticalStackLayout { Spacing = 14, Children = { header, footer } });
        return Ui.OnTap(card, () => root.OpenAsync(new SplitEventPage(splitEvent.Id)));
    }
}
