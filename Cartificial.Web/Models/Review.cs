using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.Models;

// A customer's opinion about a product they received. One per customer and product.
public class Review
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int Rating { get; set; } // 1 to 5 stars

    [Required(AllowEmptyStrings = true), StringLength(1000)]
    public string Comment { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}
