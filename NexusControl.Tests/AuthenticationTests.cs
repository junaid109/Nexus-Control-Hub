using System.Net;

namespace NexusControl.Tests;

public class AuthenticationTests(AdminHubFactory factory) : IClassFixture<AdminHubFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/")]
    [InlineData("/Config")]
    [InlineData("/Assets")]
    [InlineData("/Infrastructure")]
    public async Task Pages_require_login(string url)
    {
        var anonymous = await factory.CreateAnonymousClient().GetAsync(url, Ct);
        Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);
        Assert.Equal("/Account/Login", anonymous.Headers.Location!.AbsolutePath);

        var admin = await factory.CreateAdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url, Ct)).StatusCode);
    }

    [Fact]
    public async Task Hub_requires_login()
    {
        const string negotiate = "/dashboardHub/negotiate?negotiateVersion=1";
        var anonymous = await factory.CreateAnonymousClient().PostAsync(negotiate, null, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var admin = await factory.CreateAdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync(negotiate, null, Ct)).StatusCode);
    }

    [Fact]
    public async Task Wrong_password_is_rejected()
    {
        var client = factory.CreateAnonymousClient();
        var response = await client.PostFormAsync("/Account/Login", "/Account/Login",
            ("username", AdminHubFactory.Username), ("password", "wrong"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Invalid username or password", await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/", Ct)).StatusCode);
    }

    [Theory]
    [InlineData("/Config", "/Config")]
    [InlineData("https://evil.example", "/")]
    [InlineData("//evil.example", "/")]
    public async Task Login_only_redirects_to_local_urls(string returnUrl, string expected)
    {
        var response = await factory.CreateAnonymousClient().PostFormAsync(
            "/Account/Login?returnUrl=" + Uri.EscapeDataString(returnUrl), "/Account/Login",
            ("username", AdminHubFactory.Username), ("password", AdminHubFactory.Password));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(expected, response.Headers.Location!.OriginalString);
    }
}
