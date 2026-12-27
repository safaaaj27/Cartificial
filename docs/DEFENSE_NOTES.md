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

## Phase 3: Catalog and product details

### Files that matter

| File | What it does |
|---|---|
| `Controllers/ProductsController.cs` | `Index` = catalog, `Details` = one product |
| `Services/PricingService.cs` | The only place that calculates the current price, including an active discount |
| `Services/CatalogService.cs` | Builds the search query: visible products, words, filters, sorting |
| `ViewModels/CatalogFilterViewModel.cs` | What the shopper can choose, with validation |
| `Views/Products/_Filters.cshtml` | The filter form (GET) |
| `Views/Products/_ProductCard.cshtml`, `_Price.cshtml`, `_BuyButtons.cshtml` | Small reusable parts, so price and buttons look the same everywhere |

### How a request flows: searching

1. The form sends `GET /Products?Search=laptop&MaxPrice=800&Sort=PriceLowToHigh`.
2. ASP.NET puts the values into `CatalogFilterViewModel` and validates them. If the minimum price is above the maximum, the page shows an error and does not search.
3. `CatalogService` starts from the visible products, and `PricingService` adds the current price.
4. Each chosen filter adds one `Where`, and the sort adds an `OrderBy`. Nothing has been read from the database yet.
5. `ToListAsync` sends one SQL SELECT. SQL Server filters and sorts.
6. The view shows the cards and fills the form with the same values, so the filters stay selected.

### Questions a lecturer might ask

**1. Do you load all products and filter them in C#?**
No. The service builds an `IQueryable`, which is only a description of a query. EF Core turns it into one SQL statement with `WHERE` and `ORDER BY`, and it runs at `ToListAsync`.

**2. A laptop costs $999, with a discount to $899. Is it found with a maximum price of $950?**
Yes. Filters and sorting use the current price from `PricingService`, not the original price. A discount counts only between its start and end, so it stops by itself without anyone changing the product.

**3. What happens if someone types the address of a hidden product, or SQL in the search box?**
Hidden and removed products are excluded in the query, so the result is a 404. Search text is sent to SQL Server as a parameter, never joined into the SQL, so it is only text (no SQL injection). Razor also encodes it on the page, so it cannot run as HTML.

## Phase 4: Admin area

### Files that matter

| File | What it does |
|---|---|
| `Areas/Admin/Controllers/` | One controller for each subject: products, categories, discounts, orders, customers. All inherit from `AdminController`, which checks the role |
| `Services/ProductAdminService.cs` | Add, edit, hide, remove, restock and correct stock |
| `Services/ImageService.cs` | Checks and saves uploaded pictures |
| `Services/DiscountService.cs` | Discount rules that need the database: lower than the original price, no overlap |
| `Services/CategoryService.cs`, `OrderService.cs` | Categories; orders and customers |
| `ViewModels/Admin/` | The forms and their validation messages |
| `Areas/Admin/Views/Shared/_AdminLayout.cshtml` | The admin menu, inside the normal page layout |

### How a request flows: adding a discount

1. The admin sends `POST /Admin/Discounts/Create`. `[Authorize]` checks the role, and the antiforgery token is checked.
2. `DiscountCreateViewModel` checks the form: price above 0, end after start, at most 7 days.
3. `DiscountService` opens a transaction, locks the product row, and checks that the price is lower than the original and no other discount overlaps.
4. If a rule is broken, the form returns with a message and nothing is saved.
5. Otherwise the discount is saved, and the browser is redirected to the list (Post/Redirect/Get).
6. The shop shows the new price at once, because `PricingService` reads discounts from the database on every request.

### Questions a lecturer might ask

**1. Why can't the stock be changed in the product edit form?**
Imagine the form is open with stock 10, and a customer buys one. Saving the form would write 10 again and lose the sale. Restocking therefore lets the database add: `Stock = Stock + quantity`. A correction works only if the stock is still the number the admin saw.

**2. How do you check an uploaded image?**
The server checks the size (2 MB) and the first bytes of the file, because a file name and content type can be faked. It creates a random file name itself, so an upload cannot overwrite another file or be saved in a different folder.

**3. What happens to old orders when a product is removed?**
Nothing. Removing only sets `IsDeleted`, and the order has its own copy of the name and price. For the same reason a category with products, even removed ones, cannot be deleted. The foreign key in the database also prevents it.

## Phase 5: Cart and Buy Now

### Files that matter

| File | What it does |
|---|---|
| `Services/CartService.cs` | Finds the visitor's cart; add, change quantity, remove; merges the guest cart at login |
| `Controllers/CartController.cs` | The cart page and its three POST actions |
| `Controllers/CheckoutController.cs` | Shows what will be bought: the whole cart, or one product with Buy Now |
| `ViewModels/CartViewModel.cs` | Line totals, discount, total, and the reason a line cannot be bought |
| `Services/AccountService.cs` | Calls the merge after login and registration |
| `Models/Roles.cs`, `Program.cs` | The "Shopper" rule: everyone except the administrator |

### How a request flows: a guest adds a product and logs in

