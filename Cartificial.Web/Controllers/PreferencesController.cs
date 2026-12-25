using Cartificial.Web.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Controllers;

// The two icons in the header: language and currency. Each choice is kept in a cookie for one year.
public class PreferencesController : Controller
{
    public static readonly string[] Languages = { "en", "he", "ar" };

    // POST: /Preferences/Language
    [HttpPost]
    public IActionResult Language(string? language, string? returnUrl)
    {
        if (!Languages.Contains(language))
        {
            return BadRequest();
        }
        // Only the texts change ("uic"). Numbers keep the English format ("c"), so forms are read the same way.
        SaveCookie(CookieRequestCultureProvider.DefaultCookieName, $"c=en-US|uic={language}");
        return GoBack(returnUrl);
    }

    // POST: /Preferences/Currency
    [HttpPost]
    public IActionResult Currency(string? currency, string? returnUrl)
    {
        if (currency != CurrencyService.Dollar && currency != CurrencyService.Shekel)
        {
            return BadRequest();
        }
        SaveCookie(CurrencyService.CookieName, currency);
        return GoBack(returnUrl);
    }

    // HttpOnly, Secure and SameSite are added by the cookie policy in Program.cs.
    private void SaveCookie(string name, string value)
    {
        Response.Cookies.Append(name, value, new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) });
    }

    // Only addresses inside our own site.
    private IActionResult GoBack(string? returnUrl)
    {
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");
    }
}
