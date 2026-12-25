using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels;

// The JSON sent by the browser.
public class AskViewModel
{
    [Required(ErrorMessage = "Write a question first.")]
    [StringLength(500, ErrorMessage = "The question can have at most 500 characters.")]
    public string Question { get; set; } = string.Empty;
}

// The JSON sent back to the browser.
public class AssistantAnswerViewModel
{
    public string Type { get; set; } = string.Empty; // recommend, compare, answer, cart or none
    public string Message { get; set; } = string.Empty;
    public List<AssistantProductViewModel> Products { get; set; } = new();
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