1. The button sends `POST /Cart/Add` with only the product ID. The price is never sent by the browser.
2. `CartService` checks that the product is visible and in stock.
3. The guest has no cart yet, so the server creates one with a random ID and sends that ID in a cookie. The products are in the database, not in the cookie.
4. The server redirects to `GET /Cart`, which reads the current prices from `PricingService`.
5. The guest clicks "Go to checkout". `[Authorize]` sends them to login, and remembers the address in `ReturnUrl`.
6. After login, the guest cart is moved into the customer's cart, the guest cookie is deleted, and the customer continues to checkout.

### Questions a lecturer might ask

**1. Can a visitor see or change someone else's cart?**
No. A cart number is never sent by the browser. The server finds a customer's cart by the user ID in the encrypted login cookie, and a guest's cart by a random 32-character ID that cannot be guessed.

**2. Why does the cart not store the price?**
The price can change, and a discount can start or end while a product is in the cart. The cart always calculates the current price, with the same `PricingService` as the catalog. The price is stored only in the order, after payment.

**3. Does a product in the cart reserve stock?**
No, otherwise a forgotten cart would block other customers. The cart only checks the stock to give an early message. The final, safe check is made in the database at checkout.

## Phase 6: Checkout, simulated payment and orders

### Files that matter

| File | What it does |
|---|---|
| `Services/CheckoutService.cs` | The most important file: checks everything again, saves the order and reduces the stock in one transaction |
| `Services/PaymentService.cs` | The simulated payment with two demo cards |
| `Controllers/CheckoutController.cs` | Shows the checkout page and turns each result into a page or a redirect |
| `ViewModels/CheckoutViewModel.cs` | The payment form and its validation |
| `Controllers/OrdersController.cs`, `Services/OrderService.cs` | The customer's own orders |
| `Cartificial.Tests/CheckoutTests.cs` | Automated tests on a real SQL Server database |

### How a request flows: Confirm Payment

1. `GET /Checkout` shows the products and the total. The form contains a new `CheckoutId` (GUID) and the displayed total.
2. `POST /Checkout/Confirm`: if this customer already has an order with this `CheckoutId`, that order is shown and nothing changes.
3. The card number, expiry date and security code are validated.
4. `CheckoutService` loads prices, discounts, visibility and stock from the database again. If the total is different from the displayed one, the customer must confirm the new total.
5. `PaymentService` accepts or declines the card. If declined, nothing was changed yet, so the customer can try again.
6. One transaction: insert the order, reduce the stock of each product, remove the products from the cart, commit. If one product is not available, everything is rolled back.
7. The server redirects to `/Orders/Details/5`, so refreshing that page does not send the payment again.

### Demo cards

`4242 4242 4242 4242` succeeds and `4000 0000 0000 0002` is declined. Any future date and any 3 digits work.

### Running the tests

The database container must be running. Then, in the main project folder: `dotnet test`. The tests use their own database, `CartificialAutomatedTests`, and delete it at the end.

### Questions a lecturer might ask

**1. Two customers buy the last unit at the same moment. What happens?**
Both run `UPDATE Products SET Stock = Stock - 1 WHERE Id = 5 AND Stock >= 1`. The database runs one first and locks the row. The second then finds `Stock = 0`, so 0 rows are changed, its transaction is rolled back, and the customer is told why. Reading the stock in C# and then saving would not be safe, because both could read 1.

**2. The customer double-clicks Confirm Payment. Why is there only one order?**
Both requests have the same `CheckoutId`, and it has a unique index. The database accepts only one insert. The second request rolls back, finds the existing order and shows it. Disabling the button in JavaScript is only for convenience.

**3. What do you do with the card number?**
It is only compared with the demo cards in memory. It is not saved in the database, not written to the log, and not sent back to the page after an error. All requests use HTTPS.

## Phase 7: Carti, the AI shopping assistant

### Files that matter

| File | What it does |
|---|---|
| `wwwroot/js/assistant.js` | Sends the question as JSON and shows the answer. Talks only to our server |
| `Controllers/AssistantController.cs` | Receives the question, returns JSON and the correct status code |
| `Services/AiAssistantService.cs` | Chooses the products to send, asks the AI once, and checks the reply |
| `Services/GeminiClient.cs` | The only file that calls the external AI API |
| `Services/PriceLimit.cs` | Finds a limit such as "under $800" in the question, so the server can check it |
| `Cartificial.Tests/AssistantTests.cs`, `GeminiClientTests.cs` | Tests with a fake AI |

### How a request flows: "Laptop under $800 with 16 GB RAM"

1. The browser sends `POST /Assistant/Ask` with `{ "question": "..." }` and the antiforgery token in a header.
2. The controller checks the question: not empty and at most 500 characters. Otherwise it answers 400.
3. `AiAssistantService` loads the visible products and chooses the relevant ones: here, laptops with a current price under $800.
4. `GeminiClient` sends the instructions, the question and these products to Google. The API key is in a request header.
5. The AI returns only JSON: a type, product IDs and a short message.
6. The server does not trust it. It keeps only IDs that it sent, loads them again from the database, and removes hidden products, out-of-stock products, products over the price limit, and everything after the third.
7. The browser gets JSON with names, prices, stock and specifications from the database.

### Status codes

| Code | When |
|---|---|
| 200 | An answer, also "No suitable products were found" |
| 400 | Empty, too long or unreadable question |
| 503 | The AI is unavailable, over its request limit, or its answer cannot be read |
| 504 | The AI did not answer within 15 seconds |

