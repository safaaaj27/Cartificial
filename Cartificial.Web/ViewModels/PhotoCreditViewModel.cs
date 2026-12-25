namespace Cartificial.Web.ViewModels;

// One line of Data/photo-credits.json. The free licenses require us to name the author.
public class PhotoCreditViewModel
{
    public string Product { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string License { get; set; } = string.Empty;
    public string LicenseUrl { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Shows { get; set; } = string.Empty; // filled in when the photo shows a similar model
}
