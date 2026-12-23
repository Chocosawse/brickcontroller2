using System.Threading.Tasks;

namespace BrickController2.PlatformServices.FileSave
{
    public interface IFileSaveService
    {
        /// <summary>Lets the user choose where to save a JSON file.</summary>
        /// <returns>False when the user cancelled.</returns>
        Task<bool> SaveJsonAsync(string suggestedFilename, byte[] content);
    }
}
