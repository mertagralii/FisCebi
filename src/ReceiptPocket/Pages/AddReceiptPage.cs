using System.Globalization;
using Microsoft.Maui.Graphics.Platform;
using ReceiptPocket.Models;
using ReceiptPocket.Services;
using IImage = Microsoft.Maui.Graphics.IImage;

namespace ReceiptPocket.Pages;

public sealed class AddReceiptPage : ContentPage
{
    private readonly Image preview = new() { HeightRequest = 220, Aspect = Aspect.AspectFit, IsVisible = false };
    private readonly ActivityIndicator spinner = new() { Color = Theme.Primary, IsRunning = false, IsVisible = false };
    private readonly Label status = new() { FontSize = 14, TextColor = Theme.TextSecondary, HorizontalTextAlignment = TextAlignment.Center };
    private readonly Entry merchantEntry = new() { Placeholder = "Migros" };
    private readonly DatePicker datePicker = new() { Format = "d MMMM yyyy" };
    private readonly Entry totalEntry = new() { Placeholder = "0,00", Keyboard = Keyboard.Numeric, FontFamily = Theme.MonoFont };
    private readonly Picker categoryPicker = new() { Title = "Kategori seç" };
    private readonly VerticalStackLayout itemsLayout = new() { Spacing = 6 };
    private readonly VerticalStackLayout form;
    private Receipt? draft;

    public AddReceiptPage()
    {
        Title = "Fiş ekle";
        BackgroundColor = Theme.Surface;

        foreach (var category in Theme.Categories)
        {
            categoryPicker.Items.Add(category);
        }

        var cameraButton = Theme.PrimaryButton("Fotoğraf çek");
        cameraButton.Clicked += async (_, _) => await CaptureAsync(fromCamera: true);

        var galleryButton = Theme.SecondaryButton("Galeriden seç");
        galleryButton.Clicked += async (_, _) => await CaptureAsync(fromCamera: false);

        var saveButton = Theme.PrimaryButton("Kaydet");
        saveButton.Clicked += async (_, _) => await SaveAsync();

        form = new VerticalStackLayout
        {
            Spacing = 14,
            IsVisible = false,
            Children =
            {
                Field("Mağaza", merchantEntry),
                Field("Tarih", datePicker),
                Field("Tutar (TL)", totalEntry),
                Field("Kategori", categoryPicker),
                Field("Kalemler", itemsLayout),
                saveButton
            }
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20, 16, 20, 32),
                Spacing = 16,
                Children =
                {
                    new Label
                    {
                        Text = "Fişin fotoğrafını çek; yapay zekâ mağaza, tarih, tutar ve kategoriyi senin için doldursun.",
                        FontSize = 15,
                        TextColor = Theme.TextSecondary
                    },
                    ButtonRow(cameraButton, galleryButton),
                    preview,
                    spinner,
                    status,
                    form
                }
            }
        };
    }

    private static Grid ButtonRow(View left, View right)
    {
        var grid = new Grid { ColumnSpacing = 12 };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.Add(left, 0, 0);
        grid.Add(right, 1, 0);
        return grid;
    }

    private static View Field(string label, View input) => new VerticalStackLayout
    {
        Spacing = 4,
        Children = { new Label { Text = label, FontSize = 13, FontFamily = Theme.MediumFont, TextColor = Theme.TextSecondary }, input }
    };

    private async Task CaptureAsync(bool fromCamera)
    {
        try
        {
            FileResult? photo;
            if (fromCamera && MediaPicker.Default.IsCaptureSupported)
            {
                photo = await MediaPicker.Default.CapturePhotoAsync();
            }
            else
            {
                photo = await MediaPicker.Default.PickPhotoAsync();
            }

            if (photo is null)
            {
                return;
            }

            var bytes = await PrepareImageAsync(photo);
            preview.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
            preview.IsVisible = true;
            form.IsVisible = false;

            SetBusy(true, "Yapay zekâ fişi okuyor…");
            var analyzer = await AnalyzerProvider.GetAsync();
            draft = await analyzer.ReadReceiptAsync(bytes);
            Fill(draft);
            SetBusy(false, analyzer.IsLive
                ? "Fiş okundu. Bilgileri kontrol edip kaydet."
                : "Fiş okundu (demo modu). Bilgileri kontrol edip kaydet.");
            form.IsVisible = true;
        }
        catch (Exception ex)
        {
            SetBusy(false, "");
            await DisplayAlertAsync("Fiş okunamadı", ex.Message, "Tamam");
        }
    }

    private static async Task<byte[]> PrepareImageAsync(FileResult photo)
    {
        await using var stream = await photo.OpenReadAsync();
        IImage image = PlatformImage.FromStream(stream);
        if (image.Width > 1568 || image.Height > 1568)
        {
            image = image.Downsize(1568, true);
        }

        using var output = new MemoryStream();
        await image.SaveAsync(output, ImageFormat.Jpeg, 0.85f);
        return output.ToArray();
    }

    private void Fill(Receipt receipt)
    {
        merchantEntry.Text = receipt.Merchant;
        datePicker.Date = receipt.Date;
        totalEntry.Text = receipt.Total.ToString("0.00", Theme.Culture);
        categoryPicker.SelectedItem = receipt.Category;

        itemsLayout.Children.Clear();
        foreach (var item in receipt.Items)
        {
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            row.Add(new Label { Text = item.Name, FontSize = 14, TextColor = Theme.Text }, 0, 0);
            row.Add(new Label { Text = Theme.Money(item.Price), FontSize = 14, FontFamily = Theme.MonoFont, TextColor = Theme.Text }, 1, 0);
            itemsLayout.Children.Add(row);
        }

        if (receipt.Items.Count == 0)
        {
            itemsLayout.Children.Add(Theme.Caption("Kalem okunamadı."));
        }
    }

    private void SetBusy(bool busy, string message)
    {
        spinner.IsRunning = busy;
        spinner.IsVisible = busy;
        status.Text = message;
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(merchantEntry.Text))
        {
            await DisplayAlertAsync("Eksik bilgi", "Mağaza adını gir.", "Tamam");
            return;
        }

        if (!decimal.TryParse(totalEntry.Text, NumberStyles.Number, Theme.Culture, out var total) || total <= 0)
        {
            await DisplayAlertAsync("Eksik bilgi", "Geçerli bir tutar gir.", "Tamam");
            return;
        }

        var receipt = new Receipt
        {
            Merchant = merchantEntry.Text.Trim(),
            Date = datePicker.Date is DateTime pickedDate ? pickedDate : DateTime.Today,
            Total = total,
            Category = categoryPicker.SelectedItem as string ?? "Diğer",
            Items = draft?.Items ?? []
        };

        ReceiptStore.Instance.Add(receipt);
        await Navigation.PopAsync();
    }
}