### Showing an AI failure at the defense

Stop the website and start it with `Ai__SimulateFailure=true dotnet run`. Ask a question: the chat shows an error (503). Then buy a product: the shop still works. Start it normally again with `dotnet run`.

### Questions a lecturer might ask

**1. What if the AI invents a product or a price?**
An invented product has an ID that we did not send, so it is dropped. Prices, stock and specifications on the screen always come from the database. If the AI writes a price or a value such as "512 GB" in its text, that sentence is removed. In our tests the real AI once mixed up the storage of two laptops, so this check is needed.

**2. Can a visitor trick the AI into changing a price or an order?**
No. The AI only returns text. It has no connection to the database and no tools, and our code never uses its reply to change anything. The worst result is a strange sentence, which is shown as plain text.

**3. Why does the browser not call the AI directly?**
The browser would need the API key, and anyone could read it in the Developer Tools. On the server the key stays in user-secrets, and the server can also choose the products and check the reply.

### Known limits

The server checks IDs, visibility, stock and price. It cannot check every feature or every word of the AI's text, such as "good for gaming": there it relies on the AI, and the customer sees the real specifications next to the answer. A price limit is recognized only in English.

## Design: fashion shop look

The style is inspired by minimalist fashion shops: black on white, square corners, small uppercase text and big pictures. The logo is plain text and nothing was copied from another shop.

- `wwwroot/css/site.css` contains almost the whole design. It changes Bootstrap's own variables (`--bs-...`), so the pages keep normal Bootstrap classes.
- `Views/Shared/_Layout.cshtml` has the header and footer of every page.
- Each category picture on the home page is the picture of its first visible product, from `CatalogService.GetHomePageAsync`.
- The filters use the HTML element `<details>`, which opens and closes without JavaScript.

### Carti at the side of the page

- `Views/Shared/_ChatButton.cshtml` is the round button and the panel. `_Layout.cshtml` adds it to every shop page, but not to the admin area.
- `Views/Shared/_Chat.cshtml` is the chat itself. The page `/Assistant` uses the same file.
- `wwwroot/js/assistant.js` opens and closes the panel. The conversation comes from our database (see "Bonus: Carti in three languages" below). The cart and checkout always use the current price.
- The icon `wwwroot/images/carti.svg` was drawn for this project.

### Moving pictures, real photos and the admin dashboard

**Files that matter**

- `Views/Home/Index.cshtml`: the slideshow (Bootstrap carousel), the moving row "Most wanted" and the category pictures.
- `wwwroot/js/site.js`: starts the slideshow, handles "Pause motion" and lets sections fade in when they scroll into view.
- `wwwroot/css/site.css`: the slow zoom, the moving row and the fade are CSS animations (`@keyframes`). The heading font is stored in `wwwroot/fonts`.
- `Services/CatalogService.cs`: `GetHomePageAsync` chooses the products. Slideshow: the three newest, then products on sale. Moving row: the most popular. Both use `SearchAsync`, so hidden and removed products never appear and the price comes from `PricingService`.
- `Services/DashboardService.cs`: reads the numbers for `/Admin`: sales, orders, open orders (Pending or Processing), customers, latest orders and products with 5 or fewer in stock.
- `Data/photo-credits.json` and `/Home/Credits`: author and license of every photo.

**How a request flows (`GET /`)**: `HomeController.Index` calls `CatalogService.GetHomePageAsync`, which returns a `HomeViewModel` from the database. The view writes the slides as HTML. After that the movement happens only in the browser and asks the server for nothing.

**Questions a lecturer might ask**

1. *How does the row move without a visible jump?* The view writes the same list twice. The animation moves the row by exactly the width of one list and then starts again, so the second list stands where the first one was. The copy is hidden from screen readers and the keyboard.
2. *What about visitors who do not like movement?* "Pause motion" stops everything. If the computer is set to "reduce motion", nothing moves from the start.
3. *May you use these photos?* Yes. They come from Wikimedia Commons with free licenses, and the site names the author, the license and our changes. For some products the photo shows a very similar model, and the credits page says so.

### The administrator sees a different site

- After login, `AccountController.Login` sends an administrator to `/Admin` and a customer to the shop. If a page asked for the login first, the user goes back to that page.
- The admin area has a black header and a side menu (`Areas/Admin/Views/Shared/_AdminLayout.cshtml`) and no chat.
- In the shop, an administrator sees "Edit product" and "Change stock" instead of "Add to Cart" and "Buy Now" (`_BuyButtons.cshtml`), and a black bar that leads back.
- This is only the look. The protection is `[Authorize(Roles = ...)]` on the controllers: a customer who types `/Admin` gets 403, and an administrator who opens the cart gets 403.

### The name in the header

`Services/UserClaimsFactory.cs` adds the full name to the login cookie as a claim. The cookie is encrypted by the server, so nobody can change the name in the browser. The header reads the claim, so no database query is needed on every page. Someone who logged in before this change sees the email until the next login.

## Phase 10: fixes after the audit

**Files that matter**

