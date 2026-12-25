using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

// Methods that can fail return an error message, or null on success.
public class CategoryService
{
    private const string NameTaken = "A category with this name already exists.";
    private readonly ApplicationDbContext _db;

    public CategoryService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<CategoryRowViewModel>> GetListAsync()
    {
        return _db.Categories.OrderBy(c => c.Name)
            .Select(c => new CategoryRowViewModel
            {
                Id = c.Id,
                Name = c.Name,
                ProductCount = c.Products.Count(p => !p.IsDeleted),
                RemovedCount = c.Products.Count(p => p.IsDeleted)
            })
            .ToListAsync();
    }

    public Task<Category?> FindAsync(int id)
    {
        return _db.Categories.FirstOrDefaultAsync(c => c.Id == id);
    }

    public Task<string?> CreateAsync(string name)
    {
        var category = new Category { Name = name.Trim() };
        _db.Categories.Add(category);
        return SaveNameAsync(category);
    }

    public Task<string?> RenameAsync(Category category, string name)
    {
        category.Name = name.Trim();
        return SaveNameAsync(category);
    }

    private async Task<string?> SaveNameAsync(Category category)
    {
        if (await _db.Categories.AnyAsync(c => c.Name == category.Name && c.Id != category.Id))
        {
            return NameTaken;
        }
        try
        {
            await _db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException)
        {
            return NameTaken; // the unique index: the same name was saved a moment ago
        }
    }

    public async Task<string?> DeleteAsync(Category category)
    {
        const string notEmpty = "This category contains products, so it cannot be deleted. "
            + "Removed products count too, because old orders still use them.";

        if (await _db.Products.AnyAsync(p => p.CategoryId == category.Id))
        {
            return notEmpty;
        }
        try
        {
            _db.Categories.Remove(category);
            await _db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException)
        {
            return notEmpty; // the foreign key: a product was added a moment ago
        }
    }
}
