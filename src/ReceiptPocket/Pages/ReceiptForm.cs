using ReceiptPocket.Controls;
using ReceiptPocket.Models;

namespace ReceiptPocket.Pages;

public sealed class ReceiptForm
{
    private readonly Receipt source;
    private readonly bool editableItems;
    private readonly Entry merchantEntry;
    private readonly Entry totalEntry;
    private readonly DatePicker datePicker;
    private readonly Border merchantBox;
    private readonly Border totalBox;
    private readonly Label merchantError = Ui.ErrorLabel();
    private readonly Label totalError = Ui.ErrorLabel();
    private readonly FlexLayout chipHost = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
    private readonly VerticalStackLayout itemRows = new() { Spacing = 8 };
    private readonly List<(Entry Name, Entry Price)> itemEntries = [];
    private readonly List<View> sections = [];
    private string category;

    public ReceiptForm(Receipt source, bool aiTags, bool editableItems)
    {
        this.source = source;
        this.editableItems = editableItems;
        category = Theme.Categories.Contains(source.Category) ? source.Category : "Diğer";

        merchantEntry = Ui.Entry(source.Merchant, "Ör. Migros");
        merchantBox = Ui.InputBox(merchantEntry);

        totalEntry = Ui.Entry(source.Total > 0 ? Theme.Money(source.Total) : "", "0,00", mono: true, Keyboard.Numeric);
        totalEntry.FontSize = 18;
        totalEntry.TextColor = aiTags ? Theme.Primary : Theme.Text;
        totalBox = Ui.InputBox(totalEntry);

        datePicker = new DatePicker
        {
            Date = source.Date.Date,
            Format = "d MMMM yyyy",
            FontSize = 16,
            FontFamily = Theme.Sans,
            TextColor = Theme.Text,
            VerticalOptions = LayoutOptions.Center
        };
        var dateBox = Ui.InputBox(datePicker, "calendar");

        var row = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(1.25, GridUnitType.Star)),
                new ColumnDefinition(GridLength.Star)
            }
        };
        row.Add(Ui.Field("Tarih", dateBox, aiTags), 0, 0);
        row.Add(Ui.Field("Tutar (TL)", totalBox, aiTags, totalError), 1, 0);

        BuildChips();
        var categoryBlock = new VerticalStackLayout
        {
            Spacing = 0,
            Children = { Ui.FieldLabel("Kategori", false), chipHost }
        };

        var formCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                Ui.Field("Mağaza", merchantBox, aiTags, merchantError),
                row,
                categoryBlock
            }
        }, new Thickness(16, 16, 16, 8));

        sections.Add(formCard);
        if (editableItems)
        {
            foreach (var item in source.Items)
            {
                AddItemRow(item.Name, item.Price > 0 ? Theme.Money(item.Price) : "");
            }

            var addButton = new HorizontalStackLayout
            {
                Spacing = 6,
                HeightRequest = 44,
                Children = { new IconView("plus", 20, Theme.Primary, 2.4f), Ui.Text("Kalem ekle", 15, Theme.Primary, medium: true) }
            };
            Ui.OnTap(addButton, () =>
            {
                var entry = AddItemRow("", "");
                entry.Focus();
            });

            sections.Add(Ui.Card(new VerticalStackLayout
            {
                Spacing = 8,
                Children = { Ui.Text("Kalemler", 13, Theme.TextSecondary, medium: true), itemRows, addButton }
            }, new Thickness(16, 14, 16, 6)));
        }
        else if (source.Items.Count > 0)
        {
            var list = new VerticalStackLayout { Spacing = 0 };
            list.Add(new Label
            {
                Text = $"Kalemler · {source.Items.Count}",
                FontSize = 13,
                FontFamily = Theme.SansMedium,
                TextColor = Theme.TextSecondary,
                Margin = new Thickness(0, 0, 0, 4)
            });
            foreach (var item in source.Items)
            {
                list.Add(ItemLine(item.Name, item.Price));
            }

            sections.Add(Ui.Card(list, new Thickness(16, 12, 16, 4)));
        }
    }

    public IReadOnlyList<View> Sections => sections;

    public static View ItemLine(string name, decimal price)
    {
        var grid = new Grid
        {
            HeightRequest = 42,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        var label = Ui.Text(name, 15);
        label.LineBreakMode = LineBreakMode.TailTruncation;
        var divider = new BoxView { HeightRequest = 1, Color = Theme.Divider, VerticalOptions = LayoutOptions.Start };
        Grid.SetColumnSpan(divider, 2);
        grid.Add(divider);
        grid.Add(label, 0, 0);
        grid.Add(Ui.Money(price, 15, currency: false), 1, 0);
        return grid;
    }

    public bool TryApply(Receipt target)
    {
        var merchant = merchantEntry.Text?.Trim() ?? "";
        var validTotal = Theme.TryParseAmount(totalEntry.Text, out var total) && total > 0;
        Ui.SetError(merchantBox, merchantError, merchant.Length == 0 ? "Mağaza adı gir" : null);
        Ui.SetError(totalBox, totalError, validTotal ? null : "Tutar gir");
        if (merchant.Length == 0 || !validTotal)
        {
            return false;
        }

        var pickedDate = datePicker.Date is DateTime picked ? picked.Date : source.Date.Date;
        target.Merchant = merchant;
        target.Total = total;
        target.Category = category;
        target.Date = source.HasTime ? pickedDate + source.Date.TimeOfDay : pickedDate;
        target.HasTime = source.HasTime;
        if (editableItems)
        {
            target.Items = itemEntries
                .Where(e => !string.IsNullOrWhiteSpace(e.Name.Text))
                .Select(e => new ReceiptItem
                {
                    Name = e.Name.Text!.Trim(),
                    Price = Theme.TryParseAmount(e.Price.Text, out var price) ? price : 0m
                })
                .ToList();
        }

        return true;
    }

    private void BuildChips()
    {
        chipHost.Clear();
        foreach (var name in Theme.Categories)
        {
            var value = name;
            chipHost.Add(Ui.Chip(name, Theme.CategoryIcon(name), Theme.CategoryColor(name), name == category, () =>
            {
                category = value;
                BuildChips();
                return Task.CompletedTask;
            }));
        }
    }

    private Entry AddItemRow(string name, string price)
    {
        var nameEntry = Ui.Entry(name, "Kalem adı");
        nameEntry.FontSize = 15;
        var priceEntry = Ui.Entry(price, "0,00", mono: true, Keyboard.Numeric);
        priceEntry.FontSize = 15;
        priceEntry.HorizontalTextAlignment = TextAlignment.End;
        SemanticProperties.SetDescription(nameEntry, "Kalem adı");
        SemanticProperties.SetDescription(priceEntry, "Kalem tutarı");

        var row = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(96)),
                new ColumnDefinition(new GridLength(40))
            }
        };
        var nameBox = Ui.InputBox(nameEntry, height: 46);
        var priceBox = Ui.InputBox(priceEntry, height: 46);
        priceBox.Padding = new Thickness(10, 0);
        row.Add(nameBox, 0, 0);
        row.Add(priceBox, 1, 0);
        var entryPair = (nameEntry, priceEntry);
        row.Add(Ui.IconButton("trash", () =>
        {
            itemEntries.Remove(entryPair);
            itemRows.Remove(row);
            return Task.CompletedTask;
        }, Theme.TextSecondary, 40, 20), 2, 0);

        itemEntries.Add(entryPair);
        itemRows.Add(row);
        return nameEntry;
    }
}
