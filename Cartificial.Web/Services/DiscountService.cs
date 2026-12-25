using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

public class DiscountService
{
    private readonly ApplicationDbContext _db;

    public DiscountService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<DiscountRowViewModel>> GetListAsync()
    {
        return _db.Discounts.Where(d => !d.Product.IsDeleted)
            .OrderByDescending(d => d.EndsAtUtc)
            .Select(d => new DiscountRowViewModel
            {
                Id = d.Id,
                ProductName = d.Product.Name,
                OriginalPrice = d.Product.Price,
                DiscountedPrice = d.DiscountedPrice,
                StartsAtUtc = d.StartsAtUtc,
                EndsAtUtc = d.EndsAtUtc
            })
            .ToListAsync();
    }

    // Returns an error message, or null on success. The dates were already checked by the ViewModel.
    public async Task<string?> CreateAsync(DiscountCreateViewModel model)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // UPDLOCK locks the product row until the transaction ends. A second discount for the
        // same product must wait here, so two requests cannot both pass the overlap check.
        var product = await _db.Products
            .FromSql($"SELECT * FROM Products WITH (UPDLOCK) WHERE Id = {model.ProductId} AND IsDeleted = 0")
            .FirstOrDefaultAsync();
        if (product == null)
        {
            return "This product no longer exists. Choose another one.";
        }
        if (model.DiscountedPrice >= product.Price)
        {
            return $"The discounted price must be lower than the original price ({product.Price:C}).";
        }

        // Two periods overlap if each one starts before the other ends.
        var overlaps = await _db.Discounts.AnyAsync(d => d.ProductId == product.Id
            && d.StartsAtUtc < model.EndsAtUtc && d.EndsAtUtc > model.StartsAtUtc);
        if (overlaps)
        {
            return "This product already has a discount during these dates.";
        }

        _db.Discounts.Add(new Discount
        {
            ProductId = product.Id,
            DiscountedPrice = model.DiscountedPrice!.Value,
            StartsAtUtc = model.StartsAtUtc!.Value,
            EndsAtUtc = model.EndsAtUtc!.Value
        });
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }

    // Safe for old orders: they keep their own copy of the paid price.
    public async Task<bool> DeleteAsync(int id)
    {
        return await _db.Discounts.Where(d => d.Id == id).ExecuteDeleteAsync() == 1;
    }
}
