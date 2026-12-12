using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class ReceiptListPage : ContentPage
{
    private readonly Label monthLabel = Theme.Caption("");
    private readonly Label totalLabel = new() { FontFamily = Theme.MonoFont, FontSize = 34, TextColor = Theme.Text };
    private readonly Label changeLabel = Theme.Caption("");
    private readonly CollectionView list;

    public ReceiptListPage()
    {
        Title = "FişCebi";
        BackgroundColor = Theme.Surface;

        ToolbarItems.Add(new ToolbarItem("Aylık özet", null, async () => await Navigation.PushAsync(new SummaryPage())));

        list = new CollectionView
        {
            SelectionMode = SelectionMode.None,
            ItemTemplate = new DataTemplate(CreateRow),
            EmptyView = new Label
            {
                Text = "Bu ay henüz fiş yok. İlk fişini tara.",
                TextColor = Theme.TextSecondary,
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 40)
            }
        };

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(20, 16, 20, 8),
            Spacing = 2,
            Children =
            {
                monthLabel,
                new HorizontalStackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        totalLabel,
                        new Label { Text = "TL", FontSize = 16, TextColor = Theme.TextSecondary, VerticalOptions = LayoutOptions.End, Margin = new Thickness(0, 0, 0, 8) }
                    }
                },
                changeLabel,
                new BoxView { HeightRequest = 1, Color = Theme.Border, Margin = new Thickness(0, 14, 0, 0) }
            }
        };

        var scanButton = Theme.PrimaryButton("Fiş tara");
        scanButton.Clicked += async (_, _) => await Navigation.PushAsync(new AddReceiptPage());

        var footer = new Border
        {
            StrokeThickness = 0,
            BackgroundColor = Theme.Surface,
            Padding = new Thickness(20, 12, 20, 20),
            Content = scanButton
        };

        var grid = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        grid.Add(header, 0, 0);
        grid.Add(list, 0, 1);
        grid.Add(footer, 0, 2);
        Content = grid;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        var month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var current = ReceiptStore.Instance.ForMonth(month);
        var previous = ReceiptStore.Instance.ForMonth(month.AddMonths(-1));

        var currentTotal = current.Sum(r => r.Total);
        var previousTotal = previous.Sum(r => r.Total);

        monthLabel.Text = Theme.MonthTitle(month);
        totalLabel.Text = Theme.Money(currentTotal);
        if (previousTotal > 0)
        {
            var change = (currentTotal - previousTotal) / previousTotal * 100;
            changeLabel.Text = change <= 0
                ? $"Geçen aya göre %{Math.Abs(change):0} az"
                : $"Geçen aya göre %{change:0} fazla";
            changeLabel.TextColor = change <= 0 ? Theme.Primary : Theme.Danger;
        }
        else
        {
            changeLabel.Text = "";
        }

        list.ItemsSource = current;
    }

    private static View CreateRow()
    {
        var merchant = new Label { FontFamily = Theme.MediumFont, FontSize = 16, TextColor = Theme.Text };
        merchant.SetBinding(Label.TextProperty, nameof(Receipt.Merchant));

        var subtitle = new Label { FontSize = 13, TextColor = Theme.TextSecondary };
        subtitle.SetBinding(Label.TextProperty, nameof(Receipt.Subtitle));

        var amount = new Label { FontFamily = Theme.MonoFont, FontSize = 16, TextColor = Theme.Text, VerticalOptions = LayoutOptions.Center };
        amount.SetBinding(Label.TextProperty, nameof(Receipt.TotalText));

        var grid = new Grid
        {
            Padding = new Thickness(20, 12),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        grid.Add(new VerticalStackLayout { Spacing = 2, Children = { merchant, subtitle } }, 0, 0);
        grid.Add(amount, 1, 0);

        return new VerticalStackLayout
        {
            Children =
            {
                grid,
                new BoxView { HeightRequest = 1, Color = Theme.Border, Margin = new Thickness(20, 0) }
            }
        };
    }
}