- `Services/AiAssistantService.cs`: `SelectRelevant` chooses which products the AI sees. `Singular` turns "smartwatches" into "smartwatch", and `OtherWords` knows that "earbuds" are headphones.
- `Services/CheckoutService.cs`: `ConfirmAsync` compares the products and quantities the customer saw with the cart now, and then the total.
- `ViewModels`: `CartViewModel.Summary` is the short text, for example `3x1,7x2`. `CheckoutViewModel.DisplayedItems` brings it back from the page.
- `wwwroot/css/site.css`: `.stack-table` turns table rows into cards on phones.

**How a request flows (`POST /Checkout/Confirm` after the cart changed in another tab)**: the form sends the old `DisplayedItems`. The service loads the current cart, sees a different summary, and returns `CartChanged`. No payment is tried. The page opens again with the current products and a message.

**Questions a lecturer might ask**

1. *Can a customer cheat by changing `DisplayedItems` or `DisplayedTotal`?* No. They are only compared. What is bought and charged always comes from the database.
2. *Why did the AI say something false, and how did you fix it?* It saw only headphones, because our code had not recognized the word "smartwatch". It could not know about the watches. Now the server sends every category in the question.
3. *Why not send all products every time?* The request stays smaller and the AI has fewer products to mix up. If the server recognizes nothing in the question, it does send all of them.

## Phase 11: demo script, README and Carti's voice

**Files that matter**

- `docs/DEMO_SCRIPT.md`: what to do, see and say in the demo. `README.md`: how to run the project on a new computer.
- `Services/AiAssistantService.cs`: the instructions sent to the AI. The part "How you talk" gives Carti a friendly voice. The rules after it stay stronger.

**How a request flows (a question to Carti)**: `assistant.js` sends JSON to `POST /Assistant/Ask`. `AssistantController` calls `AiAssistantService`, which chooses products from the database. `GeminiClient` adds the key in a header and calls Google. The service checks the reply and the controller returns JSON. Only the wording of the instructions changed, so these checks are the same as before.

**Questions a lecturer might ask**

1. *Can a friendly AI say something false?* Yes, its text can. That is why names, prices, stock and specifications on the screen come from our database, and the instructions forbid facts that are not in the specifications. The instructions lower the risk, they do not remove it.
2. *Where is the API key, and how do you know it did not leak?* In `dotnet user-secrets`, in a folder outside the project. We searched all files and the whole git history for the key and found it 0 times.
3. *How do you know the README works?* The project was cloned into an empty folder and started with its own secrets and a new, empty database.

## 100 products

The products are in `Data/SeedProducts.cs`. They are written to the database when it is created or reset; after that the website reads only the database. No view or service had to change for 100 products, because the count, categories and filters are database queries. Pictures lower on the page load only when you scroll to them (`loading="lazy"`).

*Lecturer question: does Carti get all 100 products?* Only if the question does not name a category or a price limit. Otherwise the server first chooses the relevant ones.

## Confirming the email with a 4-digit code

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
4. If it is correct, `EmailConfirmed` becomes true, the code is deleted, the user is logged in, and the guest cart moves to the account.

### Questions a lecturer might ask

**1. How do you know the email is real?**
Checking the format is not enough. Only someone who can open that mailbox can read the code, so entering it proves that the mailbox exists and belongs to them.

**2. Is a 4-digit code safe? There are only 10,000 options.**
Alone, no. So a code allows 5 attempts, expires after 10 minutes, works once, and a new one can be requested only once a minute. The attempt is counted with one conditional UPDATE in the database, so sending many guesses at the same moment does not give extra attempts.

**3. What if someone registers with another person's email?**
They cannot confirm it without the code. The unconfirmed account does not block the real owner: registering again replaces it.

**4. Why did accounts from before this feature keep working?**
The migration `EmailConfirmationCode` adds the three columns and marks all existing accounts as confirmed. The demo accounts from the seed data are confirmed too, so the demo works without internet.

**5. Where is the email password?**
In `dotnet user-secrets`, like the AI key. It is a Gmail app password, not the normal password, so it can be deleted at any time without changing the Google account.

## Bonus: order emails and cancelling an order

### Files that matter

| File | What it does |
|---|---|
| `Services/OrderEmailService.cs` | Writes the "order is confirmed" and "order is cancelled" emails |
| `Services/EmailService.cs` | Sends them. Demo customers have invented `@example.com` addresses, so their emails are only printed in the terminal |
| `Services/OrderService.cs` | `CancelAsync`: changes the status and puts the products back in stock |
| `Controllers/OrdersController.cs` | `POST /Orders/Cancel/5` |
| `Controllers/CheckoutController.cs` | Sends the confirmation after a new order |

### How a request flows: cancelling

1. The customer clicks "Cancel order" and confirms. The browser sends `POST /Orders/Cancel/5` with the antiforgery token.
2. The controller looks for the order with this number **and** this user. Someone else's order gives 404.
3. `CancelAsync` opens a transaction. One conditional UPDATE sets the status to Cancelled, only if it is still Pending or Processing.
4. If that changed 1 row, the quantity of every product is added back to the stock, and the transaction is committed.
5. Then the email is sent, and the browser is redirected to the order page (Post/Redirect/Get).

### Questions a lecturer might ask

**1. What if the customer clicks Cancel twice, or the administrator ships the order at the same moment?**
The check and the change are one UPDATE. The second click finds no Pending or Processing order, changes 0 rows, and the stock is not touched. If the shipping came first, the cancel is refused.

