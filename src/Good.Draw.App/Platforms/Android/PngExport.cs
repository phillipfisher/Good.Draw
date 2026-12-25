using Android.App;
using Android.Content;
using Android.Provider;

namespace Good.Draw.App.Services;

/// <summary>The system's "create document" screen. It needs no permission.</summary>
public static partial class PngExport
{
    private const int RequestCode = 4711;
    private static TaskCompletionSource<Android.Net.Uri?>? _pending;

    private static async partial Task<ExportResult> PickAndCopyAsync(string source, string name)
    {
        if (Platform.CurrentActivity is not { } activity)
        {
            return ExportResult.Failed;
        }

        var intent = new Intent(Intent.ActionCreateDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("image/png");
        intent.PutExtra(Intent.ExtraTitle, name);
        _pending?.TrySetResult(null);
        var picked = _pending = new TaskCompletionSource<Android.Net.Uri?>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            activity.StartActivityForResult(intent, RequestCode);
        }
        catch (ActivityNotFoundException)
        {
            return ExportResult.Failed;
        }

        if (await picked.Task is not { } uri)
        {
            return ExportResult.Canceled;
        }

        var resolver = Platform.AppContext.ContentResolver!;
        try
        {
            await using var target = resolver.OpenOutputStream(uri, "wt") ?? throw new IOException("The file cannot be written.");
            await using var file = File.OpenRead(source);
            await file.CopyToAsync(target);
            return ExportResult.Done;
        }
        catch (Exception ex) when (ex is IOException or Java.Lang.Exception or UnauthorizedAccessException)
        {
            try
            {
                DocumentsContract.DeleteDocument(resolver, uri);
            }
            catch (Java.Lang.Exception)
            {
            }

            return ExportResult.Failed;
        }
    }

    internal static void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        if (requestCode == RequestCode)
        {
            _pending?.TrySetResult(resultCode == Result.Ok ? data?.Data : null);
            _pending = null;
        }
    }
}
