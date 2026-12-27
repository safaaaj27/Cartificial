using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

public class CatalogService
{
    private readonly ApplicationDbContext _db;
    private readonly PricingService _pricing;

    public CatalogService(ApplicationDbContext db, PricingService pricing)
    {
        _db = db;
        _pricing = pricing;
    }

    // The single definition of "visible to shoppers".
    public IQueryable<Product> VisibleProducts()
    {
        return _db.Products.Where(p => !p.IsHidden && !p.IsDeleted);
    }

    public async Task<HomeViewModel> GetHomePageAsync()
    {
        // The slideshow shows the three newest products, then products on sale.
        var newest = await SearchAsync(new CatalogFilterViewModel { Availability = AvailabilityFilter.InStock, Sort = CatalogSort.Newest });
        var popular = await SearchAsync(new CatalogFilterViewModel { Availability = AvailabilityFilter.InStock, Sort = CatalogSort.Popularity });

        return new HomeViewModel
        {
            Featured = newest.Take(3).Concat(newest.Skip(3).OrderByDescending(p => p.IsOnSale)).Take(6).ToList(),
            Popular = popular.Take(12).ToList(),
            ProductCount = await VisibleProducts().CountAsync(),
            Categories = await _db.Categories
                .OrderBy(c => c.Name)
                .Select(c => new CategoryCountViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    ProductCount = c.Products.Count(p => !p.IsHidden && !p.IsDeleted),
                    ImagePath = c.Products.Where(p => !p.IsHidden && !p.IsDeleted)
                        .OrderBy(p => p.Id).Select(p => p.ImagePath).FirstOrDefault()
                })
                .ToListAsync()
        };
    }

    public Task<List<Category>> GetCategoriesAsync()
    {
        return _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
    }

    // Each step only adds to the query. The database runs it once, at ToListAsync.
    public Task<List<ProductCardViewModel>> SearchAsync(CatalogFilterViewModel filter)
    {
        var query = _pricing.WithCurrentPrice(VisibleProducts());

        // Every word must appear somewhere: name, category, description or specifications.
        var words = (filter.Search ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
        {
            query = query.Where(p => p.Product.Name.Contains(word)
                || p.Product.Category.Name.Contains(word)
                || p.Product.Description.Contains(word)
                || p.Product.Specifications.Contains(word));
        }

        if (filter.CategoryId != null)
        {
            query = query.Where(p => p.Product.CategoryId == filter.CategoryId);
        }
        // Compared with the price on the screen, for example in shekels.
        if (filter.MinPrice != null)
        {
            query = query.Where(p => Math.Round(p.CurrentPrice * filter.Rate, 2) >= filter.MinPrice);
        }
        if (filter.MaxPrice != null)
        {
            query = query.Where(p => Math.Round(p.CurrentPrice * filter.Rate, 2) <= filter.MaxPrice);
        }
        if (filter.Availability == AvailabilityFilter.InStock)
        {
            query = query.Where(p => p.Product.Stock > 0);
        }
        if (filter.Availability == AvailabilityFilter.OutOfStock)
        {
            query = query.Where(p => p.Product.Stock == 0);
        }
        if (filter.OnSale)
        {
            query = query.Where(p => p.CurrentPrice < p.Product.Price);
        }

        // Equal products are always ordered by name, so the order never jumps around.
        var sorted = filter.Sort switch
        {
            CatalogSort.PriceLowToHigh => query.OrderBy(p => p.CurrentPrice).ThenBy(p => p.Product.Name),
            CatalogSort.PriceHighToLow => query.OrderByDescending(p => p.CurrentPrice).ThenBy(p => p.Product.Name),
            // Popularity = total quantity sold in all orders. A cancelled order is not a sale.
            CatalogSort.Popularity => query
                .OrderByDescending(p => _db.OrderItems
                    .Where(i => i.ProductId == p.Product.Id && i.Order.Status != OrderStatus.Cancelled)
                    .Sum(i => i.Quantity))
                .ThenBy(p => p.Product.Name),
            CatalogSort.Newest => query.OrderByDescending(p => p.Product.Id),
            _ => query.OrderBy(p => p.Product.Name)
        };

        return sorted.Select(p => new ProductCardViewModel
        {
            Id = p.Product.Id,
            Name = p.Product.Name,
            ImagePath = p.Product.ImagePath,
            CategoryName = p.Product.Category.Name,
            OriginalPrice = p.Product.Price,
            CurrentPrice = p.CurrentPrice,
            Stock = p.Product.Stock
        }).ToListAsync();
    }

    // "samsong galxy" becomes "Samsung Galaxy". Returns null if there is nothing to fix.
    // The known words come from the visible products, so a new product is included automatically.
    public async Task<string?> CorrectSearchAsync(string? search)
    {
        var typedWords = (search ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var products = await VisibleProducts()
            .Select(p => new { p.Name, Category = p.Category.Name, p.Specifications, p.Description })
            .ToListAsync();

        // Names come first: when two words are equally close, the first one is chosen.
        var names = products.Select(p => SplitWords(p.Name)).ToList();
        var knownWords = names.SelectMany(words => words)
            .Concat(names.SelectMany(words => words.Zip(words.Skip(1), (first, second) => first + " " + second))) // "iphone15"
            .Concat(products.SelectMany(p => SplitWords(p.Category)))
            .Concat(products.SelectMany(p => SplitWords(p.Specifications)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var allTexts = products.SelectMany(p => new[] { p.Name, p.Category, p.Specifications, p.Description }).ToList();

        var fixedWords = typedWords.Select(typed =>
            allTexts.Any(text => text.Contains(typed, StringComparison.OrdinalIgnoreCase))
                ? typed // the shop knows this word, so it is not a mistake
                : Spelling.FindClosest(typed, knownWords) ?? typed);

        var corrected = string.Join(' ', fixedWords);
        return corrected == string.Join(' ', typedWords) ? null : corrected;
    }

    private static string[] SplitWords(string text)
    {
        return text.Split([' ', ',', '.', ':', ';', '/', '(', ')', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
    }

    // Returns null if the product does not exist, is hidden or was removed.
    public Task<ProductDetailsViewModel?> GetDetailsAsync(int id)
    {
        return _pricing.WithCurrentPrice(VisibleProducts().Where(p => p.Id == id))
            .Select(p => new ProductDetailsViewModel
            {
                Id = p.Product.Id,
                Name = p.Product.Name,
                ImagePath = p.Product.ImagePath,
                CategoryId = p.Product.CategoryId,
                CategoryName = p.Product.Category.Name,
                OriginalPrice = p.Product.Price,
                CurrentPrice = p.CurrentPrice,
                DiscountEndsAtUtc = p.DiscountEndsAtUtc,
                Stock = p.Product.Stock,
                Description = p.Product.Description,
                Specifications = p.Product.Specifications
            })
            .FirstOrDefaultAsync();
    }
}
