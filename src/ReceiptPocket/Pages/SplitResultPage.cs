using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class SplitResultPage : AppPage
{
    private readonly List<VisualElement> animated = [];
    private readonly Border checkMark;

    public SplitResultPage(Guid eventId)
    {
        var splitEvent = SplitStore.Instance.Find(eventId) ?? new SplitEvent();
        splitEvent.Calculated = true;
        SplitStore.Instance.Save();
        var (balances, transfers) = SplitCalculator.Calculate(splitEvent);

        checkMark = Ui.IconTile("check", Theme.Mint, Theme.OnDarkGlass, 48, 16, 26);
        var heroText = new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                Ui.Text(transfers.Count == 0 ? "Herkes ödeşmiş görünüyor" : $"{transfers.Count} transferle hesap kapanır", 17, Colors.White, medium: true),
                Ui.Text($"Toplam {Theme.Money(splitEvent.Total)} TL · {splitEvent.People.Count} kişi", 13, Theme.OnDarkSoft)
            }
        };
        var heroGrid = new Grid
        {
            ColumnSpacing = 14,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        heroGrid.Add(checkMark, 0, 0);
        heroGrid.Add(heroText, 1, 0);
        var hero = Ui.DarkHero(heroGrid);

        var body = Ui.Stack(14, new Thickness(16, 4, 16, 28));
        body.Add(hero);
        animated.Add(hero);

        if (transfers.Count > 0)
        {
            var list = new VerticalStackLayout { Spacing = 0 };
            list.Add(new Label { Text = "Kim kime gönderecek", FontSize = 15, FontFamily = Theme.SansMedium, TextColor = Theme.Text, Margin = new Thickness(0, 0, 0, 4) });
            for (var i = 0; i < transfers.Count; i++)
            {
                if (i > 0)
                {
                    list.Add(Ui.Divider());
                }

                var row = TransferRow(splitEvent, transfers[i]);
                list.Add(row);
                animated.Add(row);
            }

            body.Add(Ui.Card(list, new Thickness(16, 12, 16, 4)));
        }

        var table = BalanceTable(splitEvent, balances);
        body.Add(table);
        animated.Add(table);

        SetLayout(
            Ui.TopBar("Hesap sonucu", splitEvent.Name, onLeading: () => Navigation.PopAsync()),
            Ui.Scroll(body),
            null);
    }

    protected override void OnFirstAppearing()
    {
        Motion.Enter(animated, 70);
        _ = Motion.Pop(checkMark, 450);
    }

    private static View TransferRow(SplitEvent splitEvent, Transfer transfer)
    {
        var grid = new Grid
        {
            HeightRequest = 62,
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        grid.Add(Ui.Avatar(transfer.From, splitEvent.PersonIndex(transfer.From)), 0, 0);
        grid.Add(new VerticalStackLayout
        {
            Spacing = 1,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new HorizontalStackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        Ui.Text(transfer.From, 15, medium: true),
                        new IconView("arrowR", 16, Theme.TextSecondary, 2.2f),
                        Ui.Text(transfer.To, 15, medium: true)
                    }
                },
                Ui.Caption($"{Theme.Dative(transfer.To)} gönderecek")
            }
        }, 1, 0);
        grid.Add(Ui.Money(transfer.Amount, 17, bold: true), 2, 0);
        SemanticProperties.SetDescription(grid, $"{transfer.From}, {Theme.Dative(transfer.To)} {Theme.Money(transfer.Amount)} TL gönderecek");
        return grid;
    }

    private static View BalanceTable(SplitEvent splitEvent, IReadOnlyList<PersonBalance> balances)
    {
        var grid = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        grid.RowDefinitions.Add(new RowDefinition(new GridLength(28)));
        var headers = new[] { "Kişi", "Ödedi", "Payı", "Fark" };
        for (var c = 0; c < headers.Length; c++)
        {
            var label = Ui.Text(headers[c], 12, Theme.TextSecondary, medium: true);
            label.HorizontalOptions = c == 0 ? LayoutOptions.Start : LayoutOptions.End;
            grid.Add(label, c, 0);
        }

        for (var r = 0; r < balances.Count; r++)
        {
            var balance = balances[r];
            var row = r + 1;
            grid.RowDefinitions.Add(new RowDefinition(new GridLength(46)));
            var divider = new BoxView { HeightRequest = 1, Color = Theme.Divider, VerticalOptions = LayoutOptions.Start };
            Grid.SetColumnSpan(divider, 4);
            grid.Add(divider, 0, row);

            grid.Add(new HorizontalStackLayout
            {
                Spacing = 8,
                VerticalOptions = LayoutOptions.Center,
                Children = { Ui.Avatar(balance.Name, splitEvent.PersonIndex(balance.Name), 24), Ui.Text(balance.Name, 14, medium: true) }
            }, 0, row);
            grid.Add(RightMono(Theme.Money(balance.Paid), Theme.Text, false), 1, row);
            grid.Add(RightMono(Theme.Money(balance.Share), Theme.Text, false), 2, row);
            var net = balance.Net;
            var netText = net > 0 ? "+" + Theme.Money(net) : Theme.Money(net);
            grid.Add(RightMono(netText, net > 0 ? Theme.Primary : net < 0 ? Theme.Danger : Theme.TextSecondary, true), 3, row);
        }

        return Ui.Card(grid, new Thickness(16, 10, 16, 4));
    }

    private static Label RightMono(string text, Color color, bool bold)
    {
        var label = Ui.MonoText(text, 14, color, bold);
        label.HorizontalOptions = LayoutOptions.End;
        return label;
    }
}
