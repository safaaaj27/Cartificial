using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ----- Services (dependency injection) -----
builder.Services.AddControllersWithViews();

// The connection string contains a password, so it lives in user-secrets.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is missing. See README.md for the user-secrets command.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;                          // JavaScript cannot read it
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always; // sent over HTTPS only
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddScoped<CatalogService>();

var app = builder.Build();

// ----- Demo database (development only) -----
// "dotnet run -- --reset-db" deletes the demo database, creates it again and stops.
if (app.Environment.IsDevelopment())
{
    var reset = args.Contains("--reset-db");
    await SeedData.InitializeAsync(app.Services, reset);
    if (reset)
    {
        Console.WriteLine("The demo database was reset.");
        return;
    }
}

// ----- Request pipeline (the order matters) -----
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication(); // Who are you?
app.UseAuthorization();  // Are you allowed?

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
