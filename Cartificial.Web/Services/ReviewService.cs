using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

public class ReviewService
{
    private readonly ApplicationDbContext _db;

    public ReviewService(ApplicationDbContext db)
    {
        _db = db;
    }

    // Only someone who received the product. A pending order is not enough: it can still be cancelled.
    public Task<bool> CanReviewAsync(int productId, string userId)
    {
        return _db.OrderItems.AnyAsync(i => i.ProductId == productId
            && i.Order.UserId == userId && i.Order.Status == OrderStatus.Delivered);
    }

    // The reviews of a product, newest first. For a guest, userId is null.
    public async Task<ProductReviewsViewModel> GetAsync(int productId, string? userId)
    {
        var reviews = await _db.Reviews.Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
            .Select(r => new ReviewViewModel
            {
                UserId = r.UserId,
                FullName = r.User.FullName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAtUtc = r.CreatedAtUtc
            })
            .ToListAsync();

        var own = reviews.FirstOrDefault(r => r.UserId == userId);
        return new ProductReviewsViewModel
        {
            ProductId = productId,
            Reviews = reviews,
            CanReview = userId != null && await CanReviewAsync(productId, userId),
            HasReviewed = own != null,
            Form = new ReviewFormViewModel { Rating = own?.Rating, Comment = own?.Comment }
        };
    }

    // Adds the customer's review, or changes it. Returns false if the customer did not receive the product.
    public async Task<bool> SaveAsync(int productId, string userId, int rating, string? comment)
    {
        if (!await CanReviewAsync(productId, userId))
        {
            return false;
        }

        var text = (comment ?? string.Empty).Trim();
        if (await UpdateAsync(productId, userId, rating, text))
        {
            return true;
        }

        _db.Reviews.Add(new Review
        {
            ProductId = productId,
            UserId = userId,
            Rating = rating,
            Comment = text,
            CreatedAtUtc = DateTime.UtcNow
        });
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Double click: the other request added the review a moment ago (unique index), so change that one.
            _db.ChangeTracker.Clear();
            if (!await UpdateAsync(productId, userId, rating, text))
            {
                throw; // it was a different problem
            }
        }
        return true;
    }

    // Deletes only the customer's own review.
    public Task DeleteAsync(int productId, string userId)
    {
        return _db.Reviews.Where(r => r.ProductId == productId && r.UserId == userId).ExecuteDeleteAsync();
    }

    private async Task<bool> UpdateAsync(int productId, string userId, int rating, string comment)
    {
        var changed = await _db.Reviews.Where(r => r.ProductId == productId && r.UserId == userId)
            .ExecuteUpdateAsync(set => set
                .SetProperty(r => r.Rating, rating)
                .SetProperty(r => r.Comment, comment)
                .SetProperty(r => r.CreatedAtUtc, DateTime.UtcNow));
        return changed == 1;
    }
}
