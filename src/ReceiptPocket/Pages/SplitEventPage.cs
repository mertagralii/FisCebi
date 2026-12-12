using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class SplitEventPage : AppPage
{
    private readonly Guid eventId;
    private readonly List<VisualElement> animated = [];

    public SplitEventPage(Guid eventId)
    {
        this.eventId = eventId;
    }

    protected override void OnAppearing()
    {
        var splitEvent = SplitStore.Instance.Find(eventId);
        if (splitEvent is null)
        {
            _ = Navigation.PopAsync();
            return;
        }

        Build(splitEvent);
        base.OnAppearing();
    }

    protected override void OnFirstAppearing() => Motion.Enter(animated);

    private void Build(SplitEvent splitEvent)
    {
        animated.Clear();
        var body = Ui.Stack(0, new Thickness(0, 4, 0, 24));

        var hero = BuildHero(splitEvent);
        hero.Margin = new Thickness(16, 0);
        body.Add(hero);
        animated.Add(hero);

        body.Add(Ui.SectionHeader($"Fişler · {splitEvent.Receipts.Count}", "Fiş ekle",
            () => PushAsync(new ScanPage(new ScanTarget(splitEvent.Id, null))), "plus"));

        if (splitEvent.Receipts.Count == 0)
        {
            var empty = Ui.Card(new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    Ui.Text("Henüz fiş yok", 16, medium: true),
                    Ui.Caption("Alışveriş yapan herkesin fişini ekle. Yapay zekâ kalemleri okuyup kişisel olanları ayırır.")
                }
            });
            empty.Margin = new Thickness(16, 0);
            body.Add(empty);
            animated.Add(empty);
        }
        else
        {
            var list = new VerticalStackLayout { Spacing = 0 };
            for (var i = 0; i < splitEvent.Receipts.Count; i++)
            {
                if (i > 0)
                {
                    list.Add(Ui.Divider(72));
                }

                list.Add(ReceiptRow(splitEvent, splitEvent.Receipts[i]));
            }

            var card = Ui.Card(list, new Thickness(0));
            card.Margin = new Thickness(16, 0);
            body.Add(card);
            animated.Add(card);
        }

        var aiCount = splitEvent.Receipts.Sum(r => r.Items.Count(i => i.AiSuggested));
        if (aiCount > 0)
        {
            var hint = HintPanel($"Yapay zekâ {aiCount} kalemi kişisel olarak işaretledi. Hesaplamadan önce kontrol et.",
                Theme.PrimaryTint, Theme.PrimaryStrongText, Theme.Primary);
            hint.Margin = new Thickness(16, 14, 16, 0);
            body.Add(hint);
            animated.Add(hint);
        }

        var splitButton = Ui.Button("Hesabı böl", "users", ButtonKind.Primary, () => PushAsync(new SplitResultPage(splitEvent.Id)));
        splitButton.IsEnabled = splitEvent.Receipts.Count > 0;
        splitButton.Opacity = splitButton.IsEnabled ? 1 : 0.45;

        SetLayout(
            Ui.TopBar(splitEvent.Name, $"{Theme.ShortDate(splitEvent.Date)} · {splitEvent.People.Count} kişi",
                onLeading: () => Navigation.PopAsync(), trailing: "trash", onTrailing: () => ConfirmDeleteAsync(splitEvent)),
            Ui.Scroll(body),
            Ui.Footer((splitButton, 0)));
    }

    public static Border HintPanel(string text, Color background, Color foreground, Color iconColor)
    {
        var grid = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        grid.Add(new IconView("bulb", 20, iconColor, 2f), 0, 0);
        var label = Ui.Text(text, 13, foreground);
        label.LineHeight = 1.15;
        grid.Add(label, 1, 0);
        return Ui.Panel(grid, background, new Thickness(14, 12), 14);
    }

    private static View BuildHero(SplitEvent splitEvent)
    {
        var amount = new HorizontalStackLayout
        {
            Spacing = 6,
            Margin = new Thickness(0, 4, 0, 0),
            Children =
            {
                new Label { Text = Theme.Money(splitEvent.Total), FontFamily = Theme.MonoBold, FontSize = 32, TextColor = Colors.White, VerticalOptions = LayoutOptions.End },
                new Label { Text = "TL", FontFamily = Theme.SansMedium, FontSize = 16, TextColor = Theme.OnDarkMuted, VerticalOptions = LayoutOptions.End, Margin = new Thickness(0, 0, 0, 6) }
            }
        };
        var average = splitEvent.People.Count == 0 ? 0 : splitEvent.Total / splitEvent.People.Count;
        var footer = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        footer.Add(Ui.AvatarStack(splitEvent.People, 30), 0, 0);
        footer.Add(Ui.Text($"Kişi başı ort. {Theme.Money(average)} TL", 13, Theme.OnDarkSoft), 1, 0);

        return Ui.DarkHero(new VerticalStackLayout
        {
            Spacing = 0,
            Children =
            {
                Ui.Text("Toplam harcama", 13, Theme.OnDarkMuted, medium: true),
                amount,
                new BoxView { HeightRequest = 1, Color = Theme.OnDarkLine, Margin = new Thickness(0, 14, 0, 12) },
                footer
            }
        });
    }

    private View ReceiptRow(SplitEvent splitEvent, SplitReceipt receipt)
    {
        var grid = new Grid
        {
            Padding = new Thickness(16, 12),
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(112))
            }
        };
        grid.Add(Ui.Tile(receipt.Category), 0, 0);

        var payerRow = new HorizontalStackLayout
        {
            Spacing = 6,
            Children =
            {
                Ui.Avatar(receipt.Payer, splitEvent.PersonIndex(receipt.Payer), 18),
                Ui.Caption($"{receipt.Payer} ödedi · {receipt.Items.Count} kalem")
            }
        };
        var info = new VerticalStackLayout
        {
            Spacing = 3,
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Text(receipt.Merchant, 16, medium: true), payerRow }
        };

        var personalCount = receipt.Items.Count(splitEvent.IsPersonal);
        var custom = receipt.Items.FirstOrDefault(i =>
        {
            var count = splitEvent.SharersOf(i).Count;
            return count > 1 && count < splitEvent.People.Count;
        });
        string? flag = personalCount > 0
            ? $"{personalCount} kişisel kalem"
            : custom is not null
                ? $"{custom.Name} · {splitEvent.SharersOf(custom).Count} kişi"
                : null;
        if (flag is not null)
        {
            var badge = Ui.Badge(flag, Theme.WarningStrong, Theme.WarningTint, height: 22);
            badge.Margin = new Thickness(0, 4, 0, 0);
            info.Add(badge);
        }

        grid.Add(info, 1, 0);
        var amount = Ui.Money(receipt.Total);
        amount.HorizontalTextAlignment = TextAlignment.End;
        grid.Add(amount, 2, 0);
        return Ui.OnTap(grid, () => PushAsync(new SplitAssignPage(splitEvent.Id, receipt.Id)));
    }

    private async Task ConfirmDeleteAsync(SplitEvent splitEvent)
    {
        var confirmed = await DisplayAlertAsync("Ortak hesap silinsin mi?",
            $"{splitEvent.Name} ve içindeki {splitEvent.Receipts.Count} fiş silinecek. Bu işlem geri alınamaz.", "Sil", "Vazgeç");
        if (!confirmed)
        {
            return;
        }

        SplitStore.Instance.Delete(splitEvent.Id);
        await Navigation.PopAsync();
    }
}
