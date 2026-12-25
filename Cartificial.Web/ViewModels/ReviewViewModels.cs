using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels;

// What the customer fills in. The product comes from the address and the customer from the login cookie.
public class ReviewFormViewModel
{
    [Required(ErrorMessage = "Choose 1 to 5 stars.")]
    [Range(1, 5, ErrorMessage = "Choose 1 to 5 stars.")]
    [Display(Name = "Stars")]
    public int? Rating { get; set; }

    [StringLength(1000, ErrorMessage = "The review can have at most 1000 characters.")]
    [Display(Name = "Your review (optional)")]
    public string? Comment { get; set; }
}

public class ReviewViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }

    // "Maya Haddad" becomes "Maya H.", because everybody can read reviews.
    public string ShortName
    {
        get
        {
            var names = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return names.Length > 1 ? $"{names[0]} {names[^1][0]}." : FullName;
        }
    }
}

// The review part of the product page.
public class ProductReviewsViewModel
{
    public int ProductId { get; set; }
    public List<ReviewViewModel> Reviews { get; set; } = new();
    public double Average => Reviews.Count == 0 ? 0 : Reviews.Average(r => r.Rating);

    public bool CanReview { get; set; }
    public bool HasReviewed { get; set; }
    public ReviewFormViewModel Form { get; set; } = new();

    public static string Stars(int rating) => new string('★', rating) + new string('☆', 5 - rating);
}
