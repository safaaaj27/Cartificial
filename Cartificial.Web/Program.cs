using System.Globalization;
using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Always show prices as $1,299.00, whatever language this computer uses.
CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("en-US");
CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-US");

var builder = WebApplication.CreateBuilder(args);

// ----- Services (dependency injection) -----
builder.Services.AddControllersWithViews(options =>
{
    // Every POST must contain a valid antiforgery token, even if we forget the attribute.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    // A readable message when, for example, a price is not a number.
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (value, field) => $"\"{value}\" is not valid for {field}.");
});

// The connection string contains a password, so it lives in user-secrets.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is missing. See README.md for the user-secrets command.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.SignIn.RequireConfirmedEmail = true; // no login before the emailed code is entered
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddClaimsPrincipalFactory<UserClaimsFactory>(); // puts the full name in the login cookie

builder.Services.ConfigureApplicationCookie(options =>
{
    // A guest is redirected to this page.
    options.LoginPath = "/Account/Login";
    // A logged-in user without permission gets status 403 instead of a redirect.
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// Guests and customers may use a cart, an administrator may not.
builder.Services.AddAuthorization(options => options.AddPolicy(Roles.ShopperPolicy,
    policy => policy.RequireAssertion(context => !context.User.IsInRole(Roles.Administrator))));

builder.Services.AddHttpContextAccessor(); // lets CartService read the guest cookie
builder.Services.AddScoped<PricingService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<CheckoutService>();
builder.Services.AddScoped<AiAssistantService>();
builder.Services.AddHttpClient<IAiClient, GeminiClient>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<OrderEmailService>();
builder.Services.AddScoped<ImageService>();
builder.Services.AddScoped<ProductAdminService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<DiscountService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<DashboardService>();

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
// Friendly error pages, also in development. Details are written only to the server log.
app.UseExceptionHandler("/Error/500");                // our code crashed
app.UseStatusCodePagesWithReExecute("/Error/{0}");    // empty 400, 403, 404... responses

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

// The same safe settings for every cookie the site creates.
app.UseCookiePolicy(new CookiePolicyOptions
{
    HttpOnly = HttpOnlyPolicy.Always,          // JavaScript cannot read it
    Secure = CookieSecurePolicy.Always,        // sent over HTTPS only
    MinimumSameSitePolicy = SameSiteMode.Lax   // not sent with POST requests from other sites
});

app.UseStaticFiles();    // pictures uploaded while the site is running
app.UseRouting();
app.UseAuthentication(); // Who are you?
app.UseAuthorization();  // Are you allowed?

app.MapStaticAssets();
app.MapControllerRoute(
    name: "admin",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
