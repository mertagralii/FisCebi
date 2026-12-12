using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class ReceiptDetailPage : AppPage
{
    private readonly Guid receiptId;
    private readonly List<VisualElement> animated = [];

    public ReceiptDetailPage(Guid receiptId)
    {
        this.receiptId = receiptId;
    }

    protected override void OnAppearing()
    {
        var receipt = ReceiptStore.Instance.Find(receiptId);
        if (receipt is null)
        {
            _ = Navigation.PopAsync();
            return;
        }

        Build(receipt);
        base.OnAppearing();
    }

    protected override void OnFirstAppearing() => Motion.Enter(animated);

    private void Build(Receipt receipt)
    {
        animated.Clear();
        var hero = new VerticalStackLayout
        {
            Spacing = 8,
            Children = { Ui.Tile(receipt.Category, 60, 18, 30) }
        };
        var merchant = Ui.Text(receipt.Merchant, 20, medium: true);
        merchant.HorizontalOptions = LayoutOptions.Center;
        merchant.HorizontalTextAlignment = TextAlignment.Center;
        merchant.Margin = new Thickness(0, 6, 0, 0);
        hero.Add(merchant);
        var amount = Ui.Money(receipt.Total, 36, Theme.Primary, bold: true);
        amount.HorizontalOptions = LayoutOptions.Center;
        hero.Add(amount);
        if (receipt.ReadByAi)
        {
            var badge = Ui.Badge("Yapay zekâyla okundu", Theme.Primary, Theme.PrimaryTint, "check");
            badge.HorizontalOptions = LayoutOptions.Center;
            hero.Add(badge);
        }

        var heroCard = Ui.Card(hero, new Thickness(20, 22));

        var info = new VerticalStackLayout { Spacing = 0 };
        var rows = new List<(string Label, string? Icon, string Value)>
        {
            ("Kategori", Theme.CategoryIcon(receipt.Category), receipt.Category),
            ("Tarih", null, Theme.LongDate(receipt.Date, receipt.HasTime))
        };
        if (!string.IsNullOrWhiteSpace(receipt.Payment))
        {
            rows.Add(("Ödeme", receipt.Payment == "Nakit" ? "receipt" : "card", receipt.Payment));
        }

        for (var i = 0; i < rows.Count; i++)
        {
            if (i > 0)
            {
                info.Add(Ui.Divider());
            }

            var (label, icon, value) = rows[i];
            var valueRow = new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center };
            if (icon is not null)
            {
                valueRow.Add(new IconView(icon, 16, label == "Kategori" ? Theme.CategoryColor(receipt.Category) : Theme.TextSecondary));
            }

            valueRow.Add(Ui.Text(value, 15, medium: true));
            var grid = new Grid
            {
                HeightRequest = 44,
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
            };
            grid.Add(Ui.Text(label, 15, Theme.TextSecondary), 0, 0);
            grid.Add(valueRow, 1, 0);
            info.Add(grid);
        }

        var infoCard = Ui.Card(info, new Thickness(16, 4));

        var body = Ui.Stack(14, new Thickness(16, 4, 16, 24));
        body.Add(heroCard);
        body.Add(infoCard);
        animated.Add(heroCard);
        animated.Add(infoCard);

        if (receipt.Items.Count > 0)
        {
            var items = new VerticalStackLayout { Spacing = 0 };
            items.Add(new Label
            {
                Text = $"Kalemler · {receipt.Items.Count}",
                FontSize = 13,
                FontFamily = Theme.SansMedium,
                TextColor = Theme.TextSecondary,
                Margin = new Thickness(0, 0, 0, 4)
            });
            foreach (var item in receipt.Items)
            {
                items.Add(ReceiptForm.ItemLine(item.Name, item.Price));
            }

            var itemsCard = Ui.Card(items, new Thickness(16, 12, 16, 4));
            body.Add(itemsCard);
            animated.Add(itemsCard);
        }

        SetLayout(
            Ui.TopBar("Fiş detayı", onLeading: () => Navigation.PopAsync(), trailing: "edit",
                onTrailing: () => PushAsync(new ReceiptEditPage(receipt.Id))),
            Ui.Scroll(body),
            Ui.Footer(
                (Ui.Button("Sil", "trash", ButtonKind.DangerOutline, () => ConfirmDeleteAsync(receipt)), 124),
                (Ui.Button("Düzenle", "edit", ButtonKind.Primary, () => PushAsync(new ReceiptEditPage(receipt.Id))), 0)));
    }

    private Task ConfirmDeleteAsync(Receipt receipt)
    {
        var title = Ui.Text("Fiş silinsin mi?", 20, medium: true);
        title.HorizontalOptions = LayoutOptions.Center;
        var message = Ui.Text($"{receipt.Merchant} · {Theme.Money(receipt.Total)} TL kaydı silinecek. Bu işlem geri alınamaz.", 15, Theme.TextSecondary);
        message.HorizontalTextAlignment = TextAlignment.Center;
        var icon = Ui.IconTile("trash", Theme.Danger, Theme.DangerTint, 56, 28, 26);

        var buttons = new Grid
        {
            ColumnSpacing = 12,
            Margin = new Thickness(0, 16, 0, 0),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
        };
        buttons.Add(Ui.Button("Vazgeç", null, ButtonKind.Secondary, CloseSheetAsync), 0, 0);
        buttons.Add(Ui.Button("Sil", null, ButtonKind.Danger, async () =>
        {
            ReceiptStore.Instance.Delete(receipt.Id);
            PhotoStore.Delete(receipt.Id);
            await CloseSheetAsync();
            await Navigation.PopAsync();
        }), 1, 0);

        return ShowSheetAsync(new VerticalStackLayout
        {
            Spacing = 8,
            Children = { icon, title, message, buttons }
        });
    }
}
