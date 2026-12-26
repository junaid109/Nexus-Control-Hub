using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using NexusControl.Infrastructure.Data;
using NexusControl.Web.Hubs;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults(); // Add ServiceDefaults

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

// Admin authentication: a single cookie-based admin account whose credentials come from
// configuration (user-secrets / environment variables), never from appsettings.json.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    // Everything requires a signed-in admin unless it explicitly opts out with [AllowAnonymous].
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Register Infrastructure Services
// Uploaded files live outside wwwroot so they are never served directly as static content.
builder.Services.AddScoped<NexusControl.Core.Interfaces.IBlobStorageService>(provider =>
{
    var env = provider.GetRequiredService<IWebHostEnvironment>();
    var storageRoot = Path.Combine(env.ContentRootPath, "App_Data", "uploads");
    return new NexusControl.Infrastructure.Services.LocalBlobStorageService(storageRoot);
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

app.MapDefaultEndpoints(); // Map Default Endpoints

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapHub<DashboardHub>("/dashboardHub");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
