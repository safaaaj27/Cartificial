using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

public class CatalogService
{
    private readonly ApplicationDbContext _db;

    public CatalogService(ApplicationDbContext db)
    {
        _db = db;
    }

    // The single definition of "visible to shoppers".
    public IQueryable<Product> VisibleProducts()
    {
        return _db.Products.Where(p => !p.IsHidden && !p.IsDeleted);
    }

    public async Task<HomeViewModel> GetHomePageAsync()
    {
        return new HomeViewModel
        {
            ProductCount = await VisibleProducts().CountAsync(),
            Categories = await _db.Categories
                .OrderBy(c => c.Name)
                .Select(c => new CategoryCountViewModel
                {
                    Name = c.Name,
                    ProductCount = c.Products.Count(p => !p.IsHidden && !p.IsDeleted)
                })
                .ToListAsync()
        };
    }
}
