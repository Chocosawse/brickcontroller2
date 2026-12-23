using System.Threading.Tasks;

namespace BrickController2.PlatformServices.FileSave
{
    public interface IFileSaveService
    {
        /// <summary>Lets the user choose where to save a file.</summary>
        /// <returns>False when the user cancelled.</returns>
        Task<bool> SaveAsync(string suggestedFilename, string mimeType, byte[] content);
    }
}
