using Cartificial.Web.Models;

namespace Cartificial.Web.Services;

// A product together with the price a shopper pays right now.
public class PricedProduct
{
    public Product Product { get; set; } = null!;
    public decimal CurrentPrice { get; set; }
    public DateTime? DiscountEndsAtUtc { get; set; } // null = no active discount
}

// The only place that decides the current price.
public class PricingService
{
    // Returns a query, not a list. The caller can add filters and sorting,
    // and the database does all the work in one SELECT.
    public IQueryable<PricedProduct> WithCurrentPrice(IQueryable<Product> products)
    {
        var now = DateTime.UtcNow;

        return from product in products
               let discount = product.Discounts
                   .Where(d => d.StartsAtUtc <= now && d.EndsAtUtc > now && d.DiscountedPrice < product.Price)
                   .OrderBy(d => d.DiscountedPrice)
                   .FirstOrDefault()
               select new PricedProduct
               {
                   Product = product,
                   CurrentPrice = discount != null ? discount.DiscountedPrice : product.Price,
                   DiscountEndsAtUtc = discount != null ? discount.EndsAtUtc : null
               };
    }
}
