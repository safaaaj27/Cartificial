using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels.Admin;

public class CategoryFormViewModel
{
    [Required(ErrorMessage = "Enter a category name.")]
    [StringLength(60, ErrorMessage = "The name can have at most 60 characters.")]
    public string Name { get; set; } = string.Empty;
}

public class CategoryRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ProductCount { get; set; } // not counting removed products
    public int RemovedCount { get; set; }
}
