using System;
using System.IO;
using System.Threading.Tasks;
using BrickController2.PlatformServices.FileSave;
using Foundation;
using Microsoft.Maui.ApplicationModel;
using UIKit;

namespace BrickController2.iOS.PlatformServices.FileSave
{
    public class FileSaveService : IFileSaveService
    {
        public async Task<bool> SaveAsync(string suggestedFilename, string mimeType, byte[] content)
        {
            var viewController = Platform.GetCurrentUIViewController() ?? throw new InvalidOperationException("No current view controller.");

            var tempFilename = Path.Combine(Path.GetTempPath(), suggestedFilename);
            await File.WriteAllBytesAsync(tempFilename, content);

            try
            {
                var url = NSUrl.FromFilename(tempFilename);
                using var picker = OperatingSystem.IsIOSVersionAtLeast(14) ?
                    new UIDocumentPickerViewController(new[] { url }, true) :
                    new UIDocumentPickerViewController(url, UIDocumentPickerMode.ExportToService);

                var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                picker.DidPickDocumentAtUrls += (_, _) => tcs.TrySetResult(true);
                picker.WasCancelled += (_, _) => tcs.TrySetResult(false);

                viewController.PresentViewController(picker, true, null);
                return await tcs.Task;
            }
            finally
            {
                File.Delete(tempFilename);
            }
        }
    }
}
