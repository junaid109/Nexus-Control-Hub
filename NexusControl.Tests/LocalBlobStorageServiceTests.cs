using System.Text;
using NexusControl.Infrastructure.Services;

namespace NexusControl.Tests;

public sealed class LocalBlobStorageServiceTests : IDisposable
{
    private readonly string _parent = Path.Combine(Path.GetTempPath(), "nexus-tests", Guid.NewGuid().ToString("N"));
    private readonly string _root;
    private readonly LocalBlobStorageService _storage;

    public LocalBlobStorageServiceTests()
    {
        _root = Path.Combine(_parent, "uploads");
        Directory.CreateDirectory(_root);
        _storage = new LocalBlobStorageService(_root);
    }

    public void Dispose() => Directory.Delete(_parent, recursive: true);

    private static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));

    [Theory]
    [InlineData("../../evil.fbx", "assets")]
    [InlineData(@"..\..\evil.fbx", "assets")]
    [InlineData("evil.fbx", "../..")]
    [InlineData("..", "assets")]
    public async Task Upload_never_writes_outside_the_root(string fileName, string container)
    {
        await _storage.UploadAssetAsync(Content("x"), fileName, container);

        var file = Assert.Single(Directory.GetFiles(_parent, "*", SearchOption.AllDirectories));
        Assert.StartsWith(_root + Path.DirectorySeparatorChar, file);
    }

    [Theory]
    [InlineData("../secret.txt")]
    [InlineData("/uploads/../secret.txt")]
    [InlineData("")]
    public async Task Keys_outside_the_root_cannot_be_opened_or_deleted(string key)
    {
        var secret = Path.Combine(_parent, "secret.txt");
        await File.WriteAllTextAsync(secret, "secret", TestContext.Current.CancellationToken);

        Assert.Null(await _storage.OpenAssetAsync(key));
        await _storage.DeleteAssetAsync(key);
        Assert.True(File.Exists(secret));
    }

    [Fact]
    public async Task Deleted_asset_can_no_longer_be_opened()
    {
        var key = await _storage.UploadAssetAsync(Content("hello"), "a.json", "assets");
        await using (var stream = await _storage.OpenAssetAsync(key))
            Assert.Equal("hello", await new StreamReader(stream!).ReadToEndAsync(TestContext.Current.CancellationToken));

        await _storage.DeleteAssetAsync(key);
        Assert.Null(await _storage.OpenAssetAsync(key));
    }
}
