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

## Phase 2: Accounts, roles and error pages

### Files that matter

| File | What it does |
|---|---|
| `Controllers/AccountController.cs` | Register, login and logout: receives the form, returns a page or a redirect |
| `Services/AccountService.cs` | Creates a customer, checks a login, logs out, using ASP.NET Core Identity |
| `ViewModels/RegisterViewModel.cs`, `LoginViewModel.cs` | The form fields and their validation messages |
| `Areas/Admin/Controllers/AdminController.cs` | Base class with `[Authorize(Roles = Administrator)]`. Every admin controller inherits from it |
| `Controllers/ErrorController.cs`, `Views/Error/Index.cshtml` | One friendly page for all error codes |
| `Program.cs` | Login path, 403 behavior, cookie settings, antiforgery for every POST, error handling |

### How a request flows: logging in

1. A guest opens `GET /Admin`. `[Authorize]` stops the request, and the server answers 302 to `/Account/Login?ReturnUrl=%2FAdmin`.
2. The login form is sent with `POST /Account/Login`. It contains a hidden antiforgery token.
3. The server checks the token, then the ViewModel rules. If a field is invalid, the form returns with a message next to it.
4. `AccountService` calls Identity, which hashes the typed password and compares it with the stored hash.
5. If it matches, the response sets an encrypted login cookie and redirects to `/Admin`.
6. The browser sends the cookie with every request. `UseAuthentication` reads who the user is, and `UseAuthorization` checks the role.

### Status codes to show

| Action | Result |
|---|---|
| Guest opens `/Admin` | 302 to login |
| Customer opens `/Admin` | 403, access denied page |
| Unknown address | 404 page |
| POST without an antiforgery token | 400 page |
| Crash, for example no database | 500 page without technical details |

### Questions a lecturer might ask

**1. Can someone register as an administrator by adding a Role field to the request?**
No. `RegisterViewModel` has no role property, so an extra field is ignored, and `AccountService` always assigns Customer. The administrator comes only from the seed data.

**2. What is the difference between authentication and authorization?**
Authentication is "who are you?" (the login cookie). Authorization is "are you allowed?" (the role). A guest fails the first and is sent to login. A customer passes the first but fails the second and gets 403. Hiding the Admin button is only for convenience; the server check is the protection.

**3. How are the cookies protected, and why is there also an antiforgery token?**
`HttpOnly` stops JavaScript from reading them, `Secure` sends them only over HTTPS, and `SameSite` limits sending them from other sites. The token proves that the form came from our own page, so another site cannot submit it for a logged-in user (CSRF).

## Phase 2 addition: confirming the email with a 4-digit code

### Files that matter

| File | What it does |
|---|---|
| `Services/AccountService.cs` | Creates the code, checks it, limits attempts, confirms the account |
| `Services/EmailService.cs` | Sends the email through an SMTP server (Gmail), or prints it in the terminal if no email account is configured in development |
| `Views/Account/VerifyEmail.cshtml` | The page where the code is entered |
| `Models/ApplicationUser.cs` | Three new columns: code hash, time sent, number of attempts |

### How a request flows

1. `POST /Account/Register` saves the user with `EmailConfirmed = false` and the hash of a random code. The code itself is sent by email.
2. The browser is redirected to `/Account/VerifyEmail`. The user is not logged in yet, and `RequireConfirmedEmail` blocks login.
3. `POST /Account/VerifyEmail` checks that the code is not older than 10 minutes, counts the attempt, and compares the code with the hash.
4. If it is correct, `EmailConfirmed` becomes true, the code is deleted, and the user is logged in.

### Questions a lecturer might ask

**1. How do you know the email is real?**
Checking the format is not enough. Only someone who can open that mailbox can read the code, so entering it proves that the mailbox exists and belongs to them.

**2. Is a 4-digit code safe? There are only 10,000 options.**
Alone, no. So a code allows 5 attempts, expires after 10 minutes, works once, and a new one can be requested only once a minute. The attempt is counted with one conditional UPDATE in the database, so sending many guesses at the same moment does not give extra attempts.

**3. What if someone registers with another person's email?**
They cannot confirm it without the code. The unconfirmed account does not block the real owner: registering again replaces it.
