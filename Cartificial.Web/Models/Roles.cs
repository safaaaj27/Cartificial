namespace Cartificial.Web.Models;

// Role names in one place, so a typing mistake cannot create a permission bug.
public static class Roles
{
    public const string Administrator = "Administrator";
    public const string Customer = "Customer";

    // A rule, not a role: everyone except the administrator (see Program.cs).
    public const string ShopperPolicy = "Shopper";
}
