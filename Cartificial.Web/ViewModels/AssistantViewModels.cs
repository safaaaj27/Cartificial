using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels;

// The JSON sent by the browser.
public class AskViewModel
{
    [Required(ErrorMessage = "Write a question first.")]
    [StringLength(500, ErrorMessage = "The question can have at most 500 characters.")]
    public string Question { get; set; } = string.Empty;

    // Empty for the first question of a new conversation.
    public Guid? ConversationId { get; set; }
}

// The JSON sent back to the browser.
public class AssistantAnswerViewModel
{
    public string Type { get; set; } = string.Empty; // recommend, compare, answer, cart or none
    public string Message { get; set; } = string.Empty;
    public List<AssistantProductViewModel> Products { get; set; } = new();

    public Guid ConversationId { get; set; }
    public string Language { get; set; } = string.Empty; // en, he or ar

    // The words around the products, such as "Price", in the language of this answer.
    public Dictionary<string, string> Texts { get; set; } = new();
}

// One saved conversation. The ID is empty if the visitor has none.
public class ConversationViewModel
{
    public Guid? Id { get; set; }
    public List<ChatMessageViewModel> Messages { get; set; } = new();
}

// One line in the list of old conversations.
public class ConversationRowViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
}

// One question and answer of the saved conversation.
public class ChatMessageViewModel
{
    public string Question { get; set; } = string.Empty;
    public AssistantAnswerViewModel Answer { get; set; } = new();
}

// Every value here comes from the database, never from the AI.
public class AssistantProductViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string Price { get; set; } = string.Empty;
    public string? OldPrice { get; set; } // only during a discount
    public int Stock { get; set; }
    public List<KeyValuePair<string, string>> Specifications { get; set; } = new();
}
