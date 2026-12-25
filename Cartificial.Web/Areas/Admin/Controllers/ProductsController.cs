using Cartificial.Web.Services;
using Cartificial.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Cartificial.Web.Areas.Admin.Controllers;

public class ProductsController : AdminController
{
    private readonly ProductAdminService _products;
    private readonly CatalogService _catalog;
    private readonly ImageService _images;

    public ProductsController(ProductAdminService products, CatalogService catalog, ImageService images)
    {
        _products = products;
        _catalog = catalog;
        _images = images;
    }

    // GET: /Admin/Products
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _products.GetListAsync());
    }

    // GET: /Admin/Products/Create
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadCategoriesAsync();
        return View(new ProductCreateViewModel());
    }

    // POST: /Admin/Products/Create
    [HttpPost]
    public async Task<IActionResult> Create(ProductCreateViewModel model)
    {
        if (model.Image == null)
        {
            ModelState.AddModelError(nameof(model.Image), "Choose an image.");
        }
        await CheckImageAsync(model.Image);

        if (ModelState.IsValid)
        {
            var error = await _products.CreateAsync(model);
            if (error == null)
            {
                TempData["Message"] = $"{model.Name} was added.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, error);
        }

        await LoadCategoriesAsync();
        return View(model);
    }

    // GET: /Admin/Products/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _products.GetForEditAsync(id);
        if (model == null)
        {
            return NotFound();
        }
        await LoadCategoriesAsync();
        return View(model);
    }

    // POST: /Admin/Products/Edit/5
    [HttpPost]
    public async Task<IActionResult> Edit(int id, ProductEditViewModel model)
    {
        var current = await _products.GetForEditAsync(id);
        if (current == null)
        {
            return NotFound();
        }
        await CheckImageAsync(model.Image);

        if (ModelState.IsValid)
        {
            var error = await _products.UpdateAsync(id, model);
            if (error == null)
            {
                TempData["Message"] = $"{model.Name} was saved.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, error);
        }

        model.CurrentImagePath = current.CurrentImagePath;
        await LoadCategoriesAsync();
        return View(model);
    }

    // POST: /Admin/Products/SetHidden/5
    [HttpPost]
    public async Task<IActionResult> SetHidden(int id, bool hidden)
    {
        if (!await _products.SetHiddenAsync(id, hidden))
        {
            return NotFound();
        }
        TempData["Message"] = hidden ? "The product is now hidden from the shop." : "The product is visible again.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Products/Remove/5
    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        if (!await _products.RemoveAsync(id))
        {
            return NotFound();
        }
        TempData["Message"] = "The product was removed. Old orders still show it.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Products/Stock/5
    [HttpGet]
    public async Task<IActionResult> Stock(int id)
    {
        var model = await _products.GetStockAsync(id);
        return model == null ? NotFound() : View(model);
    }

    // POST: /Admin/Products/Restock/5
    [HttpPost]
    public async Task<IActionResult> Restock(int id, RestockViewModel model)
    {
        var error = ModelState.IsValid ? await _products.RestockAsync(id, model.Quantity!.Value) : FirstError();
        return BackToStock(id, error);
    }

    // POST: /Admin/Products/CorrectStock/5
    [HttpPost]
    public async Task<IActionResult> CorrectStock(int id, CorrectStockViewModel model)
    {
        var error = ModelState.IsValid
            ? await _products.CorrectStockAsync(id, model.NewStock!.Value, model.ExpectedStock)
            : FirstError();
        return BackToStock(id, error);
    }

    // The stock page always reloads, so it shows the real number from the database.
    private IActionResult BackToStock(int id, string? error)
    {
        if (error == null)
        {
            TempData["Message"] = "The stock was updated.";
        }
        else
        {
            TempData["Error"] = error;
        }
        return RedirectToAction(nameof(Stock), new { id });
    }

    private async Task CheckImageAsync(IFormFile? image)
    {
        var error = image == null ? null : await _images.ValidateAsync(image);
        if (error != null)
        {
            ModelState.AddModelError(nameof(ProductEditViewModel.Image), error);
        }
    }

    private async Task LoadCategoriesAsync()
    {
        ViewData["Categories"] = new SelectList(await _catalog.GetCategoriesAsync(), "Id", "Name");
    }
}
