using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

public class AccountService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly CartService _cart;

    public AccountService(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager, CartService cart)
    {
        _db = db;
        _userManager = userManager;
        _signInManager = signInManager;
        _cart = cart;
    }

    // Creates the account and logs in. The role is always Customer.
    public async Task<IdentityResult> RegisterCustomerAsync(RegisterViewModel model)
    {
        var email = model.Email.Trim();
        var user = new ApplicationUser { FullName = model.FullName.Trim(), UserName = email, Email = email };

        // One transaction, so a user can never be saved without a role.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        IdentityResult result;
        try
        {
            result = await _userManager.CreateAsync(user, model.Password); // Identity hashes the password
        }
        catch (DbUpdateException)
        {
            // Two registrations with the same email at the same moment:
            // the unique index in the database accepts only the first one.
            return IdentityResult.Failed(_userManager.ErrorDescriber.DuplicateEmail(email));
        }

        if (!result.Succeeded)
        {
            return result; // leaving without Commit cancels the transaction
        }

        result = await _userManager.AddToRoleAsync(user, Roles.Customer);
        if (!result.Succeeded)
        {
            return result;
        }

        await transaction.CommitAsync();
        await _signInManager.SignInAsync(user, isPersistent: false);
        await _cart.MergeGuestCartAsync(user.Id);
        return result;
    }

    // Used right after login, to choose the first page.
    public async Task<bool> IsAdministratorAsync(string email)
    {
        var user = await _userManager.FindByNameAsync(email.Trim());
        return user != null && await _userManager.IsInRoleAsync(user, Roles.Administrator);
    }

    // Checks the password and, if it is correct, sends the login cookie.
    public async Task<SignInResult> LoginAsync(LoginViewModel model)
    {
        // isPersistent: false = the cookie disappears when the browser closes.
        // lockoutOnFailure: true = 5 wrong passwords lock the account for 5 minutes.
        var email = model.Email.Trim();
        var result = await _signInManager.PasswordSignInAsync(email, model.Password,
            isPersistent: false, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // What the visitor chose before login must not get lost.
            var user = await _userManager.FindByNameAsync(email);
            if (user != null && await _userManager.IsInRoleAsync(user, Roles.Customer))
            {
                await _cart.MergeGuestCartAsync(user.Id);
            }
        }
        return result;
    }

    public Task LogoutAsync()
    {
        return _signInManager.SignOutAsync();
    }
}
