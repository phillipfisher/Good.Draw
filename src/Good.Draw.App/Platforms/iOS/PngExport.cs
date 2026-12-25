using Foundation;
using UIKit;

namespace Good.Draw.App.Services;

/// <summary>The Files export sheet. It needs no photo library access.</summary>
public static partial class PngExport
{
    private static async partial Task<ExportResult> PickAndCopyAsync(string source, string name)
    {
        if (Platform.GetCurrentUIViewController() is not { } controller)
        {
            return ExportResult.Failed;
        }

        var result = new TaskCompletionSource<ExportResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var picker = new UIDocumentPickerViewController([NSUrl.FromFilename(source)], asCopy: true);
        picker.DidPickDocumentAtUrls += (_, _) => result.TrySetResult(ExportResult.Done);
        picker.WasCancelled += (_, _) => result.TrySetResult(ExportResult.Canceled);
        controller.PresentViewController(picker, true, null);
        return await result.Task;
    }
}
