using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Controllers;

public class AccountController : Controller
{
    private readonly AccountService _accounts;

    public AccountController(AccountService accounts)
    {
        _accounts = accounts;
    }

    // GET: /Account/Register
    [HttpGet]
    public IActionResult Register(string? returnUrl)
    {
        if (IsLoggedIn())
        {
            return RedirectToLocal(returnUrl);
        }
        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    // POST: /Account/Register
    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (IsLoggedIn())
        {
            return RedirectToLocal(model.ReturnUrl);
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accounts.RegisterCustomerAsync(model);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(model);
        }

        TempData["Message"] = "Your account was created and you are now logged in.";
        return RedirectToLocal(model.ReturnUrl);
    }

    // GET: /Account/Login
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        if (IsLoggedIn())
        {
            return RedirectToLocal(returnUrl);
        }
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    // POST: /Account/Login
    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (IsLoggedIn())
        {
            return RedirectToLocal(model.ReturnUrl);
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accounts.LoginAsync(model);
        if (result.Succeeded)
        {
            // An administrator starts in the admin area, a customer in the shop.
            if (!Url.IsLocalUrl(model.ReturnUrl) && await _accounts.IsAdministratorAsync(model.Email))
            {
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            }
            return RedirectToLocal(model.ReturnUrl);
        }

        // The same message for a wrong email and a wrong password,
        // so this page does not reveal which emails have an account.
        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Too many wrong attempts. Wait 5 minutes and try again."
            : "The email or password is incorrect.");
        return View(model);
    }

    // POST: /Account/Logout. Not GET, because it changes something.
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _accounts.LogoutAsync();
        TempData["Message"] = "You are logged out.";
        return RedirectToAction("Index", "Home");
    }

    private bool IsLoggedIn()
    {
        return User.Identity?.IsAuthenticated == true;
    }

    // Only addresses inside our own site, so a link cannot send the user to a fake shop.
    private IActionResult RedirectToLocal(string? returnUrl)
    {
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");
    }

    // Puts each Identity error next to the field it belongs to.
    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            switch (error.Code)
            {
                case nameof(IdentityErrorDescriber.DuplicateEmail):
                    ModelState.AddModelError(nameof(RegisterViewModel.Email),
                        "An account with this email already exists. Log in instead.");
                    break;
                case nameof(IdentityErrorDescriber.DuplicateUserName):
                    break; // the username is the email, so this repeats DuplicateEmail
                case nameof(IdentityErrorDescriber.InvalidEmail):
                case nameof(IdentityErrorDescriber.InvalidUserName):
                    ModelState.AddModelError(nameof(RegisterViewModel.Email),
                        "The email can contain only English letters, digits and - . _ @ +");
                    break;
                default:
                    var field = error.Code.StartsWith("Password") ? nameof(RegisterViewModel.Password) : string.Empty;
                    ModelState.AddModelError(field, error.Description);
                    break;
            }
        }
    }
}
