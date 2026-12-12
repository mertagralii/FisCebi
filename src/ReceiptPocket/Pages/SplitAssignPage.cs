using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class SplitAssignPage : AppPage
{
    private readonly Guid eventId;
    private Guid receiptId;
    private bool animateNext = true;

    public SplitAssignPage(Guid eventId, Guid receiptId)
    {
        this.eventId = eventId;
        this.receiptId = receiptId;
    }

    protected override void OnAppearing()
    {
        Render();
        base.OnAppearing();
    }

    private SplitEvent? Event => SplitStore.Instance.Find(eventId);

    private void Render()
    {
        var splitEvent = Event;
        var receipt = splitEvent?.Receipts.FirstOrDefault(r => r.Id == receiptId) ?? splitEvent?.Receipts.FirstOrDefault();
        if (splitEvent is null || receipt is null)
        {
            _ = Navigation.PopAsync();
            return;
        }

        receiptId = receipt.Id;
        var animated = new List<VisualElement>();

        var tabs = new HorizontalStackLayout { Spacing = 8, Padding = new Thickness(16, 0, 16, 10) };
        Border? selectedTab = null;
        foreach (var item in splitEvent.Receipts)
        {
            var selected = item.Id == receipt.Id;
            var tab = new Border
            {
                HeightRequest = 36,
                Padding = new Thickness(14, 0),
                BackgroundColor = selected ? Theme.Text : Theme.Surface,
                Stroke = selected ? null : new SolidColorBrush(Theme.InputBorder),
                StrokeThickness = selected ? 0 : 1,
                StrokeShape = Ui.Rounded(18),
                Content = Ui.Text($"{item.Merchant} · {item.Payer}", 14, selected ? Theme.Surface : Theme.Text, medium: true)
            };
            var id = item.Id;
            Ui.OnTap(tab, () =>
            {
                if (receiptId != id)
                {
                    receiptId = id;
                    animateNext = true;
                    Render();
                }
            }, pressEffect: false);
            tabs.Add(tab);
            if (selected)
            {
                selectedTab = tab;
            }
        }

        var body = Ui.Stack(14, new Thickness(16, 4, 16, 24));

        var payerGrid = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        payerGrid.Add(Ui.Text("Ödeyen", 14, Theme.TextSecondary), 0, 0);
        var payerChip = PersonChip(splitEvent, receipt.Payer);
        payerChip.HorizontalOptions = LayoutOptions.Start;
        Ui.OnTap(payerChip, () => ChangePayerAsync(splitEvent, receipt));
        payerGrid.Add(payerChip, 1, 0);
        payerGrid.Add(Ui.Money(receipt.Total, 16, bold: true), 2, 0);
        var payerCard = Ui.Card(payerGrid, new Thickness(16, 10));
        body.Add(payerCard);
        animated.Add(payerCard);

        var aiItems = receipt.Items.Where(i => i.AiSuggested && splitEvent.IsPersonal(i)).Select(i => i.Name).ToList();
        if (aiItems.Count > 0)
        {
            var names = aiItems.Count == 1 ? aiItems[0] : string.Join(", ", aiItems.Take(aiItems.Count - 1)) + " ve " + aiItems[^1];
            var hint = SplitEventPage.HintPanel(
                $"{names} kalemlerini kişisel olarak işaretledim ve ödeyene yazdım. Yanlışsa kişiyi değiştir.",
                Theme.WarningTint, Theme.WarningText, Theme.WarningIcon);
            body.Add(hint);
            animated.Add(hint);
        }

        var personal = receipt.Items.Where(splitEvent.IsPersonal).ToList();
        var shared = receipt.Items.Where(i => !splitEvent.IsPersonal(i)).ToList();

        if (personal.Count > 0)
        {
            var card = ItemsCard(splitEvent, "Kişisel", personal);
            body.Add(card);
            animated.Add(card);
        }

        if (shared.Count > 0)
        {
            var card = ItemsCard(splitEvent, "Ortak", shared);
            body.Add(card);
            animated.Add(card);
        }

        var help = Ui.Caption("Bir kalemi kimlerin paylaştığını değiştirmek için sağdaki kişi etiketine dokun.");
        help.HorizontalTextAlignment = TextAlignment.Center;
        help.Margin = new Thickness(12, 0);
        body.Add(help);

        var content = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        var tabScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = tabs
        };
        if (selectedTab is not null && splitEvent.Receipts[0].Id != receipt.Id)
        {
            var target = selectedTab;
            var scrolled = false;
            target.SizeChanged += (_, _) =>
            {
                if (scrolled || target.Width <= 0)
                {
                    return;
                }

                scrolled = true;
                Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(50),
                    () => _ = tabScroll.ScrollToAsync(target, ScrollToPosition.MakeVisible, true));
            };
        }

        content.Add(tabScroll, 0, 0);
        content.Add(Ui.Scroll(body), 0, 1);

        SetLayout(
            Ui.TopBar("Kalemleri ayır", "Ortak mı, kişisel mi?", onLeading: () => Navigation.PopAsync(),
                trailing: "trash", onTrailing: () => ConfirmDeleteAsync(splitEvent, receipt)),
            content,
            Ui.Footer((Ui.Button("Onayla", "check", ButtonKind.Primary, () => Navigation.PopAsync()), 0)));

        if (animateNext)
        {
            animateNext = false;
            Motion.Enter(animated, 50);
        }
    }

    private Border ItemsCard(SplitEvent splitEvent, string title, IReadOnlyList<SplitItem> items)
    {
        var stack = new VerticalStackLayout { Spacing = 0 };
        var header = new Grid
        {
            Margin = new Thickness(0, 0, 0, 6),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        header.Add(Ui.Text(title, 15, medium: true), 0, 0);
        header.Add(Ui.Money(items.Sum(i => i.Price), 14, Theme.TextSecondary), 1, 0);
        stack.Add(header);

        foreach (var item in items)
        {
            stack.Add(ItemRow(splitEvent, item));
        }

        return Ui.Card(stack, new Thickness(16, 12, 16, 4));
    }

    private View ItemRow(SplitEvent splitEvent, SplitItem item)
    {
        var grid = new Grid
        {
            MinimumHeightRequest = 58,
            Padding = new Thickness(0, 8),
            ColumnSpacing = 10,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        var divider = new BoxView { HeightRequest = 1, Color = Theme.Divider, VerticalOptions = LayoutOptions.Start, Margin = new Thickness(0, -8, 0, 0) };
        Grid.SetColumnSpan(divider, 2);
        grid.Add(divider);

        var nameRow = new HorizontalStackLayout { Spacing = 6 };
        var name = Ui.Text(item.Name, 15, medium: true);
        name.LineBreakMode = LineBreakMode.TailTruncation;
        name.MaximumWidthRequest = 170;
        nameRow.Add(name);
        if (item.AiSuggested)
        {
            nameRow.Add(Ui.AiTag("AI önerisi"));
        }

        var price = Ui.Money(item.Price, 13, Theme.TextSecondary);
        price.HorizontalOptions = LayoutOptions.Start;
        grid.Add(new VerticalStackLayout { Spacing = 3, VerticalOptions = LayoutOptions.Center, Children = { nameRow, price } }, 0, 0);

        var sharers = splitEvent.SharersOf(item);
        View chip;
        if (sharers.Count == 1)
        {
            chip = PersonChip(splitEvent, sharers[0]);
        }
        else
        {
            chip = Ui.Badge(sharers.Count == splitEvent.People.Count ? $"Herkes · {sharers.Count}" : $"{sharers.Count} kişi",
                Theme.NeutralIcon, Theme.NeutralTint, "users", 30);
        }

        chip.VerticalOptions = LayoutOptions.Center;
        grid.Add(Ui.OnTap(new ContentView { Content = chip, VerticalOptions = LayoutOptions.Center }, () => ShowShareSheetAsync(splitEvent, item)), 1, 0);
        return grid;
    }

    private static Border PersonChip(SplitEvent splitEvent, string name) => new()
    {
        HeightRequest = 34,
        Padding = new Thickness(4, 0, 8, 0),
        BackgroundColor = Theme.Surface,
        Stroke = new SolidColorBrush(Theme.InputBorder),
        StrokeThickness = 1,
        StrokeShape = Ui.Rounded(17),
        Content = new HorizontalStackLayout
        {
            Spacing = 6,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                Ui.Avatar(name, splitEvent.PersonIndex(name), 26),
                Ui.Text(name, 13, medium: true),
                new IconView("chevD", 14)
            }
        }
    };

    private async Task ChangePayerAsync(SplitEvent splitEvent, SplitReceipt receipt)
    {
        var choice = await DisplayActionSheetAsync("Bu fişi kim ödedi?", "Vazgeç", null, splitEvent.People.ToArray());
        if (choice is null || !splitEvent.People.Contains(choice) || choice == receipt.Payer)
        {
            return;
        }

        var previousPayer = receipt.Payer;
        foreach (var item in receipt.Items.Where(i => i.AiSuggested && i.SharedBy.Count == 1 && i.SharedBy[0] == previousPayer))
        {
            item.SharedBy = [choice];
        }

        receipt.Payer = choice;
        splitEvent.Calculated = false;
        SplitStore.Instance.Save();
        Render();
    }

    private Task ShowShareSheetAsync(SplitEvent splitEvent, SplitItem item)
    {
        var selected = new HashSet<string>(splitEvent.SharersOf(item));
        var summaryLabel = Ui.Text("", 14, Theme.PrimaryStrongText, medium: true);
        var perPerson = Ui.MonoText("", 18, Theme.Primary, bold: true);
        Border? saveButton = null;

        void UpdateSummary()
        {
            summaryLabel.Text = selected.Count == 1 ? "Kişisel · tek kişi ödüyor" : $"{selected.Count} kişi · kişi başı";
            perPerson.Text = selected.Count == 0 ? "-" : $"{Theme.Money(Math.Round(item.Price / selected.Count, 2))} TL";
            if (saveButton is not null)
            {
                saveButton.IsEnabled = selected.Count > 0;
            }
        }

        var list = new VerticalStackLayout { Spacing = 0, Margin = new Thickness(0, 10, 0, 0) };
        for (var i = 0; i < splitEvent.People.Count; i++)
        {
            var name = splitEvent.People[i];
            var box = new Border
            {
                WidthRequest = 26,
                HeightRequest = 26,
                StrokeShape = Ui.Rounded(8)
            };

            void Paint()
            {
                var on = selected.Contains(name);
                box.BackgroundColor = on ? Theme.Primary : Theme.Surface;
                box.Stroke = new SolidColorBrush(on ? Theme.Primary : Theme.CheckboxBorder);
                box.StrokeThickness = on ? 0 : 2;
                box.Content = on ? new IconView("check", 16, Colors.White, 3f) : null;
            }

            Paint();
            var row = new Grid
            {
                HeightRequest = 52,
                ColumnSpacing = 12,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            if (i > 0)
            {
                var divider = new BoxView { HeightRequest = 1, Color = Theme.Divider, VerticalOptions = LayoutOptions.Start };
                Grid.SetColumnSpan(divider, 3);
                row.Add(divider);
            }

            row.Add(Ui.Avatar(name, i, 34), 0, 0);
            row.Add(Ui.Text(name, 15, medium: true), 1, 0);
            row.Add(box, 2, 0);
            SemanticProperties.SetDescription(row, name);
            Ui.OnTap(row, () =>
            {
                if (!selected.Remove(name))
                {
                    selected.Add(name);
                }

                Paint();
                UpdateSummary();
                _ = Motion.Pop(box, 220);
            }, pressEffect: false);
            list.Add(row);
        }

        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        var titleLabel = Ui.Text(item.Name, 20, medium: true);
        titleLabel.LineBreakMode = LineBreakMode.TailTruncation;
        header.Add(new VerticalStackLayout { Spacing = 2, Children = { titleLabel, Ui.Caption("Kimler paylaşıyor?") } }, 0, 0);
        header.Add(Ui.Money(item.Price, 18, bold: true), 1, 0);

        var summaryGrid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        summaryGrid.Add(summaryLabel, 0, 0);
        summaryGrid.Add(perPerson, 1, 0);
        var summary = Ui.Panel(summaryGrid, Theme.PrimaryTint, new Thickness(14, 12), 14);
        summary.Margin = new Thickness(0, 12, 0, 16);

        saveButton = Ui.Button("Kaydet", null, ButtonKind.Primary, async () =>
        {
            if (selected.Count == 0)
            {
                return;
            }

            item.SharedBy = selected.Count == splitEvent.People.Count
                ? []
                : splitEvent.People.Where(selected.Contains).ToList();
            item.AiSuggested = false;
            splitEvent.Calculated = false;
            SplitStore.Instance.Save();
            await CloseSheetAsync();
            Render();
        });
        UpdateSummary();

        return ShowSheetAsync(new VerticalStackLayout
        {
            Spacing = 0,
            Children = { header, list, summary, saveButton }
        });
    }

    private async Task ConfirmDeleteAsync(SplitEvent splitEvent, SplitReceipt receipt)
    {
        var confirmed = await DisplayAlertAsync("Fiş silinsin mi?",
            $"{receipt.Merchant} · {Theme.Money(receipt.Total)} TL bu ortak hesaptan çıkarılacak.", "Sil", "Vazgeç");
        if (!confirmed)
        {
            return;
        }

        splitEvent.Receipts.Remove(receipt);
        splitEvent.Calculated = false;
        SplitStore.Instance.Save();
        if (splitEvent.Receipts.Count == 0)
        {
            await Navigation.PopAsync();
            return;
        }

        receiptId = splitEvent.Receipts[0].Id;
        animateNext = true;
        Render();
    }
}
