using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.Models;

// One question to Carti and its answer. It belongs to a logged-in user or to a guest, like a cart.
public class ChatMessage
{
    public int Id { get; set; }

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [StringLength(64)]
    public string? GuestId { get; set; }

    // Messages with the same ID are one conversation. "New chat" starts a new ID.
    public Guid ConversationId { get; set; }

    [Required, StringLength(500)]
    public string Question { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string AnswerType { get; set; } = string.Empty; // recommend, compare, answer, cart or none

    [Required, StringLength(2000)]
    public string AnswerText { get; set; } = string.Empty;

    // The products that were shown, for example "3,7". Only the IDs, so an old answer shows today's price.
    [Required(AllowEmptyStrings = true), StringLength(100)]
    public string ProductIds { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public List<int> GetProductIds()
    {
        return ProductIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
    }
}
