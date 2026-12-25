using System.Security.Claims;
using Cartificial.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Cartificial.Web.Services;

// Adds the full name to the encrypted login cookie,
// so the header can show it without a database query on every page.
public class UserClaimsFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public const string FullName = "FullName";

    public UserClaimsFactory(UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles,
        IOptions<IdentityOptions> options) : base(users, roles, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(FullName, user.FullName));
        return identity;
    }
}
