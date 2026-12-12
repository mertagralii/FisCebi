namespace ReceiptPocket.Services;

public static class PhotoStore
{
    private static readonly string Folder = Path.Combine(FileSystem.AppDataDirectory, "photos");

    public static string PathFor(Guid receiptId) => Path.Combine(Folder, $"{receiptId:N}.jpg");

    public static bool Exists(Guid receiptId) => File.Exists(PathFor(receiptId));

    public static void Save(Guid receiptId, byte[] jpeg)
    {
        Directory.CreateDirectory(Folder);
        var target = PathFor(receiptId);
        var temp = target + ".tmp";
        File.WriteAllBytes(temp, jpeg);
        File.Move(temp, target, overwrite: true);
    }

    public static void Delete(Guid receiptId)
    {
        var target = PathFor(receiptId);
        if (File.Exists(target))
        {
            File.Delete(target);
        }
    }

    public static void DeleteAll()
    {
        if (Directory.Exists(Folder))
        {
            Directory.Delete(Folder, recursive: true);
        }
    }
}