**2. What happens to an order if the email cannot be sent?**
Nothing. The email is sent after the order is saved. The page then says honestly that the email was not sent. The customer may wait up to 15 seconds if the mail server does not answer.

**3. Does a cancelled order count as a sale?**
No. It stays in the order history, but it does not count in total sales, in what the customer spent, or in popularity. It is also final: the administrator cannot reopen it, because its products are already back in stock.

## Bonus: languages (English, Hebrew, Arabic) and currency ($ / ₪)

### Files that matter

| File | What it does |
|---|---|
| `Resources/Texts.he.resx`, `Texts.ar.resx` | The translations. The key is the English text |
| `Services/Texts.cs` | `T("Cart")` returns the text in the visitor's language, or the English text if there is no translation |
| `Services/CurrencyService.cs` | `Show(price)` displays dollars or shekels |
| `Controllers/PreferencesController.cs` | Saves the two choices in cookies |
| `Views/Shared/_Preferences.cshtml` | The two icons in the header |
| `Program.cs` | `UseRequestLocalization` sets the language of every request |
| `appsettings.json` | `Currency:ShekelsPerDollar`, the exchange rate |

### How a request flows: changing to Hebrew

1. The visitor clicks the globe and chooses עברית. The browser sends `POST /Preferences/Language` with the antiforgery token.
2. The controller accepts only `en`, `he` or `ar`, saves the choice in a cookie, and redirects to the same page.
3. On the next request `UseRequestLocalization` reads the cookie and sets the language (`CurrentUICulture`).
4. The view calls `T("Cart")`, which looks in `Texts.he.resx`. The layout writes `<html lang="he" dir="rtl">` and loads the right-to-left Bootstrap file, so the page is mirrored.

### Questions a lecturer might ask

**1. In which currency is the customer charged?**
Always in US dollars. The database, the checkout and the orders contain only dollars. Shekels are calculated for the screen with one fixed rate, and the cart, checkout and order pages also show the dollar amount. So a changed exchange rate can never change an order.

**2. Why is changing the language a POST and not a link?**
It saves something (a cookie), and in this project GET never changes anything. The antiforgery token also stops another site from changing it.

**3. What happens with a number such as 1,299.50 in a Hebrew form?**
.NET has two settings: `CurrentUICulture` for texts and `CurrentCulture` for numbers. We change only the first one, so numbers in forms are read the same way in every language.

**What is not translated:** product names, descriptions and specifications, and the admin area.

## Bonus: Carti in three languages, with conversation history

### Files that matter

| File | What it does |
|---|---|
| `Models/ChatMessage.cs` | One question and its answer. Table `ChatMessages` |
| `Services/ChatHistoryService.cs` | Finds, saves and deletes the messages of the current visitor |
| `Services/AiAssistantService.cs` | Sends the last 5 messages with a new question, and recognizes Hebrew and Arabic product words |
| `Services/PriceLimit.cs` | Finds "עד 3000 שקל" or "أقل من 800 دولار" in a question |
| `Services/CurrencyService.cs` | Decides if a question is about shekels or dollars |
| `wwwroot/js/assistant.js` | Loads the conversation when the chat opens |

### How a request flows: "ומה הכי קל מביניהם?" (and which is the lightest?)

1. The browser sends `POST /Assistant/Ask` with this question and the ID of the open conversation. It does not send the old messages, so nobody can invent them.
2. The server loads the last 5 messages of this conversation from the database, only if they belong to the visitor: by user ID, or by the random ID in the guest cookie.
3. The products shown in those messages are sent to the AI again, together with the messages and the new question. It is still one AI call.
4. The AI answers in the language of the question. The server checks the reply as before: known IDs, stock, budget, no figures in the text.
5. The question, the answer text and the product **IDs** are saved, and the JSON goes to the browser.
6. On another page the chat asks `GET /Assistant/History`. Prices and stock are read again, so an old answer shows today's price.

### Questions a lecturer might ask

**1. Does the AI itself remember the conversation?**
No. Every call to the AI starts from zero, like every HTTP request. Our server sends the last messages again each time. We also ask Google not to store the conversation (`store = false`).

**2. Can someone read another customer's conversation?**
No. Knowing the ID of a conversation is not enough: every query also filters by the visitor. The server uses the login cookie, or a random 32-character ID in an HttpOnly cookie. After login the guest's messages move to the account, and after logout the chat is empty.

**3. How does the server check a budget in shekels?**
It converts the product price to shekels and compares it with the limit in the question. If the question names no currency, the currency the visitor chose is used.

**A bug we fixed:** choosing English or $ a second time gave status 400. Our script disabled the first button of a form while it was being sent, and a disabled button does not send its value. Now the clicked button is disabled a moment later.

## Bonus: suggestions from past orders, and add to cart from the chat

### Files that matter

| File | What it does |
|---|---|
| `Services/OrderService.cs` | `GetBoughtProductIdsAsync`: the last 10 products this customer bought, without cancelled orders |
| `Services/AiAssistantService.cs` | Sends those products as `pastOrders`, and handles the new answer type `cart` |
| `Controllers/CartController.cs` | `AddFromChat`: the same `CartService.AddAsync` as the normal button, but it answers with JSON |
| `Views/Shared/_Chat.cshtml` | The "Suggestions for me" button, only for logged-in customers |
| `wwwroot/js/assistant.js` | Shows the buttons and sends the click to the server |

