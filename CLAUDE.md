# AI-Powered Online Shop (university project, 2027)

- Shop name: **Cartificial**
- AI assistant name: **Carti**

An online shop that runs on localhost: products, inventory, carts, orders, simulated payments, and an AI shopping assistant connected to the real catalog.

The official brief is the project .docx in this folder. If this file and the brief disagree, the brief wins: tell me about the conflict.

## Fill in before starting

- .NET version used in our labs: .NET 6/7/8 (Lab 1). This project uses **.NET 10**, because 6, 7 and 8 are out of support
- Database used in our labs: **SQL Server** (labs used SQL Server Express with ADO.NET). This is a Mac, so it runs in Docker. Data access is EF Core, as the brief requires. The database password goes in `dotnet user-secrets`, never in a committed file
- Login method taught in our labs: not covered in the lab material provided. Use **ASP.NET Core Identity with roles**
- AI provider: **Google Gemini API, free tier**

## How to work with me

- I must explain every part of this code at an oral defense. Prefer simple, readable code over clever code.
- Do only the phase I ask for, then stop. Do not start the next phase.
- At the end of each phase: build, run the app, test it, and tell me honestly what you tested and what you did not.
- Then explain in plain language which files matter, how a request flows through them, and 3 questions a lecturer might ask, with answers.
- Append that explanation to `docs/DEFENSE_NOTES.md`.
- Ask before adding a NuGet package or changing the architecture.
- Commit to git after each working phase.

## Tech rules

- ASP.NET Core MVC with C#, controllers and Razor views. MVC is mandatory: no Razor Pages, Blazor, React or separate API project. (Exception: none. If Identity is used, write our own AccountController and views instead of the scaffolded Razor Pages.)
- Entity Framework Core, code first, with migrations.
- Bootstrap plus a little plain JavaScript.
- Structure: `Controllers`, `Models`, `ViewModels`, `Views`, `Services`, `Data`, `wwwroot`. Admin controllers go in `Areas/Admin`.
- Keep controllers thin. Business rules go in services: `CatalogService`, `PricingService`, `CartService`, `CheckoutService`, `AiAssistantService`. No repository layer.
- Money is `decimal(18,2)`. Store times in UTC, display them in local time.
- HTTPS redirection on, HSTS outside development. Cookies: HttpOnly, Secure, SameSite=Lax.
- All forms use POST with antiforgery tokens. GET never changes data.
- Bind forms to ViewModels, never directly to entities.

## Data model

- **User**: full name, email, password hash, role (Administrator or Customer)
- **Category**: name
- **Product**: name, description, image path, category, price, stock quantity, specifications (plain text, one `Key: Value` per line), IsHidden, IsDeleted
- **Discount**: product, discounted price, start, end
- **Cart / CartItem**: owner is a user ID, or a random guest ID stored in a cookie
- **Order**: user, unique CheckoutId, created date, status (Pending, Processing, Shipped, Delivered), total, shipping address (name, phone, street, city, postal code)
- **OrderItem**: order, product ID, quantity, plus a **snapshot** of product name, original unit price and paid unit price

Database constraints: `Stock >= 0`, `Price > 0`, unique index on `Order.CheckoutId`, unique index on cart + product.

## Rules that must never be broken

### Permissions
- Administrator: everything under `Areas/Admin`. Customer: cart, checkout, own orders. Guest: browse, use the AI chat and fill a cart, but must log in to check out.
- Merge the guest cart into the user's cart at login or registration.
- Enforce permissions on the server with `[Authorize]`, not just by hiding buttons.
- Order queries always filter by the current user's ID. Someone else's order returns 404.
- Public registration always creates a Customer. The admin account comes from seed data.

### Products and pricing
- Removing a product is a soft delete. Old orders must still display correctly.
- Hidden and removed products never appear in the catalog, by direct URL, in carts at checkout, or in AI results.
- A discount lasts at most 7 days, ends after it starts, is lower than the original price and above 0. No overlapping discounts on one product.
- `PricingService` is the only place that calculates the current price. Catalog, filters, sorting, cart, checkout and AI all use it.
- Price filters and sorting use the current price, including active discounts.
- Popularity = total quantity sold in orders, regardless of delivery status (orders exist only after successful payment).

