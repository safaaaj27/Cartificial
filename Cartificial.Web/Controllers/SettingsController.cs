using System.Security.Claims;
using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Controllers;

// The settings of the logged-in user. The user is always taken from the login cookie, never from a form,
// so nobody can change someone else's account.
[Authorize]
public class SettingsController : Controller
{
    private readonly AccountService _accounts;
    private readonly CustomerService _customers;

    public SettingsController(AccountService accounts, CustomerService customers)
    {
        _accounts = accounts;
        _customers = customers;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET: /Settings
    [HttpGet]
    public Task<IActionResult> Index()
    {
        return ShowPageAsync();
    }

    // POST: /Settings/Name
    [HttpPost]
    public async Task<IActionResult> Name(ChangeNameViewModel name)
    {
        if (!ModelState.IsValid)
        {
            return await ShowPageAsync();
        }

        if (await _accounts.ChangeNameAsync(CurrentUserId, name.FullName))
        {
            TempData["Message"] = T("Your name is changed.");
        }
        else
        {
            TempData["Error"] = T("Your name could not be changed. Please try again.");
        }
        return RedirectToAction(nameof(Index));
    }

    // POST: /Settings/Password
    [HttpPost]
    public async Task<IActionResult> Password(ChangePasswordViewModel password)
    {
        if (!ModelState.IsValid)
        {
            return await ShowPageAsync();
        }

        var result = await _accounts.ChangePasswordAsync(CurrentUserId, password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                if (error.Code == nameof(IdentityErrorDescriber.PasswordMismatch))
                {
                    ModelState.AddModelError("Password.CurrentPassword", T("The current password is not correct."));
                }
                else
                {
                    ModelState.AddModelError("Password.NewPassword", T(error.Description));
                }
            }
            return await ShowPageAsync();
        }

        TempData["Message"] = T("Your password is changed.");
        return RedirectToAction(nameof(Index));
    }

    // POST: /Settings/Delete. Only customers, so the shop always keeps its administrator.
    [HttpPost]
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> Delete(DeleteAccountViewModel delete)
    {
        if (!ModelState.IsValid)
        {
            return await ShowPageAsync();
        }
        if (!await _accounts.IsPasswordCorrectAsync(CurrentUserId, delete.CurrentPassword))
        {
            ModelState.AddModelError("Delete.CurrentPassword", T("The current password is not correct."));
            return await ShowPageAsync();
        }

        if (!await _customers.DeleteAsync(CurrentUserId))
        {
            TempData["Error"] = T("You have an order that is not delivered yet. You can delete your account after it arrives, or cancel the order first.");
            return RedirectToAction(nameof(Index));
        }

        await _accounts.LogoutAsync();
        TempData["Message"] = T("Your account is deleted.");
        return RedirectToAction("Index", "Home");
    }

    // After a mistake, the messages in ModelState appear next to the fields.
    private async Task<IActionResult> ShowPageAsync()
    {
        var user = await _accounts.FindAsync(CurrentUserId);
        if (user == null)
        {
            return NotFound(); // the account was deleted a moment ago
        }
        return View(nameof(Index), new SettingsViewModel
        {
            Email = user.Email!,
            Name = new ChangeNameViewModel { FullName = user.FullName }
        });
    }
}
