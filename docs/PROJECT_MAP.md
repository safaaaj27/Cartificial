# Project map: every file, where it is and what it is

How the code works, with lecturer questions, is in `DEFENSE_NOTES.md`. This file only says **what is where**.

## The big picture

```
Cartificial/
├── Cartificial.Web/       the website
│   ├── Program.cs         starts everything
│   ├── Controllers/       receive the request from the browser
│   ├── Services/          the rules of the shop (the important code)
│   ├── Data/              the database connection, demo data, migrations
│   ├── Models/            the database tables as C# classes
│   ├── ViewModels/        what a page or a form needs
│   ├── Views/             the HTML pages
│   ├── Areas/Admin/       the administrator's controllers and pages
│   ├── Resources/         Hebrew and Arabic translations
│   └── wwwroot/           CSS, JavaScript, pictures, fonts
├── Cartificial.Tests/     automated tests
└── docs/                  documents
```

**How a request travels:** browser → Controller → Service → database → ViewModel → View → browser.

## I want to find...

| What | Where |
|---|---|
| The price and the discounts | `Services/PricingService.cs` |
| Checkout, stock, double click | `Services/CheckoutService.cs` |
| The demo cards | `Services/PaymentService.cs` |
| The cart | `Services/CartService.cs` |
| Search, filters, sorting | `Services/CatalogService.cs` |
| Fixing spelling mistakes in the search | `Services/Spelling.cs` |
| Carti, the AI | `Services/AiAssistantService.cs` (rules), `Services/GeminiClient.cs` (connection to Google) |
| Login, registration, forgot password | `Controllers/AccountController.cs`, `Services/AccountService.cs` |
| Emails | `Services/OrderEmailService.cs` (orders), `Services/AccountService.cs` (code and link), `Services/EmailService.cs` (sending) |
| Who may do what | `[Authorize]` above the controllers, `Areas/Admin/Controllers/AdminController.cs`, `Models/Roles.cs` |
| Database tables and rules | `Models/`, `Data/ApplicationDbContext.cs` |
| Demo products and accounts | `Data/SeedProducts.cs`, `Data/SeedData.cs` |
| The header and footer | `Views/Shared/_Layout.cshtml` |
| Colors and design | `wwwroot/css/site.css` |
| Translations | `Resources/Texts.he.resx`, `Resources/Texts.ar.resx` |
| Cookies, HTTPS, order of the request steps | `Program.cs` |

The paths in this table start in `Cartificial.Web/`.

---

# Cartificial.Web

## Main folder

| File | What it is |
|---|---|
| `Program.cs` | The start of the website: registers the services, sets login, cookies, HTTPS, languages and error pages |
| `Cartificial.Web.csproj` | .NET version and NuGet packages |
| `appsettings.json` | Normal settings: AI model and timeout, exchange rate, email server. No secrets |
| `appsettings.Development.json` | Settings for this computer, with the passwords of the demo accounts |
| `Properties/launchSettings.json` | The address https://localhost:7240 |

## Controllers/

| File | Address | What it does |
|---|---|---|
| `HomeController.cs` | `/` | Home page and photo credits |
| `ProductsController.cs` | `/Products` | Catalog, product page, reviews |
| `CartController.cs` | `/Cart` | Show, add, change and remove. Guests and customers |
| `CheckoutController.cs` | `/Checkout` | Checkout page and payment. Customers only |
| `OrdersController.cs` | `/Orders` | The customer's own orders, and cancelling |
| `AccountController.cs` | `/Account` | Register, email code, login, logout, forgot password |
| `SettingsController.cs` | `/Settings` | Name, password, delete my account |
| `AssistantController.cs` | `/Assistant` | The chat with Carti: ask, old chats, delete a chat |
| `PreferencesController.cs` | `/Preferences` | Saves language and currency in a cookie |
| `ErrorController.cs` | `/Error` | Friendly error pages such as 403, 404 and 500 |

## Services/

| File | What it does |
|---|---|
| `PricingService.cs` | The only place that decides the current price |
| `CatalogService.cs` | Which products are visible, search, filters, sorting, home page |
| `Spelling.cs` | Finds the word the shopper meant: "labtop" → "laptop" |
| `CartService.cs` | The cart of a guest or customer, and joining them at login |
| `CheckoutService.cs` | Turns a cart into an order in one transaction |
| `PaymentService.cs` | The simulated payment with the demo cards |
| `OrderService.cs` | Reads orders, changes the status, cancels |
| `OrderEmailService.cs` | Writes the order emails, with product pictures |
| `EmailService.cs` | Sends an email through Gmail, or prints it in the terminal |
| `AccountService.cs` | Registration, email code, login, passwords, name |
| `CustomerService.cs` | Deletes a customer's account |
| `ReviewService.cs` | Reviews: only for customers who received the product |
| `AiAssistantService.cs` | Carti: chooses products for the AI, asks once, checks the reply |
| `IAiClient.cs` | The interface of the AI connection. Tests use a fake one |
| `GeminiClient.cs` | The real connection to Google Gemini |
| `ChatHistoryService.cs` | Saves and finds the visitor's conversations |
| `PriceLimit.cs` | Finds a limit such as "under $800" in a question |
| `CurrencyService.cs` | Shows prices in dollars or shekels |
| `Texts.cs` | Translates: `T("English text")` |
| `UserClaimsFactory.cs` | Puts the user's name in the login cookie, for the header |
| `ProductAdminService.cs` | Administrator: add, edit, hide, remove products, change stock |
| `ImageService.cs` | Administrator: checks and saves uploaded pictures |
| `CategoryService.cs` | Administrator: categories |
| `DiscountService.cs` | Administrator: discounts |
| `DashboardService.cs` | Administrator: the numbers on the start page |

