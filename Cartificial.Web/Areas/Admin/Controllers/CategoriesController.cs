using Cartificial.Web.Services;
using Cartificial.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Areas.Admin.Controllers;

public class CategoriesController : AdminController
{
    private readonly CategoryService _categories;

    public CategoriesController(CategoryService categories)
    {
        _categories = categories;
    }

    // GET: /Admin/Categories
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _categories.GetListAsync());
    }

    // GET: /Admin/Categories/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new CategoryFormViewModel());
    }

    // POST: /Admin/Categories/Create
    [HttpPost]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var error = await _categories.CreateAsync(model.Name);
        if (error != null)
        {
            ModelState.AddModelError(nameof(model.Name), error);
            return View(model);
        }
        TempData["Message"] = "The category was added.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Categories/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categories.FindAsync(id);
        return category == null ? NotFound() : View(new CategoryFormViewModel { Name = category.Name });
    }

    // POST: /Admin/Categories/Edit/5
    [HttpPost]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        var category = await _categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var error = await _categories.RenameAsync(category, model.Name);
        if (error != null)
        {
            ModelState.AddModelError(nameof(model.Name), error);
            return View(model);
        }
        TempData["Message"] = "The category was renamed.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Categories/Delete/5
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }

        var error = await _categories.DeleteAsync(category);
        if (error == null)
        {
            TempData["Message"] = "The category was deleted.";
        }
        else
        {
            TempData["Error"] = error;
        }
        return RedirectToAction(nameof(Index));
    }
}
