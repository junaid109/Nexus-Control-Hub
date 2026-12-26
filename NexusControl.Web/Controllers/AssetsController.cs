using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusControl.Core.Entities;
using NexusControl.Core.Interfaces;
using NexusControl.Infrastructure.Data;

namespace NexusControl.Web.Controllers
{
    public class AssetsController : Controller
    {
        private const string Container = "game-assets";
        private const int MaxAssetTypeLength = 20; // matches GameAsset.AssetType [MaxLength]

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".fbx", ".obj", ".glb", ".gltf",
            ".png", ".jpg", ".jpeg", ".tga",
            ".wav", ".ogg", ".mp3",
            ".json", ".unitypackage", ".bundle", ".assetbundle"
        };

        private readonly ApplicationDbContext _context;
        private readonly IBlobStorageService _blobService;

        public AssetsController(ApplicationDbContext context, IBlobStorageService blobService)
        {
            _context = context;
            _blobService = blobService;
        }

        public async Task<IActionResult> Index()
        {
            var assets = await _context.GameAssets
                .OrderByDescending(a => a.UploadedAt)
                .ToListAsync();
            return View(assets);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile? file, string? assetType)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file selected.");

            var extension = Path.GetExtension(Path.GetFileName(file.FileName));
            if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
                return BadRequest($"File type '{extension}' is not allowed. Allowed: {string.Join(", ", AllowedExtensions.OrderBy(e => e))}.");

            assetType = string.IsNullOrWhiteSpace(assetType) ? "Unknown" : assetType.Trim();
            if (assetType.Length > MaxAssetTypeLength)
                return BadRequest($"Asset type must be at most {MaxAssetTypeLength} characters.");

            // Calculate SHA256 Hash
            string fileHash;
            using (var stream = file.OpenReadStream())
            {
                var hashBytes = await SHA256.HashDataAsync(stream);
                fileHash = Convert.ToHexStringLower(hashBytes);
            }

            // Upload to Blob (Local/Azure)
            string blobUrl;
            using (var stream = file.OpenReadStream())
            {
                blobUrl = await _blobService.UploadAssetAsync(stream, file.FileName, Container);
            }

            // Save Metadata
            var asset = new GameAsset
            {
                AssetType = assetType,
                BlobUrl = blobUrl,
                Hash = fileHash
            };

            _context.GameAssets.Add(asset);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Download(Guid id)
        {
            var asset = await _context.GameAssets.FindAsync(id);
            if (asset == null) return NotFound();

            var stream = await _blobService.OpenAssetAsync(asset.BlobUrl);
            if (stream == null) return NotFound();

            // Always serve as an opaque download so uploaded content can never render in the admin origin.
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(stream, "application/octet-stream", DisplayName(asset.BlobUrl));
        }

        /// <summary>Strips the "{guid}_" prefix the storage service adds, giving back the original file name.</summary>
        private static string DisplayName(string blobUrl)
        {
            var name = Path.GetFileName(blobUrl);
            var underscore = name.IndexOf('_');
            return underscore > 0 ? name[(underscore + 1)..] : name;
        }
    }
}
