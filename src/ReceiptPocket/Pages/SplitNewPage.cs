using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class SplitNewPage : AppPage
{
    private readonly Entry nameEntry = Ui.Entry("", "Ör. Mangal · Belgrad Ormanı");
    private readonly Border nameBox;
    private readonly Label nameError = Ui.ErrorLabel();
    private readonly DatePicker datePicker = new()
    {
        Date = DateTime.Today,
        Format = "d MMMM yyyy",
        FontSize = 16,
        FontFamily = Theme.Sans,
        TextColor = Theme.Text,
        VerticalOptions = LayoutOptions.Center
    };
    private readonly Entry personEntry = Ui.Entry("", "İsim yaz");
    private readonly VerticalStackLayout peopleList = new() { Spacing = 0 };
    private readonly Label peopleTitle = Ui.Text("", 13, Theme.TextSecondary, medium: true);
    private readonly Label peopleError = Ui.ErrorLabel();
    private readonly List<string> people = [AppState.UserName];

    public SplitNewPage()
    {
        nameBox = Ui.InputBox(nameEntry);
        var details = Ui.Card(new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                Ui.Field("Etkinlik adı", nameBox, error: nameError),
                Ui.Field("Tarih", Ui.InputBox(datePicker, "calendar"))
            }
        });

        personEntry.ReturnType = ReturnType.Done;
        personEntry.Completed += (_, _) => AddPerson();
        var addRow = new Grid
        {
            ColumnSpacing = 8,
            Margin = new Thickness(0, 10, 0, 4),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        addRow.Add(Ui.InputBox(personEntry, height: 46), 0, 0);
        var addButton = Ui.Button("Ekle", "userplus", ButtonKind.Secondary, () =>
        {
            AddPerson();
            return Task.CompletedTask;
        }, 46);
        addRow.Add(addButton, 1, 0);

        var participants = Ui.Card(new VerticalStackLayout
        {
            Spacing = 0,
            Children = { peopleTitle, addRow, peopleError, peopleList }
        }, new Thickness(16, 12, 16, 8));

        var body = Ui.Stack(14, new Thickness(16, 4, 16, 24));
        body.Add(details);
        body.Add(participants);
        RenderPeople();

        SetLayout(
            Ui.TopBar("Yeni ortak hesap", leading: "close", onLeading: () => Navigation.PopAsync()),
            Ui.Scroll(body),
            Ui.Footer((Ui.Button("Oluştur", null, ButtonKind.Primary, CreateAsync), 0)));

        Motion.Enter([details, participants]);
    }

    private void AddPerson()
    {
        var name = personEntry.Text?.Trim() ?? "";
        if (name.Length == 0)
        {
            return;
        }

        if (people.Contains(name, StringComparer.CurrentCultureIgnoreCase))
        {
            peopleError.Text = "Bu isim zaten listede.";
            peopleError.IsVisible = true;
            return;
        }

        people.Add(name);
        personEntry.Text = "";
        peopleError.IsVisible = false;
        RenderPeople();
        if (peopleList.Children.LastOrDefault() is VisualElement added)
        {
            Motion.Enter([added]);
        }
    }

    private void RenderPeople()
    {
        peopleTitle.Text = $"Katılımcılar · {people.Count}";
        peopleList.Clear();
        for (var i = 0; i < people.Count; i++)
        {
            var name = people[i];
            if (i > 0)
            {
                peopleList.Add(Ui.Divider());
            }

            var row = new Grid
            {
                HeightRequest = 54,
                ColumnSpacing = 12,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            row.Add(Ui.Avatar(name, i), 0, 0);
            row.Add(Ui.Text(i == 0 ? $"{name} (sen)" : name, 15, medium: true), 1, 0);
            if (i > 0)
            {
                var removeButton = Ui.IconButton("close", () =>
                {
                    people.Remove(name);
                    RenderPeople();
                    return Task.CompletedTask;
                }, Theme.TextSecondary, 40, 18);
                SemanticProperties.SetDescription(removeButton, $"{name} kişisini çıkar");
                row.Add(removeButton, 2, 0);
            }

            peopleList.Add(row);
        }
    }

    private async Task CreateAsync()
    {
        AddPerson();
        var name = nameEntry.Text?.Trim() ?? "";
        Ui.SetError(nameBox, nameError, name.Length == 0 ? "Etkinlik adı gir" : null);
        if (people.Count < 2)
        {
            peopleError.Text = "En az bir kişi daha ekle.";
            peopleError.IsVisible = true;
        }

        if (name.Length == 0 || people.Count < 2)
        {
            return;
        }

        var splitEvent = new SplitEvent
        {
            Name = name,
            Date = datePicker.Date is DateTime picked ? picked.Date : DateTime.Today,
            People = people.ToList()
        };
        SplitStore.Instance.Add(splitEvent);
        await ReplaceWithAsync(new SplitEventPage(splitEvent.Id));
    }
}
