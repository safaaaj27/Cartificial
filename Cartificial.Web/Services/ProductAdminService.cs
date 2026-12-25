using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

// Product changes made by the administrator.
// Methods that can fail return an error message, or null on success.
public class ProductAdminService
{
    public const int MaxStock = 100000;

    private readonly ApplicationDbContext _db;
    private readonly PricingService _pricing;
    private readonly ImageService _images;

    public ProductAdminService(ApplicationDbContext db, PricingService pricing, ImageService images)
    {
        _db = db;
        _pricing = pricing;
        _images = images;
    }

    // Hidden products are included, removed products are not.
    private IQueryable<Product> ExistingProducts()
    {
        return _db.Products.Where(p => !p.IsDeleted);
    }

    public Task<List<ProductRowViewModel>> GetListAsync()
    {
        return _pricing.WithCurrentPrice(ExistingProducts())
            .OrderBy(p => p.Product.Name)
            .Select(p => new ProductRowViewModel
            {
                Id = p.Product.Id,
                Name = p.Product.Name,
                ImagePath = p.Product.ImagePath,
                CategoryName = p.Product.Category.Name,
                OriginalPrice = p.Product.Price,
                CurrentPrice = p.CurrentPrice,
                Stock = p.Product.Stock,
                IsHidden = p.Product.IsHidden
            })
            .ToListAsync();
    }

    public async Task<string?> CreateAsync(ProductCreateViewModel model)
    {
        if (!await CategoryExistsAsync(model.CategoryId))
        {
            return "This category no longer exists. Choose another one.";
        }

        var product = new Product { Stock = model.Stock!.Value };
        CopyFields(model, product);
        product.ImagePath = await _images.SaveAsync(model.Image!);
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return null;
    }

    public Task<ProductEditViewModel?> GetForEditAsync(int id)
    {
        return ExistingProducts().Where(p => p.Id == id)
            .Select(p => new ProductEditViewModel
            {
                Name = p.Name,
                Description = p.Description,
                CategoryId = p.CategoryId,
                Price = p.Price,
                Specifications = p.Specifications,
                CurrentImagePath = p.ImagePath
            })
            .FirstOrDefaultAsync();
    }

    public async Task<string?> UpdateAsync(int id, ProductEditViewModel model)
    {
        var product = await ExistingProducts().FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
        {
            return "This product was removed.";
        }
        if (!await CategoryExistsAsync(model.CategoryId))
        {
            return "This category no longer exists. Choose another one.";
        }

        // A discount must stay lower than the original price.
        var now = DateTime.UtcNow;
        var highestDiscount = await _db.Discounts
            .Where(d => d.ProductId == id && d.EndsAtUtc > now)
            .MaxAsync(d => (decimal?)d.DiscountedPrice);
        if (model.Price <= highestDiscount)
        {
            return $"This product has a current or planned discount of {highestDiscount:C}. "
                + "Set a higher price, or delete the discount first.";
        }

        var oldImage = product.ImagePath;
        CopyFields(model, product);
        if (model.Image != null)
        {
            product.ImagePath = await _images.SaveAsync(model.Image);
        }

        // EF Core updates only the changed columns, so Stock is not touched.
        await _db.SaveChangesAsync();

        if (product.ImagePath != oldImage)
        {
            _images.DeleteUpload(oldImage);
        }
        return null;
    }

    public async Task<bool> SetHiddenAsync(int id, bool hidden)
    {
        return await ExistingProducts().Where(p => p.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.IsHidden, hidden)) == 1;
    }

    // Soft delete: the row stays, because old orders point to it.
    public async Task<bool> RemoveAsync(int id)
    {
        return await ExistingProducts().Where(p => p.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.IsDeleted, true)) == 1;
    }

    public Task<StockPageViewModel?> GetStockAsync(int id)
    {
        return ExistingProducts().Where(p => p.Id == id)
            .Select(p => new StockPageViewModel { ProductId = p.Id, ProductName = p.Name, Stock = p.Stock })
            .FirstOrDefaultAsync();
    }

    // The database adds to the current number, so a sale at the same moment is not lost.
    public async Task<string?> RestockAsync(int id, int quantity)
    {
        var rows = await ExistingProducts()
            .Where(p => p.Id == id && p.Stock <= MaxStock - quantity)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.Stock, p => p.Stock + quantity));
        return rows == 1 ? null : $"The stock cannot be more than {MaxStock:N0}.";
    }

    // Changes the stock only if it is still the number the admin saw.
    public async Task<string?> CorrectStockAsync(int id, int newStock, int expectedStock)
    {
        var rows = await ExistingProducts()
            .Where(p => p.Id == id && p.Stock == expectedStock)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.Stock, newStock));
        return rows == 1 ? null : "The stock changed while this page was open. Check the new number and try again.";
    }

    private Task<bool> CategoryExistsAsync(int? categoryId)
    {
        return _db.Categories.AnyAsync(c => c.Id == categoryId);
    }

    private static void CopyFields(ProductEditViewModel model, Product product)
    {
        product.Name = model.Name.Trim();
        product.Description = model.Description.Trim();
        product.CategoryId = model.CategoryId!.Value;
        product.Price = model.Price!.Value;
        // One clean "Key: Value" per line.
        product.Specifications = string.Join('\n', model.Specifications
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
