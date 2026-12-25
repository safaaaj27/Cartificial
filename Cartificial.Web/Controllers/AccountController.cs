using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using static Cartificial.Web.Services.Texts;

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

        return RedirectToAction(nameof(VerifyEmail), new { email = model.Email.Trim(), returnUrl = model.ReturnUrl });
    }

    // GET: /Account/VerifyEmail
    [HttpGet]
    public IActionResult VerifyEmail(string? email, string? returnUrl)
    {
        if (IsLoggedIn())
        {
            return RedirectToLocal(returnUrl);
        }
        if (string.IsNullOrWhiteSpace(email))
        {
            return RedirectToAction(nameof(Register));
        }
        return View(new VerifyEmailViewModel { Email = email, ReturnUrl = returnUrl });
    }

    // POST: /Account/VerifyEmail
    [HttpPost]
    public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model)
    {
        if (IsLoggedIn())
        {
            return RedirectToLocal(model.ReturnUrl);
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var error = await _accounts.VerifyEmailAsync(model.Email, model.Code);
        if (error != null)
        {
            ModelState.AddModelError(nameof(model.Code), error);
            return View(model);
        }

        TempData["Message"] = T("Your email is confirmed and you are now logged in.");
        return RedirectToLocal(model.ReturnUrl);
    }

    // POST: /Account/ResendCode
    [HttpPost]
    public async Task<IActionResult> ResendCode(string? email, string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return RedirectToAction(nameof(Register));
        }

        await _accounts.ResendCodeAsync(email);
        // The same answer in every case, so it does not reveal who has an account.
        TempData["Message"] = T("If this email is waiting for confirmation, a new code is on its way. You can request one code per minute.");
        return RedirectToAction(nameof(VerifyEmail), new { email, returnUrl });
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

        // Correct password, but the emailed code was never entered.
        if (result.IsNotAllowed && await _accounts.IsWaitingForCodeAsync(model))
        {
            TempData["Message"] = T("Confirm your email first. If your code has expired, request a new one.");
            return RedirectToAction(nameof(VerifyEmail), new { email = model.Email.Trim(), returnUrl = model.ReturnUrl });
        }

        // The same message for a wrong email and a wrong password,
        // so this page does not reveal which emails have an account.
        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? T("Too many wrong attempts. Wait 5 minutes and try again.")
            : T("The email or password is incorrect."));
        return View(model);
    }

    // GET: /Account/ForgotPassword
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    // POST: /Account/ForgotPassword
    [HttpPost]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var token = await _accounts.CreateResetTokenAsync(model.Email);
        if (token != null)
        {
            // A complete address (https://...), because it is opened from an email.
            var link = Url.Action(nameof(ResetPassword), "Account",
                new { email = model.Email.Trim(), token }, Request.Scheme)!;
            await _accounts.SendResetLinkAsync(model.Email, link);
        }

        // The same answer in every case, so it does not reveal who has an account.
        TempData["Message"] = T("If this email has an account, a link to choose a new password is on its way. Check the spam folder too. You can request one link per minute.");
        return RedirectToAction(nameof(Login));
    }

    // GET: /Account/ResetPassword. The link in the email opens this page.
    [HttpGet]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
        {
            return RedirectToAction(nameof(ForgotPassword));
        }
        return View(new ResetPasswordViewModel { Email = email, Token = token });
    }

    // POST: /Account/ResetPassword
    [HttpPost]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accounts.ResetPasswordAsync(model);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(model);
        }

        await _accounts.LogoutAsync(); // in case someone was logged in on this browser
        TempData["Message"] = T("Your password is changed. Log in with the new password.");
        return RedirectToAction(nameof(Login));
    }

    // POST: /Account/Logout. Not GET, because it changes something.
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _accounts.LogoutAsync();
        TempData["Message"] = T("You are logged out.");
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
                        T("An account with this email already exists. Log in instead."));
                    break;
                case nameof(IdentityErrorDescriber.DuplicateUserName):
                    break; // the username is the email, so this repeats DuplicateEmail
                case nameof(IdentityErrorDescriber.InvalidEmail):
                case nameof(IdentityErrorDescriber.InvalidUserName):
                    ModelState.AddModelError(nameof(RegisterViewModel.Email),
                        T("The email can contain only English letters, digits and - . _ @ +"));
                    break;
                case nameof(IdentityErrorDescriber.InvalidToken):
                    ModelState.AddModelError(string.Empty,
                        T("This link is not valid or has expired. Request a new one."));
                    break;
                case "CodeSentRecently":
                case "EmailNotSent":
                    ModelState.AddModelError(nameof(RegisterViewModel.Email), T(error.Description));
                    break;
                default:
                    var field = error.Code.StartsWith("Password") ? nameof(RegisterViewModel.Password) : string.Empty;
                    ModelState.AddModelError(field, T(error.Description));
                    break;
            }
        }
    }
}
