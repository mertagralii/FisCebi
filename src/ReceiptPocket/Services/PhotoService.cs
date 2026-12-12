using Microsoft.Maui.Graphics.Platform;

namespace ReceiptPocket.Services;

public static class PhotoService
{
    public static async Task<byte[]?> CaptureAsync()
    {
        if (!MediaPicker.Default.IsCaptureSupported)
        {
            return await PickAsync();
        }

        var photo = await MediaPicker.Default.CapturePhotoAsync();
        return photo is null ? null : await PrepareAsync(photo);
    }

    public static async Task<byte[]?> PickAsync()
    {
#pragma warning disable CS0618
        var photo = await MediaPicker.Default.PickPhotoAsync();
#pragma warning restore CS0618
        return photo is null ? null : await PrepareAsync(photo);
    }

    private static async Task<byte[]> PrepareAsync(FileResult photo)
    {
        await using var stream = await photo.OpenReadAsync();
        Microsoft.Maui.Graphics.IImage image = PlatformImage.FromStream(stream);
        if (image.Width > 1568 || image.Height > 1568)
        {
            image = image.Downsize(1568, true);
        }

        using var output = new MemoryStream();
        await image.SaveAsync(output, ImageFormat.Jpeg, 0.85f);
        return output.ToArray();
    }
}
