using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Services;

// A simulated payment. No money moves, and nothing is stored or logged.
public class PaymentService
{
    private const string SuccessCard = "4242424242424242";
    private const string DeclinedCard = "4000000000000002";

    // Returns an error message, or null if the payment succeeded.
    public string? Pay(string cardNumber)
    {
        var digits = cardNumber.Replace(" ", "").Replace("-", "");
        return digits switch
        {
            SuccessCard => null,
            DeclinedCard => T("The card was declined. You were not charged and nothing was ordered. Try another card."),
            _ => T("This is not a demo card. Use one of the demo cards shown on this page, never a real card.")
        };
    }
}
