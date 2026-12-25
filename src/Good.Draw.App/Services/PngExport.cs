namespace Good.Draw.App.Services;

public enum ExportResult
{
    Done,
    Canceled,
    Failed,
}

/// <summary>Hands one finished PNG to the system's save dialog. The file never contains guides or a player's name.</summary>
public static partial class PngExport
{
    private static string Folder => Path.Combine(FileSystem.Current.CacheDirectory, "exports");

    public static async Task<ExportResult> SaveAsync(ArtSnapshot art, string fileName)
    {
        ArgumentNullException.ThrowIfNull(art);
        var folder = Path.Combine(Folder, Guid.NewGuid().ToString("N"));
        var path = Path.Combine(folder, fileName);
        try
        {
            await Task.Run(() =>
            {
                using var picture = art.Compose();
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(path, Png.EncodeOpaque(picture));
            });
            return await PickAndCopyAsync(path, fileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or InsufficientMemoryException)
        {
            return ExportResult.Failed;
        }
        finally
        {
            CleanUp(folder);
        }
    }

    /// <summary>Removes files left behind when the app was stopped during an export.</summary>
    public static void CleanUp() => CleanUp(Folder);

    private static void CleanUp(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Tried again on the next start.
        }
    }

    private static partial Task<ExportResult> PickAndCopyAsync(string source, string name);
}
