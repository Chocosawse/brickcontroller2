using System.IO;
using System.Threading.Tasks;

namespace BrickController2.BusinessLogic
{
    public interface IConfigurationBackupService
    {
        /// <summary>Serializes all creations, sequences and devices.</summary>
        Task<byte[]> SaveAsync();

        /// <summary>Adds the items missing from the current configuration. Existing items are never changed or deleted.</summary>
        /// <exception cref="InvalidDataException">The stream is not a valid configuration. Nothing is added in this case.</exception>
        Task<(int CreationCount, int SequenceCount, int DeviceCount)> LoadAsync(Stream stream);
    }
}
