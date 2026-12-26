using System.Globalization;
using Cartificial.Web.Controllers;
using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Cartificial.Web.Services.Texts;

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
        (value, field) => T("\"{0}\" is not valid for {1}.", value, field));
})
// The labels and error messages in the ViewModels use the same translation files as Texts.T.
.AddDataAnnotationsLocalization(options => options.DataAnnotationLocalizerProvider =
    (_, factory) => factory.Create("Texts", typeof(Program).Assembly.GetName().Name!));
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

// The language of each request. Numbers always use the English format, so a price in a form is read correctly.
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en-US", "en");
    options.SupportedCultures = new[] { new CultureInfo("en-US") };
    options.SupportedUICultures = PreferencesController.Languages.Select(l => new CultureInfo(l)).ToArray();
    options.RequestCultureProviders = new IRequestCultureProvider[]
    {
        // The admin area is only in English.
        new CustomRequestCultureProvider(context => Task.FromResult(
            context.Request.Path.StartsWithSegments("/Admin") ? new ProviderCultureResult("en-US", "en") : null)),
        new CookieRequestCultureProvider() // the visitor's choice
    };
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
    .AddDefaultTokenProviders() // creates and checks the token in the "forgot password" link
    .AddClaimsPrincipalFactory<UserClaimsFactory>(); // puts the full name in the login cookie

// The link for a new password works for one hour.
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(1));

// Check every minute that a logged-in account still exists and has the same password (the default is 30 minutes).
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));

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
builder.Services.AddScoped<CurrencyService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<CheckoutService>();
builder.Services.AddScoped<ChatHistoryService>();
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
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<ReviewService>();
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
app.UseRequestLocalization(); // first, so the error pages are translated too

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