## Models/ (the database tables)

| File | What it is |
|---|---|
| `ApplicationUser.cs` | A user (table `AspNetUsers`) |
| `Roles.cs` | The role names Administrator and Customer. Not a table |
| `Category.cs` | A category |
| `Product.cs` | A product: price, stock, specifications, hidden, deleted |
| `Discount.cs` | A lower price between two dates |
| `Cart.cs`, `CartItem.cs` | A cart and the products in it |
| `Order.cs`, `OrderItem.cs` | An order and its products, with a copy of the name, prices and address |
| `OrderStatus.cs` | Pending, Processing, Shipped, Delivered, Cancelled. Not a table |
| `Review.cs` | A review with stars |
| `ChatMessage.cs` | One question to Carti and the answer |

## Data/

| File | What it is |
|---|---|
| `ApplicationDbContext.cs` | The connection between C# and the database, and the database rules (for example stock is never below 0) |
| `SeedData.cs` | Creates the demo database: accounts, orders, discounts |
| `SeedProducts.cs` | The demo products and categories |
| `photo-credits.json` | Who took each photo |
| `Migrations/` | The steps that build the database. EF Core creates these files |

Each migration also has a `.Designer.cs` file, made automatically.

| Migration | What it added |
|---|---|
| `20261224173119_InitialCreate.cs` | The first tables |
| `20261225161858_EmailConfirmationCode.cs` | The 4-digit email code |
| `20261225213904_ChatHistory.cs` | Saved chat messages |
| `20261225220738_Reviews.cs` | Reviews |
| `20261225230042_ShippingAddress.cs` | The address in an order |
| `20261225231200_ConversationsAndOrderLanguage.cs` | Several chats, and the language of an order |
| `20261226164955_KeepOrdersOfDeletedCustomers.cs` | Orders stay when an account is deleted |
| `ApplicationDbContextModelSnapshot.cs` | How the database looks now, for the next migration |

## ViewModels/

| File | For which page |
|---|---|
| `HomeViewModel.cs` | Home page |
| `CatalogViewModel.cs`, `CatalogFilterViewModel.cs` | Products page, and its search and filters |
| `ProductCardViewModel.cs` | One product in a list |
| `ProductDetailsViewModel.cs` | Product page |
| `ReviewViewModels.cs` | Reviews and the review form |
| `CartViewModel.cs` | Cart |
| `CheckoutViewModel.cs` | Checkout form: address, card, total |
| `OrderRowViewModel.cs` | One order in a list |
| `RegisterViewModel.cs`, `VerifyEmailViewModel.cs`, `LoginViewModel.cs` | Registration, email code, login |
| `ForgotPasswordViewModel.cs`, `ResetPasswordViewModel.cs` | Forgot password |
| `SettingsViewModels.cs` | Settings |
| `AssistantViewModels.cs` | The JSON of the chat |
| `PhotoCreditViewModel.cs` | Photo credits |
| `ErrorViewModel.cs` | Error pages |
| `Admin/ProductCreateViewModel.cs`, `Admin/ProductEditViewModel.cs` | Add and edit a product |
| `Admin/ProductRowViewModel.cs` | One row in the admin product list |
| `Admin/StockViewModels.cs` | Change stock |
| `Admin/CategoryViewModels.cs`, `Admin/DiscountViewModels.cs` | Categories, discounts |
| `Admin/CustomerViewModels.cs`, `Admin/DashboardViewModel.cs` | Customers, start page |

## Views/ (the pages)

A name that starts with `_` is a part of a page, not a whole page.

