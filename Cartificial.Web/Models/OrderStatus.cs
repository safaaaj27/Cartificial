namespace Cartificial.Web.Models;

public enum OrderStatus
{
    Pending,
    Processing,
    Shipped,
    Delivered,
    Cancelled // only the customer can do this, and it is final
}
