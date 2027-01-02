using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NexusControl.Core.Entities;
using NexusControl.Core.Interfaces;
using NexusControl.Infrastructure.Data;
using NexusControl.Infrastructure.Services;

namespace NexusControl.Tests;

/// <summary>
/// Hosts the real app with an in-memory database and a temporary upload folder.
/// The in-memory provider doesn't enforce unique indexes or jsonb, so those need a real Postgres.
/// </summary>
public class AdminHubFactory : WebApplicationFactory<Program>
{
    public const string Username = "test-admin";
    public const string Password = "test-only-password";

    private readonly string _databaseName = Guid.NewGuid().ToString();

    public string StorageRoot { get; } = Path.Combine(Path.GetTempPath(), "nexus-tests", Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development", so a developer's user-secrets are never loaded.
        builder.UseEnvironment("Testing");
        builder.UseSetting("Admin:Username", Username);
        builder.UseSetting("Admin:Password", Password);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(_databaseName));

            services.RemoveAll<IBlobStorageService>();
            services.AddScoped<IBlobStorageService>(_ => new LocalBlobStorageService(StorageRoot));
        });
    }

    public HttpClient CreateAnonymousClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    public async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateAnonymousClient();
        var response = await client.PostFormAsync("/Account/Login", "/Account/Login",
            ("username", Username), ("password", Password));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    public async Task<T> WithDbAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public Task<FeatureFlag> AddFlagAsync(string key, bool enabled = true, string? rules = null) => WithDbAsync(async db =>
    {
        var flag = new FeatureFlag { Key = key, IsEnabled = enabled, RulesJson = rules };
        db.FeatureFlags.Add(flag);
        await db.SaveChangesAsync();
        return flag;
    });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(StorageRoot)) Directory.Delete(StorageRoot, recursive: true);
    }
}

public static partial class HttpClientExtensions
{
    [GeneratedRegex("__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();

    public static async Task<string> GetTokenAsync(this HttpClient client, string page) =>
        TokenPattern().Match(await client.GetStringAsync(page)).Groups[1].Value;

    /// <summary>Posts a form, including the anti-forgery token taken from <paramref name="formPage"/>.</summary>
    public static async Task<HttpResponseMessage> PostFormAsync(this HttpClient client, string url, string formPage,
        params (string Key, string Value)[] fields)
    {
        var values = fields.ToDictionary(f => f.Key, f => f.Value);
        values["__RequestVerificationToken"] = await client.GetTokenAsync(formPage);
        return await client.PostAsync(url, new FormUrlEncodedContent(values));
    }
}
