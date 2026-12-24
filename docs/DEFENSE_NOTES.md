# Defense notes

## Phase 1: Foundation

### Files that matter

| File | What it does |
|---|---|
| `Program.cs` | Starts the app: registers services, then sets the order in which each request is processed |
| `Models/` | One class per database table |
| `Data/ApplicationDbContext.cs` | Connects the classes to the database and defines the database rules |
| `Data/Migrations/` | Generated code that creates the tables |
| `Data/SeedData.cs`, `Data/SeedProducts.cs` | Insert the demo data once, in development only |
| `Services/CatalogService.cs` | Decides which products are visible and counts them |
| `Controllers/HomeController.cs` | Receives the home page request |
| `ViewModels/HomeViewModel.cs` | Holds exactly what the home page needs |
| `Views/Home/Index.cshtml` | Turns the ViewModel into HTML |

### How a request flows: opening the home page

1. The browser sends `GET https://localhost:7240/`. Plain HTTP is redirected to HTTPS with status 307.
2. Routing chooses the default: `HomeController`, action `Index`.
3. ASP.NET creates the controller and gives it a `CatalogService` (dependency injection).
4. `CatalogService` asks the `DbContext` for the count. EF Core translates the LINQ query to `SELECT COUNT(*)` with the visibility conditions.
5. The controller passes a `HomeViewModel` to the view.
6. Razor creates the HTML, and the browser receives it with status 200.

### Compared with the labs

- The lab used `SqlConnection` and `SqlCommand`. EF Core still sends SQL, but writes it for us from LINQ.
- Models, ViewModels, controllers and `Program.cs` work as in the labs.

### Questions a lecturer might ask

**1. Why are there rules in the database if C# also validates?**
C# validation (added with the forms in later phases) gives friendly messages. The database is the last protection: even with a bug or two simultaneous requests, `Stock >= 0` cannot be broken. The unique index on `CheckoutId` prevents two orders from one checkout.

**2. Why does OrderItem store the product name and price again?**
It is a snapshot of the purchase. If the admin later changes the price or name, the old order must still show what the customer actually bought and paid. For the same reason, removing a product only sets `IsDeleted`.

**3. Where is the database password?**
In `dotnet user-secrets`, a file outside the project folder, so it is not in git. User-secrets is not encrypted; it is meant for development only. User passwords are different: Identity stores only a hash of them in the database.
