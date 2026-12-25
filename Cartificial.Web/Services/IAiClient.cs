namespace Cartificial.Web.Services;

// The only connection to an external AI. The tests replace it with a fake one.
public interface IAiClient
{
    // Returns the AI's text, which should be JSON. Throws AiException if there is no answer.
    Task<string> AskAsync(string instructions, string input);
}

// The message is safe to show to the visitor.
public class AiException : Exception
{
    public bool IsTimeout { get; }

    public AiException(string message, bool isTimeout = false) : base(message)
    {
        IsTimeout = isTimeout;
    }
}
