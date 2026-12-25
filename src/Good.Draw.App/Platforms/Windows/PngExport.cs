using Windows.Storage;
using Windows.Storage.Pickers;

namespace Good.Draw.App.Services;

/// <summary>The normal Windows save dialog.</summary>
public static partial class PngExport
{
    private static async partial Task<ExportResult> PickAndCopyAsync(string source, string name)
    {
        try
        {
            if (Application.Current?.Windows is not [{ Handler.PlatformView: MauiWinUIWindow window }, ..])
            {
                return ExportResult.Failed;
            }

            var picker = new FileSavePicker { SuggestedStartLocation = PickerLocationId.PicturesLibrary, SuggestedFileName = Path.GetFileNameWithoutExtension(name) };
            picker.FileTypeChoices.Add("PNG", [".png"]);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, window.WindowHandle);
            if (await picker.PickSaveFileAsync() is not { } target)
            {
                return ExportResult.Canceled;
            }

            await using var file = File.OpenRead(source);
            await using var stream = (await target.OpenAsync(FileAccessMode.ReadWrite)).AsStreamForWrite();
            stream.SetLength(0);
            await file.CopyToAsync(stream);
            await stream.FlushAsync();
            return ExportResult.Done;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            return ExportResult.Failed;
        }
    }
}