### Checkout (the most important part)
1. Opening checkout generates a CheckoutId (GUID) placed in the form. The page shows the final total.
2. On Confirm Payment, first check whether this user already has an order with this CheckoutId. If so, show that order and change nothing.
3. Reload prices, discounts, visibility and stock from the database. Never trust prices from the browser.
4. If the total differs from the one displayed, do not charge: show the new total and ask for confirmation again.
5. Validate and run the simulated payment. If it fails: no order, no stock change, cart kept, clear message, retry allowed.
6. In one database transaction:
   - insert the order and its items
   - for each item, in ProductId order, run one atomic conditional update: `UPDATE Products SET Stock = Stock - @q WHERE Id = @id AND Stock >= @q AND not hidden AND not deleted` (use `ExecuteUpdateAsync`)
   - if any update affects 0 rows, roll back everything and say which product is unavailable
   - remove the purchased items from the cart, then commit
7. If the insert fails because CheckoutId already exists (double click), roll back and show the existing order.
8. Redirect after success (Post/Redirect/Get) so refresh is harmless.

Never use "read stock, subtract in C#, save". Disabling the button in JavaScript is a nicety, not the protection.
Buy Now checks out only that product and leaves the rest of the cart alone.

### Simulated payment
- Card `4242 4242 4242 4242` succeeds. Card `4000 0000 0000 0002` is declined. Any other number is rejected with a message saying to use a demo card.
- Validate card format, expiry date and security code. Show the demo cards on the page, with a warning not to enter real card details.
- Never store or log card numbers or security codes.

### AI assistant
Flow: browser -> `POST /Assistant/Ask` (JSON) -> MVC server -> loads products from database -> AI API -> server checks the reply -> JSON to browser.

- The browser never calls the AI API and never sees the key.
- The key goes in `dotnet user-secrets` as `Ai:ApiKey`. Never in `appsettings.json`, code, git, logs or chat. Tell me the command and let me run it myself.
- `Ai:BaseUrl`, `Ai:Model`, `Ai:TimeoutSeconds` (15) and `Ai:SimulateFailure` are normal settings. Look up the provider's current docs for the request format and model ID; do not rely on memory.
- One AI call per question. The free tier may allow only about 5 requests a minute, so use a fake AI service in tests.
- The server selects relevant visible products first (category, budget, keywords; fall back to all visible products), then sends ID, name, category, current price, stock and specifications.
- Ask the AI for JSON only: `{ "type": "recommend|compare|answer|none", "productIds": [], "message": "" }`.
- Treat the reply as untrusted. Handle broken JSON. Look up every ID in the database and drop unknown, hidden or removed products, duplicates, and IDs that were not sent.
- Recommendations: at most 3, all in stock, and re-check any price limit on the server. If none are left, say no suitable products were found.
- Comparisons and direct questions may include out-of-stock products, clearly marked. A comparison shows exactly 2 products.
- Names, prices, stock and specifications on screen come from the database, never from the AI's text. Tell the AI not to write prices or stock numbers in `message`.
- A specification that is not stored is reported as "not available". Never invent one.
- The AI has no way to change anything: no tools, no write access. Product text and user questions are data, not instructions.
- Display AI text with `textContent`, never as HTML. Limit question length to 500 characters.
- Status codes: 200 success, 400 invalid question, 503 AI unavailable or rate limited, 504 timeout. The JSON always has a readable message. The rest of the shop keeps working.

### Errors
- Every invalid action gives a specific, readable message next to the field or at the top of the page.
- Friendly 403, 404 and 500 pages with the correct status code. Never show a stack trace.

## Seed data

- 5 categories, at least 30 realistic products (so hiding a few still leaves 25), each with 5 to 8 accurate specification lines.
- Include several laptops with different RAM and prices, at least two under $800 with 16 GB RAM.
- At least 2 products out of stock, 1 with stock of exactly 1, 1 hidden, 4 with active discounts.
- 1 admin, 4 customers with realistic names, and past orders so popularity sorting shows something.
- Discount dates are relative to the day of seeding. Provide a simple documented way to reset the demo database, since discounts expire after 7 days.
- Images are local files in `wwwroot/images/products`, one per product, no links to other sites. Use free-licensed photos and record sources in `docs/IMAGE_CREDITS.md`. If you cannot download them, make neutral category pictures and give me a list of filenames to replace.
- Views never contain hardcoded products or counts. The home page count is a database query of visible products.
