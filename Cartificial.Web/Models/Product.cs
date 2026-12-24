using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.Models;

public class Product
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(260)]
    public string ImagePath { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    // The original price. An active discount is stored separately in Discounts.
    public decimal Price { get; set; }

    public int Stock { get; set; }

    // Plain text, one "Key: Value" per line.
    [Required, StringLength(4000)]
    public string Specifications { get; set; } = string.Empty;

    // Hidden: the admin can show it again. Deleted: removed from the shop,
    // but the row stays so that old orders still work (soft delete).
    public bool IsHidden { get; set; }
    public bool IsDeleted { get; set; }

    public List<Discount> Discounts { get; set; } = new();
}