| File | What it shows |
|---|---|
| `Home/Index.cshtml` | Home page: slideshow, "Most wanted", categories |
| `Home/Credits.cshtml` | Photo credits |
| `Products/Index.cshtml` | All products |
| `Products/_Filters.cshtml` | The Filters button and the filters |
| `Products/_ProductCard.cshtml` | One product in the list |
| `Products/_BuyButtons.cshtml` | Add to Cart and Buy Now |
| `Products/Details.cshtml` | One product |
| `Products/_Reviews.cshtml`, `Products/_ReviewForm.cshtml` | Reviews and the review form |
| `Cart/Index.cshtml` | Cart |
| `Checkout/Index.cshtml` | Address and payment |
| `Orders/Index.cshtml`, `Orders/Details.cshtml` | My orders, one order |
| `Orders/_OrderStatus.cshtml` | The status steps of an order |
| `Account/Register.cshtml`, `Account/VerifyEmail.cshtml`, `Account/Login.cshtml` | Registration, email code, login |
| `Account/ForgotPassword.cshtml`, `Account/ResetPassword.cshtml` | Forgot password |
| `Settings/Index.cshtml` | Settings |
| `Assistant/Index.cshtml` | Carti on a full page |
| `Error/Index.cshtml` | Error page |
| `Shared/_Layout.cshtml` | The frame of every page: header and footer |
| `Shared/_SearchPanel.cshtml` | The search box under the header |
| `Shared/_Preferences.cshtml` | The language and currency icons |
| `Shared/_Chat.cshtml`, `Shared/_ChatButton.cshtml` | The chat, and its round button |
| `Shared/_Price.cshtml` | A price, with the old price when there is a discount |
| `Shared/_OrderItems.cshtml`, `Shared/_ShippingAddress.cshtml` | The products and the address of an order |
| `Shared/_ShowPasswordButton.cshtml` | The eye in a password field |
| `Shared/_ValidationScriptsPartial.cshtml` | Loads the scripts that check a form in the browser |
| `_ViewStart.cshtml`, `_ViewImports.cshtml` | Say which layout is used and which names every page knows |

## Areas/Admin/ (administrator only)

| Controller in `Controllers/` | Pages in `Views/` | What it does |
|---|---|---|
| `AdminController.cs` | - | The permission check. All the others inherit it |
| `DashboardController.cs` | `Dashboard/Index.cshtml` | Start page with numbers |
| `ProductsController.cs` | `Products/Index.cshtml`, `Create.cshtml`, `Edit.cshtml`, `Stock.cshtml`, `_ProductFields.cshtml` | Products and stock |
| `CategoriesController.cs` | `Categories/Index.cshtml`, `Create.cshtml`, `Edit.cshtml` | Categories |
| `DiscountsController.cs` | `Discounts/Index.cshtml`, `Create.cshtml` | Discounts |
| `OrdersController.cs` | `Orders/Index.cshtml`, `Details.cshtml` | All orders, change the status |
| `CustomersController.cs` | `Customers/Index.cshtml`, `Details.cshtml` | Customers, delete an account |

Shared parts: `Views/Shared/_AdminLayout.cshtml` (side menu) and `Views/Shared/_OrderTable.cshtml` (list of orders). `_ViewStart.cshtml` and `_ViewImports.cshtml` do the same as in the shop.

## Resources/

| File | What it is |
|---|---|
| `Texts.he.resx` | Hebrew |
| `Texts.ar.resx` | Arabic |
| `Texts.resx` | Empty on purpose: English is written in the code itself |

## wwwroot/ (files the browser downloads)

| File | What it is |
|---|---|
| `css/site.css` | The design of the shop |
| `js/site.js` | Password eye, arrows, search box, movement on the page |
| `js/assistant.js` | The chat in the browser. It talks only to our server |
| `images/products/` | One photo for each demo product |
| `images/uploads/` | Pictures uploaded by the administrator. Created when needed, not in git |
| `images/carti.svg` | Carti's picture |
| `favicon.ico` | The small icon in the browser tab |
| `fonts/cormorant-garamond-500-normal.woff2` | The heading font. Its license is `fonts/OFL.txt` |
| `lib/` | Bootstrap and jQuery. Not written by us |

---

# Cartificial.Tests

Run them with `dotnet test`. They use their own database.

| File | What it checks |
|---|---|
| `CheckoutTests.cs` | Payment, stock, double click, changed prices, Buy Now, address |
| `CancelOrderTests.cs` | Cancelling an order and changing the status |
| `DeleteCustomerTests.cs` | Deleting an account |
| `ReviewTests.cs` | Who may write a review |
| `AssistantTests.cs` | Carti's rules, with a fake AI |
| `GeminiClientTests.cs` | Errors and timeouts of the AI connection |
| `LanguageAndCurrencyTests.cs` | Translations and shekels |
| `SpellingTests.cs` | Spelling mistakes in the search |
| `TestDatabase.cs` | Helper: creates the test database and deletes it afterwards |
| `Cartificial.Tests.csproj` | Settings of the test project |

# Main folder and docs/

| File | What it is |
|---|---|
| `README.md` | How to install and run the project |
| `CLAUDE.md` | The rules of the project for Claude Code |
| `PROMPTS.md` | The prompts used to build the project, in order |
| `Cartificial.slnx` | Opens the website and the tests together in Visual Studio |
| `.gitignore` | What git must not save |
| `docs/PROJECT_MAP.md` | This file |
| `docs/DEFENSE_NOTES.md` | How each part works, with lecturer questions and answers |
| `docs/DEMO_SCRIPT.md` | The demo, step by step |
| `docs/AUDIT.md` | The brief's requirements and how they were checked |
| `docs/IMAGE_CREDITS.md` | Where the photos come from |

# Not in the project folder

| What | Where |
|---|---|
| Database password, AI key, Gmail password | `dotnet user-secrets`, outside the project, so they never reach GitHub |
| The data itself (users, orders...) | SQL Server in Docker, container `cartificial-sql` |
| `bin/` and `obj/` | Inside both projects, made by every build. Not in git, safe to delete |