### How a request flows: "add the first one to my cart"

1. The question goes to `POST /Assistant/Ask`. The AI answers `{ "type": "cart", "productIds": [16] }`.
2. The server checks the ID in the database: visible and in stock.
3. The server throws away the AI's text and sends our own: "Shall I add this to your cart? Nothing is added until you confirm."
4. The customer sees **Yes, add it** and **No, thanks**. Until now nothing has changed.
5. Only a click on Yes sends `POST /Cart/AddFromChat` with the antiforgery token. `CartService` checks visibility and stock again and adds one piece.

### Questions a lecturer might ask

**1. Can the AI put something in the cart by itself?**
No. `AiAssistantService` does not use `CartService` at all. The AI only returns text. The cart changes only in `CartController`, after the customer's click.

**2. What does the AI company learn about the customer?**
The question, the last messages, and the ID, name and category of products bought before. Never the name, email, user ID, address, dates or prices of orders. The chat tells the customer this.

**3. Why do you not show the AI's own text for a cart proposal?**
Because it could write "I added it for you", and that would be false. A sentence about an action must come from the code that knows what happened.

## Bonus: reviews only by customers who bought the product

### Files that matter

| File | What it does |
|---|---|
| `Models/Review.cs` | One review: product, customer, 1 to 5 stars, text. Table `Reviews` |
| `Services/ReviewService.cs` | Decides who may write a review, and saves, changes and deletes it |
| `Controllers/ProductsController.cs` | `Review` and `DeleteReview`: POST, only for the Customer role |
| `Views/Products/_Reviews.cshtml`, `_ReviewForm.cshtml` | The list, the average and the form on the product page |
| `Data/ApplicationDbContext.cs` | Unique index on product + user, and stars between 1 and 5 |

### How a request flows: a customer saves a review

1. A delivered order shows links to its products. The product page shows the form, because `CanReviewAsync` found a delivered order of this customer with this product.
2. The form is sent to `POST /Products/Review/5` with the antiforgery token. The product is in the address, and the customer is known from the login cookie.
3. Wrong input (no stars, or more than 1000 characters) shows the page again with a message next to the field.
4. `ReviewService.SaveAsync` checks the delivered order **again**, because anybody can send a POST without seeing the form.
5. If the customer already has a review of this product, it is changed. Otherwise a new one is added.
6. Redirect to the product page (Post/Redirect/Get), so refresh does not send it twice.

### Questions a lecturer might ask

**1. Why must the order be delivered?**
A pending order can still be cancelled. Somebody could order, write a review and cancel. Also, a customer cannot judge a product before it arrives.

**2. What happens with a double click on Save?**
Two requests may both see "no review yet" and both try to add one. The unique index lets only one succeed. The other gets a `DbUpdateException`, and then changes the existing review. A test sends 5 requests at the same moment, 10 times.

**3. Can a review contain dangerous HTML?**
It can contain the characters, but Razor shows them as text (`&lt;script&gt;`), so nothing runs. Everybody can read reviews, so only the first name and one letter are shown, for example "Maya H."

## Bonus: forgot password, and the eye icon in password fields

### Files that matter

| File | What it does |
|---|---|
| `Controllers/AccountController.cs` | `ForgotPassword` (asks for the email) and `ResetPassword` (the page that the link opens) |
| `Services/AccountService.cs` | `CreateResetTokenAsync`, `SendResetLinkAsync`, `ResetPasswordAsync` |
| `Program.cs` | `AddDefaultTokenProviders` lets Identity create reset tokens; they work for one hour |
| `Views/Shared/_ShowPasswordButton.cshtml` | The eye icon, used in every form with a password |
| `wwwroot/js/site.js` | A click on the eye changes the field between `type="password"` and `type="text"` |

### How a request flows: a customer forgot the password

1. "Forgot your password?" on the login page opens a form. It is sent to `POST /Account/ForgotPassword`.
2. If the email belongs to a confirmed account, Identity creates a token. The server emails a link with the email and the token.
3. The customer sees the same message whether or not the account exists.
4. The link opens `GET /Account/ResetPassword`. This only shows a form and changes nothing.
5. `POST /Account/ResetPassword` sends the new password. Identity checks the token and the password rules, and saves a new hash.
6. Redirect to login with the message "Your password is changed."

### Questions a lecturer might ask

**1. Why do you not email the old password?**
We cannot: the database has only a hash, and a hash cannot be turned back into the password. Sending a password by email would also be unsafe.

**2. Where is the token saved, and why does the link work only once?**
It is not saved. Identity encrypts the user ID, the time and the user's `SecurityStamp` into the token. Changing the password changes the `SecurityStamp` in the database, so all earlier links stop matching.

**3. Is showing the password with the eye icon a security problem?**
It changes only what is on the user's own screen. The password is sent over HTTPS in the same way, and it is never saved as text.

**4. Why is `AllowedHosts` now `localhost`?**
The link is built from the address of the request. Without this setting, an attacker could send a request with a false Host header, and our email would contain a link to the attacker's site. Now such a request gets 400. A real website would put its own domain there.

