using System.IO;
using System.Threading.Tasks;

namespace NexusControl.Core.Interfaces
{
    public interface IBlobStorageService
    {
        /// <summary>Stores the stream and returns an opaque storage key for later retrieval.</summary>
        Task<string> UploadAssetAsync(Stream stream, string fileName, string containerName);

        /// <summary>Opens a previously uploaded asset for reading, or returns null if it no longer exists.</summary>
        Task<Stream?> OpenAssetAsync(string blobUrl);

        Task DeleteAssetAsync(string blobUrl);
    }
}
