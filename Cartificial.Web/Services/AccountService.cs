using System.Security.Cryptography;
using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Services;

public class AccountService
{
    // A 4-digit code has only 10,000 options, so guessing must be limited.
    private const int MaxCodeAttempts = 5;
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan TimeBetweenCodes = TimeSpan.FromMinutes(1);

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly CartService _cart;
    private readonly ChatHistoryService _chat;
    private readonly EmailService _email;

    public AccountService(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager, CartService cart, ChatHistoryService chat, EmailService email)
    {
        _db = db;
        _userManager = userManager;
        _signInManager = signInManager;
        _cart = cart;
        _chat = chat;
        _email = email;
    }

    // Creates an unconfirmed account and emails a code. The role is always Customer.
    public async Task<IdentityResult> RegisterCustomerAsync(RegisterViewModel model)
    {
        var email = model.Email.Trim();
        var user = new ApplicationUser { FullName = model.FullName.Trim(), UserName = email, Email = email };
        var code = SetNewCode(user);

        // One transaction, so a user can never be saved without a role.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Someone may have typed this email before without confirming it.
        // That must not block the real owner, so the old attempt is replaced.
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing != null && !existing.EmailConfirmed)
        {
            if (WasCodeSentRecently(existing))
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "CodeSentRecently",
                    Description = "A code was just sent to this email. Log in to enter it, or wait a minute and register again."
                });
            }
            await _userManager.DeleteAsync(existing);
        }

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

        if (!await SendCodeAsync(user, code))
        {
            await _userManager.DeleteAsync(user); // so the visitor can simply try again
            return IdentityResult.Failed(new IdentityError
            {
                Code = "EmailNotSent",
                Description = "We could not send the code to this email. Check the address and try again."
            });
        }
        return result;
    }

    // Checks the code. Returns an error message, or null if the email is now confirmed.
    public async Task<string?> VerifyEmailAsync(string email, string code)
    {
        var wrongCode = T("This code is not correct. Check the email and try again.");

        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user == null || user.EmailConfirmed || user.EmailCodeHash == null)
        {
            return wrongCode;
        }
        if (user.EmailCodeSentAtUtc + CodeLifetime < DateTime.UtcNow)
        {
            return T("This code has expired. Request a new one.");
        }

        // Count the attempt before checking the code. One conditional UPDATE,
        // so many requests at the same moment cannot get extra attempts.
        var counted = await _db.Users
            .Where(u => u.Id == user.Id && u.EmailCodeAttempts < MaxCodeAttempts)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.EmailCodeAttempts, u => u.EmailCodeAttempts + 1));
        if (counted == 0)
        {
            return T("Too many wrong attempts. Request a new code.");
        }

        var check = _userManager.PasswordHasher.VerifyHashedPassword(user, user.EmailCodeHash, code);
        if (check == PasswordVerificationResult.Failed)
        {
            return wrongCode;
        }

        user.EmailConfirmed = true;
        user.EmailCodeHash = null; // a code works only once
        user.EmailCodeSentAtUtc = null;
        user.EmailCodeAttempts = 0;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return T("The email could not be confirmed. Please try again.");
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        await _cart.MergeGuestCartAsync(user.Id); // what the visitor chose before must not get lost
        await _chat.MoveGuestChatAsync(user.Id);
        return null;
    }

    public async Task ResendCodeAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user == null || user.EmailConfirmed || WasCodeSentRecently(user))
        {
            return;
        }

        var code = SetNewCode(user);
        var result = await _userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            await SendCodeAsync(user, code);
        }
    }

    // True only with the correct password, so a stranger learns nothing.
    public async Task<bool> IsWaitingForCodeAsync(LoginViewModel model)
    {
        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        return user != null && !user.EmailConfirmed
            && await _userManager.CheckPasswordAsync(user, model.Password);
    }

    private static bool WasCodeSentRecently(ApplicationUser user)
    {
        return user.EmailCodeSentAtUtc + TimeBetweenCodes > DateTime.UtcNow;
    }

    // Puts a new code on the user (as a hash) and returns the code itself for the email.
    private string SetNewCode(ApplicationUser user)
    {
        // A secure random number, 0000 to 9999.
        var code = RandomNumberGenerator.GetInt32(0, 10000).ToString("D4");
        user.EmailCodeHash = _userManager.PasswordHasher.HashPassword(user, code);
        user.EmailCodeSentAtUtc = DateTime.UtcNow;
        user.EmailCodeAttempts = 0;
        return code;
    }

    private Task<bool> SendCodeAsync(ApplicationUser user, string code)
    {
        return _email.SendAsync(user.Email!, T("Your Cartificial code"),
            T("Hello {0},", user.FullName) + "\n\n"
            + T("Your confirmation code is: {0}", code) + "\n\n"
            + T("It is valid for 10 minutes. If you did not register at Cartificial, ignore this email."));
    }

    // The secret part of the "forgot password" link. Null if no email should be sent:
    // unknown email, email never confirmed, or a link was sent less than a minute ago.
    public async Task<string?> CreateResetTokenAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user == null || !user.EmailConfirmed || WasCodeSentRecently(user))
        {
            return null;
        }

        // A confirmed account no longer uses this time for a code, so it limits the links instead.
        user.EmailCodeSentAtUtc = DateTime.UtcNow;
        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded ? await _userManager.GeneratePasswordResetTokenAsync(user) : null;
    }

    public async Task SendResetLinkAsync(string email, string link)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user == null)
        {
            return;
        }

        await _email.SendAsync(user.Email!, T("Choose a new Cartificial password"),
            T("Hello {0},", user.FullName) + "\n\n"
            + T("Open this link to choose a new password:") + "\n\n"
            + link + "\n\n"
            + T("The link is valid for one hour and works once. If you did not ask for it, ignore this email: your password stays the same."));
    }

    // Identity checks the token. A successful change also makes all earlier links invalid.
    public async Task<IdentityResult> ResetPasswordAsync(ResetPasswordViewModel model)
    {
        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user == null)
        {
            // The same error as for a wrong token, so it does not reveal who has an account.
            return IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken());
        }

        var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);
        if (result.Succeeded)
        {
            // Wrong attempts with the old password must not block the new one.
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);
        }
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
                await _chat.MoveGuestChatAsync(user.Id);
            }
        }
        return result;
    }

    public Task<ApplicationUser?> FindAsync(string userId)
    {
        return _userManager.FindByIdAsync(userId);
    }

    public async Task<bool> IsPasswordCorrectAsync(string userId, string password)
    {
        var user = await FindAsync(userId);
        return user != null && await _userManager.CheckPasswordAsync(user, password);
    }

    public async Task<bool> ChangeNameAsync(string userId, string fullName)
    {
        var user = await FindAsync(userId);
        if (user == null)
        {
            return false;
        }
        user.FullName = fullName.Trim();
        var result = await _userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            await _signInManager.RefreshSignInAsync(user); // the name in the header comes from the login cookie
        }
        return result.Succeeded;
    }

    // Identity checks the current password and the rules for the new one.
    public async Task<IdentityResult> ChangePasswordAsync(string userId, ChangePasswordViewModel model)
    {
        var user = await FindAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed(_userManager.ErrorDescriber.PasswordMismatch());
        }
        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (result.Succeeded)
        {
            // Other devices are logged out within a minute. This browser gets a new cookie and stays logged in.
            await _signInManager.RefreshSignInAsync(user);
        }
        return result;
    }

    public Task LogoutAsync()
    {
        return _signInManager.SignOutAsync();
    }
}