**Limit:** the link starts with `https://localhost`, so it opens only on the computer that runs the shop, not on a phone.

## Bonus: shipping address and order status steps

### Files that matter

| File | What it does |
|---|---|
| `ViewModels/CheckoutViewModel.cs` | The address fields and their rules. The postal code is optional |
| `Models/Order.cs` | Five `Shipping...` columns. Migration: `ShippingAddress` |
| `Services/CheckoutService.cs` | Saves the address with the order. `FillLastAddressAsync` suggests the address of the last order |
| `Views/Shared/_ShippingAddress.cshtml` | Shows the address to the customer and to the administrator |
| `Views/Orders/_OrderStatus.cshtml` | The four steps: Pending, Processing, Shipped, Delivered |

### How a request flows

1. `GET /Checkout` shows the form. If the customer ordered before, the last address is already filled in.
2. `POST /Checkout/Confirm` checks the address together with the card. A mistake shows a message next to the field, and nothing is charged.
3. After the payment, the address is saved in the same `INSERT` as the order, inside the checkout transaction.
4. The administrator sees the address in `/Admin/Orders/Details/5` and changes the status there.
5. The customer opens the order again and sees the new step in black.

### Questions a lecturer might ask

**1. Why is the address in the order, and not only in the user's profile?**
It is a snapshot, like the product name and price. If the customer moves, old orders must still show where they were really sent.

**2. Who can see an address?**
The customer who made the order, and the administrator. Order queries filter by the current user's ID, so another customer gets 404. The address is never sent to the AI.

**3. What happened to orders from before this feature?**
The migration gave them an empty address, and the page says "No address was saved with this order."

## Bonus: several chats with Carti, changing the language, and an email for a new order status

### Files that matter

| File | What it does |
|---|---|
| `Models/ChatMessage.cs` | `ConversationId`: messages with the same ID are one chat |
| `Services/ChatHistoryService.cs` | The list of chats, the messages of one chat, and deleting one chat |
| `Services/Texts.cs` | `FindLanguage`: Hebrew letters, Arabic letters or common English words |
| `wwwroot/js/assistant.js` | The buttons "New chat" and "My chats". Remembers the open chat for the next page |
| `Services/OrderEmailService.cs` | `SendStatusAsync`: the email after the administrator changes the status |
| `Models/Order.cs` | `Language`: the customer's language at checkout, for later emails |

### How a request flows: the language changes in the middle of a chat

1. The page is in English, and the customer writes in Hebrew.
2. `AssistantController` asks `FindLanguageAsync`. It uses the language of this question. If that is not clear ("iPhone 15"), it uses the last clear question in this chat, and after that the language of the page.
3. The AI is told to answer in this language, also if the earlier messages are in another one.
4. The JSON also contains words such as "Price" and "Add to Cart" in this language, so the product cards match the answer.

### How a request flows: a new order status

1. The administrator sends `POST /Admin/Orders/SetStatus/5`.
2. One UPDATE changes the status, but not if it is the same or if the order is cancelled.
3. Only if a row changed, `SendStatusAsync` sends the email in the customer's language.
4. If the email fails, the new status stays, and the administrator sees a message about it.

### Questions a lecturer might ask

**1. When is a new chat saved?**
With its first question. "New chat" alone only empties the screen, so the database has no empty chats.

**2. Why is there no separate Conversations table?**
A chat has no data of its own: its title is its first question and its date is its last message. One column is enough.

**3. Why does the order store a language?**
The administrator changes the status, and the admin area is in English. Without the saved language, a customer who shops in Hebrew would get an English email.

## Bonus: the administrator can delete a customer's account

### Files that matter

| File | What it does |
|---|---|
| `Areas/Admin/Controllers/CustomersController.cs` | `Delete`: POST, only for the Administrator role |
| `Services/CustomerService.cs` | Decides how the account is deleted, in one transaction |
| `Program.cs` | `ValidationInterval`: an open login is checked again every minute |

### How a request flows

1. The administrator clicks Delete and confirms. The browser sends `POST /Admin/Customers/Delete/{id}` with the antiforgery token.
2. The controller looks for a user with the Customer role. An administrator or an unknown ID gives 404.
3. If an order is Pending, Processing or Shipped, nothing is deleted and a message explains why.
4. A customer without orders is deleted completely. The cart, chats and reviews go too.
5. For a customer with finished orders, the address in the orders is erased first. Then the account is deleted in the same way. The orders stay, with an empty `UserId`.

### Questions a lecturer might ask

**1. Is the account really deleted from the database, and what happens to its orders?**
Yes, the row in `AspNetUsers` is gone. Orders point to it with a foreign key that has `ON DELETE SET NULL`, so the database empties `UserId` and keeps the order. Sales and popularity still need it. The page shows "Deleted customer".

**2. What if the customer is logged in at that moment?**
The login cookie contains a security stamp. The server compares it with the database every minute. After the deletion it does not match, so the customer is logged out.

**3. Can the same email register again?**
Yes. It becomes a new account and does not see the old orders.

## Bonus: settings page

### Files that matter

