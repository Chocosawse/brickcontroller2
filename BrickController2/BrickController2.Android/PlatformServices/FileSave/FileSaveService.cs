using System;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using BrickController2.PlatformServices.FileSave;
using Microsoft.Maui.ApplicationModel;
using Uri = Android.Net.Uri;

namespace BrickController2.Droid.PlatformServices.FileSave
{
    public class FileSaveService : IFileSaveService
    {
        private const int CreateDocumentRequestCode = 0x4253;

        private TaskCompletionSource<Uri?>? _pendingRequest;

        public async Task<bool> SaveAsync(string suggestedFilename, string mimeType, byte[] content)
        {
            var activity = Platform.CurrentActivity ?? throw new InvalidOperationException("No current activity.");

            var intent = new Intent(Intent.ActionCreateDocument);
            intent.AddCategory(Intent.CategoryOpenable);
            intent.SetType(mimeType);
            intent.PutExtra(Intent.ExtraTitle, suggestedFilename);

            _pendingRequest?.TrySetResult(null);
            var request = new TaskCompletionSource<Uri?>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingRequest = request;

            activity.StartActivityForResult(intent, CreateDocumentRequestCode);

            var uri = await request.Task;
            if (uri is null)
            {
                return false;
            }

            // "wt" truncates the file when the user chose to overwrite an existing one
            using var stream = activity.ContentResolver?.OpenOutputStream(uri, "wt") ?? throw new InvalidOperationException("Can not open the file.");
            await stream.WriteAsync(content);
            await stream.FlushAsync();
            return true;
        }

        public void OnActivityResult(int requestCode, Result resultCode, Intent? data)
        {
            if (requestCode == CreateDocumentRequestCode)
            {
                _pendingRequest?.TrySetResult(resultCode == Result.Ok ? data?.Data : null);
                _pendingRequest = null;
            }
        }
    }
}
