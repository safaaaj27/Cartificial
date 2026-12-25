namespace Cartificial.Web.ViewModels;

public class HomeViewModel
{
    public int ProductCount { get; set; }
    public List<CategoryCountViewModel> Categories { get; set; } = new();
}

public class CategoryCountViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ProductCount { get; set; }
    public string? ImagePath { get; set; } // the picture of one visible product
}