| File | What it does |
|---|---|
| `Controllers/SettingsController.cs` | One GET for the page and one POST for each form: name, password, delete |
| `ViewModels/SettingsViewModels.cs` | One small ViewModel for each form |
| `Views/Settings/Index.cshtml` | The page. Language and currency use the existing `PreferencesController` |
| `Services/AccountService.cs` | `ChangeNameAsync`, `ChangePasswordAsync`, `IsPasswordCorrectAsync` |
| `Services/CustomerService.cs` | Deletes the account, the same code as for the administrator |

### How a request flows: changing the password

1. The user clicks their name in the header. `GET /Settings` shows the page. A guest is sent to login.
2. The form is sent to `POST /Settings/Password`. The user ID comes from the login cookie, not from the form.
3. Identity checks the current password and the rules for the new one. A mistake is shown next to the right field.
4. Identity saves the new hash and a new security stamp. `RefreshSignInAsync` gives this browser a new cookie.
5. Redirect to the page with a message. Other devices still have the old stamp and are logged out within a minute.

### Questions a lecturer might ask

**1. Why ask for the current password if the user is already logged in?**
Someone may leave the computer open. Without the current password, a stranger could take over or delete the account.

**2. Can a user change someone else's account by editing the form?**
No. The form contains no user ID. The server uses the ID in the encrypted login cookie.

**3. Why can the email not be changed here?**
The email is the login name, and it was confirmed with a code. A new address would need a new confirmation first.

## Design: arrows on the moving row "Most wanted"

| File | What it does |
|---|---|
| `Views/Home/Index.cshtml` | One button at each end of the row |
| `wwwroot/js/site.js` | A click moves the CSS animation forward or back in time |
| `wwwroot/css/site.css` | `.strip-button`: the round arrows |

No request is sent to the server: all the products of the row are already on the page.

**1. Why does the row never reach an end?** The list is on the page twice. When the first copy has passed, the animation starts again and looks the same.

**2. Why move the animation in time, and not the row itself?** The row already moves by a CSS animation. A second movement would fight with it. Changing its time keeps one movement, and it continues from the new place.

**3. What if a visitor turned off animations on their computer?** Then the row does not move by itself, and the arrows scroll it instead.

## Search and filters, and product pictures in the order emails

| File | What it does |
|---|---|
| `Views/Products/_Filters.cshtml` | The filters on the products page, opened with the Filters button |
| `Views/Shared/_SearchPanel.cshtml` | The search box under the header. The search symbol in `_Layout.cshtml` opens it on every shop page |
| `Services/OrderEmailService.cs` | Writes each order email twice: plain text, and HTML with the pictures |
| `Services/EmailService.cs` | Puts both versions and the picture files in one email |

### How a request flows

**Search from any page:** the form sends `GET /Products?Search=laptop&MaxPrice=800`. `ProductsController.Index` validates the filters and `CatalogService.SearchAsync` builds one database query. The filter form keeps the search in a hidden field, so filtering does not lose it.

**Email after a purchase:** `CheckoutController` saves the order first, then calls `SendConfirmationAsync`. The service loads the order with its products, finds each picture file in `wwwroot`, and writes `<img src="cid:product72">`. `EmailService` attaches the file with the ID `product72`, so the email program knows which picture belongs there. The status and cancellation emails use the same method, so they have pictures too.

### Questions a lecturer might ask

**1. Why are the pictures inside the email, and not links to the site?**
The shop runs on localhost. On the customer's phone, `localhost` is the phone itself, so a link would show a broken picture.

**2. Could a customer put HTML in the email through their name or address?**
No. `ToHtml` encodes every text, so `<b>` is shown as text and never runs as HTML.

**3. What if a picture is missing, or was changed after the order?**
If the file is missing, the row is sent without a picture. If the administrator changed the picture, a later email shows the new one: the order keeps a snapshot of the name and prices, not of the picture.

## Search that forgives spelling mistakes, and the Filters button

| File | What it does |
|---|---|
| `Services/Spelling.cs` | Counts the mistakes between two words and finds the closest known word |
| `Services/CatalogService.cs` | `CorrectSearchAsync` collects the words of the visible products and fixes the search |
| `Controllers/ProductsController.cs` | Searches again with the fixed words, only when the first search found nothing |
| `Views/Products/_Filters.cshtml` | The Filters button (Bootstrap collapse). It shows how many filters are on |

### How a request flows: searching for "labtop"

1. `GET /Products?Search=labtop`. The normal search finds nothing.
2. `CorrectSearchAsync` checks each word. A word that appears in any visible product stays as it is.
3. An unknown word is compared with the words of the shop. "Laptop" needs only one changed letter, so it is chosen.
4. The controller searches again with "Laptop" and the same filters. The page says "Showing results for Laptop."

### Questions a lecturer might ask

**1. How do you decide that two words are similar?**
Levenshtein distance: how many letters must be added, removed or replaced. Swapping two neighbours also counts as one mistake. Up to 3 letters no mistake is allowed, with 4 or 5 letters one, with 6 to 8 two, and from 9 letters three.

**2. Can it show a wrong product?**
It can guess wrong, so the page always says which word it used. Numbers are never changed: "Galaxy S99" does not become "Galaxy S24", because that is another model.

**3. Is this slow, or does it use the AI?**
It does not use the AI. It runs only when the normal search found nothing, and compares a few words with about 100 products in memory. For a very large shop, a search engine or full-text index would be better.
