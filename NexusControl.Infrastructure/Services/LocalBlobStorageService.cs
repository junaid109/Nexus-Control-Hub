using NexusControl.Core.Interfaces;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace NexusControl.Infrastructure.Services
{
    /// <summary>
    /// Simulates cloud blob storage on the local disk. Files are kept outside wwwroot and are only
    /// reachable through <see cref="OpenAssetAsync"/>, never as static files.
    /// Storage keys have the form "{container}/{guid}_{fileName}".
    /// </summary>
    public class LocalBlobStorageService : IBlobStorageService
    {
        private const string LegacyUrlPrefix = "/uploads/";
        private readonly string _rootPath;

        public LocalBlobStorageService(string rootPath)
        {
            _rootPath = Path.GetFullPath(rootPath);
        }

        public async Task<string> UploadAssetAsync(Stream stream, string fileName, string containerName)
        {
            var safeContainer = SanitizeSegment(containerName);
            var safeFileName = SanitizeSegment(Path.GetFileName(fileName));

            var containerPath = ResolveInsideRoot(safeContainer);
            Directory.CreateDirectory(containerPath);

            var uniqueFileName = $"{Guid.NewGuid():N}_{safeFileName}";
            var filePath = ResolveInsideRoot(Path.Combine(safeContainer, uniqueFileName));

            await using (var fileStream = new FileStream(filePath, FileMode.CreateNew))
            {
                await stream.CopyToAsync(fileStream);
            }

            return $"{safeContainer}/{uniqueFileName}";
        }

        public Task<Stream?> OpenAssetAsync(string blobUrl)
        {
            var path = TryResolveKey(blobUrl);
            if (path == null || !File.Exists(path))
                return Task.FromResult<Stream?>(null);

            Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            return Task.FromResult<Stream?>(stream);
        }

        public Task DeleteAssetAsync(string blobUrl)
        {
            var path = TryResolveKey(blobUrl);
            if (path != null && File.Exists(path))
                File.Delete(path);
            return Task.CompletedTask;
        }

        private string? TryResolveKey(string blobUrl)
        {
            if (string.IsNullOrWhiteSpace(blobUrl)) return null;

            // Rows created before storage moved out of wwwroot stored "/uploads/{container}/{file}".
            var key = blobUrl.StartsWith(LegacyUrlPrefix, StringComparison.OrdinalIgnoreCase)
                ? blobUrl.Substring(LegacyUrlPrefix.Length)
                : blobUrl;

            try
            {
                return ResolveInsideRoot(key);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        /// <summary>Combines a relative path with the storage root and rejects anything that escapes it.</summary>
        private string ResolveInsideRoot(string relativePath)
        {
            var full = Path.GetFullPath(Path.Combine(_rootPath, relativePath));
            var rootWithSep = _rootPath.EndsWith(Path.DirectorySeparatorChar) ? _rootPath : _rootPath + Path.DirectorySeparatorChar;
            if (!full.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Path escapes the storage root.");
            return full;
        }

        private static string SanitizeSegment(string value)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = new string(value.Select(c => invalid.Contains(c) || c == '/' || c == '\\' ? '_' : c).ToArray()).Trim(' ', '.');
            if (string.IsNullOrEmpty(cleaned)) cleaned = "file";
            return cleaned.Length > 100 ? cleaned.Substring(cleaned.Length - 100) : cleaned;
        }
    }
}
