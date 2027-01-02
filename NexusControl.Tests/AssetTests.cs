using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexusControl.Tests;

public class AssetTests(AdminHubFactory factory) : IClassFixture<AdminHubFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string fileName, byte[] content,
        string assetType = "General", bool withToken = true)
    {
        var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(content), "file", fileName },
            { new StringContent(assetType), "assetType" }
        };
        if (withToken) form.Add(new StringContent(await client.GetTokenAsync("/Assets")), "__RequestVerificationToken");
        return await client.PostAsync("/Assets/Upload", form, Ct);
    }

    [Fact]
    public async Task Uploaded_file_downloads_unchanged_and_only_for_admins()
    {
        var admin = await factory.CreateAdminClientAsync();
        var content = Guid.NewGuid().ToByteArray();
        Assert.Equal(HttpStatusCode.Redirect, (await UploadAsync(admin, "round_trip.fbx", content)).StatusCode);

        var asset = await factory.WithDbAsync(db => db.GameAssets.SingleAsync(a => a.BlobUrl.EndsWith("round_trip.fbx")));
        var url = "/Assets/Download/" + asset.Id;
        var response = await admin.GetAsync(url, Ct);

        Assert.Equal(content, await response.Content.ReadAsByteArrayAsync(Ct));
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("round_trip.fbx", response.Content.Headers.ContentDisposition.FileName);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(HttpStatusCode.Redirect, (await factory.CreateAnonymousClient().GetAsync(url, Ct)).StatusCode);
    }

    [Fact]
    public async Task Upload_without_antiforgery_token_is_rejected()
    {
        var admin = await factory.CreateAdminClientAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync(admin, "a.fbx", [1], withToken: false)).StatusCode);
    }

    [Theory]
    [InlineData("page.html", "General", "is not allowed")]
    [InlineData("noextension", "General", "is not allowed")]
    [InlineData("a.fbx", "this-type-is-far-too-long", "at most 20 characters")]
    public async Task Invalid_uploads_are_rejected(string fileName, string assetType, string message)
    {
        var admin = await factory.CreateAdminClientAsync();
        var response = await UploadAsync(admin, fileName, [1], assetType);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync(Ct));
    }
}
