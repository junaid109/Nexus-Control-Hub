using System.Net;
using System.Text.Json;

namespace NexusControl.Tests;

public class FeatureFlagTests(AdminHubFactory factory) : IClassFixture<AdminHubFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<JsonElement> GetFeaturesAsync(string query = "")
    {
        var json = await factory.CreateAnonymousClient().GetStringAsync("/api/config" + query, Ct);
        return JsonDocument.Parse(json).RootElement.GetProperty("features");
    }

    [Theory]
    [InlineData("")]
    [InlineData("?clientVersion=1.0.0")]
    public async Task Api_returns_enabled_flags_with_rules_as_json(string query)
    {
        var id = Guid.NewGuid().ToString("N");
        await factory.AddFlagAsync("rules." + id, rules: """{"minVersion":"1.0.5"}""");
        await factory.AddFlagAsync("none." + id);
        await factory.AddFlagAsync("off." + id, enabled: false);

        var features = await GetFeaturesAsync(query);

        Assert.Equal("1.0.5", features.GetProperty("rules." + id).GetProperty("minVersion").GetString());
        Assert.Equal(JsonValueKind.Null, features.GetProperty("none." + id).ValueKind);
        Assert.False(features.TryGetProperty("off." + id, out _));
    }

    [Theory]
    [InlineData("{nope", "Rules must be valid JSON")]
    [InlineData("[1]", "Rules must be a JSON object")]
    public async Task Create_rejects_bad_rules(string rules, string message)
    {
        var admin = await factory.CreateAdminClientAsync();
        var response = await admin.PostFormAsync("/Config/Create", "/Config/Create",
            ("Key", "bad.rules"), ("IsEnabled", "true"), ("RulesJson", rules));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync(Ct));
        Assert.False((await GetFeaturesAsync()).TryGetProperty("bad.rules", out _));
    }

    [Fact]
    public async Task Edit_updates_rules_but_never_the_key()
    {
        var flag = await factory.AddFlagAsync("edit.me", rules: """{"v":1}""");
        var admin = await factory.CreateAdminClientAsync();
        var url = "/Config/Edit/" + flag.Id;

        var response = await admin.PostFormAsync(url, url,
            ("Id", flag.Id.ToString()), ("Key", "hacked"), ("IsEnabled", "true"), ("RulesJson", """{"v":2}"""));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var features = await GetFeaturesAsync();
        Assert.Equal(2, features.GetProperty("edit.me").GetProperty("v").GetInt32());
        Assert.False(features.TryGetProperty("hacked", out _));
    }
}
