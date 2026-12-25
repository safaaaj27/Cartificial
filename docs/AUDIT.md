# Phase 9: strict audit against the official brief

Date: December 25, 2026. Brief: "Introduction to Computer Communications - Project 2027". Nothing was fixed during this audit.

**How:** the code was read again, and the running website was tested on separate databases. "Suite" means a script that sent real requests to the running site. Real AI questions went to Google Gemini.

**Result: 34 pass, 5 partial, 1 fail.**

## Fail

| # | Requirement | Evidence |
|---|---|---|
| 1 | AI: natural-language search; do not invent facts about the shop | The question "I need a smartwatch and headphones for running" got the answer "We do not carry smartwatches", but the shop has three. `AiAssistantService.SelectRelevant` sent only headphones, because it does not recognize "smartwatch" as the category "Smartwatches" (the plural "es"). A question about smartwatches alone works. |

## Partial

| # | Requirement | What works | What is missing |
|---|---|---|---|
| 2 | Checkout shows what is bought, and the server checks it again | Prices, stock, visibility and total are checked again | If the cart changes in another tab to different products with the **same total**, the customer buys products that this checkout page did not show. Only the total is compared (`CheckoutService.ConfirmAsync`). |
| 3 | HTTPS | HTTP redirects to HTTPS (307), cookies are Secure | This Mac does not trust the certificate, so the browser shows a warning. Fix: `dotnet dev-certs https --trust` (asks for the computer password). |
| 4 | Accurate product specifications | Every product has at least 5 "Key: Value" lines | They were not compared with the makers' websites. Also, 20 photos show a very similar model instead of the exact one (`/Home/Credits` says so). |
| 5 | Demonstrations at the defense | Everything that must be shown works | There is no demo script yet (phase 11). The demo discounts end on December 31, 2026, so the database must be reset for the defense. A reset also deletes accounts that you registered yourself. |
| 6 | Technologies taught in the labs | ASP.NET Core MVC, C#, SQL Server, and EF Core as the brief requires | The labs used .NET 6/7/8 and the project uses .NET 10. Ask the lecturer if this is accepted. |

## Pass: administrator

| # | Requirement | Evidence |
|---|---|---|
| 7 | Add, edit, hide and remove products with all fields | Admin suite; `Areas/Admin/Controllers/ProductsController.cs` |
| 8 | Removal keeps old orders; hidden and removed products are not in the catalog or AI results | An old order still showed a removed product; direct links gave 404; the hidden phone was never sent to the AI |
| 9 | At least four categories, stock replenishment, prices | 8 categories; 8 restocks at the same moment were all counted |
| 10 | Discounts: dates, at most 7 days, old price crossed out | Longer, reversed and overlapping discounts refused; also a database constraint |
| 11 | View customers and their orders; update the four statuses | Admin suite; an unknown status is refused |
| 12 | Invalid prices and negative stock are rejected | Refused with a message; database constraints `Price > 0` and `Stock >= 0` |

## Pass: customers and gallery

| # | Requirement | Evidence |
|---|---|---|
| 13 | Register, log in, log out | Accounts suite, also wrong passwords and lockout |
| 14 | Browse and view details | Details pages of all visible products were compared with the database |
| 15 | Search by partial name, category or keyword | Compared with an independent calculation |
| 16 | Filter by category, price, availability and discount | Same; price filters use the discounted price |
| 17 | Sort by price and popularity | Same; a new order changed the popularity order |
| 18 | Cart: add, change, remove, Buy Now | Cart suite |
| 19 | Own order history and statuses | A customer saw the new status after the admin changed it |
| 20 | At least 25 realistic products in four categories | 50 visible products in 8 categories |
| 21 | Card and details show the required fields | Catalog suite; every image loads |
| 22 | Home page count comes from the database | It changed after adding, hiding and removing a product |
| 23 | In stock: both buttons. Out of stock: label, no purchase | Buttons checked on the pages; a direct request to buy was refused too |

## Pass: AI assistant

| # | Requirement | Evidence |
|---|---|---|
| 24 | Browser -> MVC server -> AI, never directly | The browser calls only `/Assistant/Ask`; the key is not in a page, script or log |
| 25 | At most three relevant products in stock | Real AI: three laptops with 16 GB RAM under $800 |
| 26 | A message if nothing fits | Real AI: "Gaming laptop with RTX 4090 under $500" found nothing |
| 27 | Compare two products; missing specification is said to be unavailable | Real AI: Canon R8 and Nikon Z fc; Kindle headphone jack "not available" |
| 28 | The server checks every ID; names, prices and stock come from the database | `AiAssistantService.AskAsync` and automated tests |
| 29 | AI failure or timeout does not stop the shop | 503 and 504 with a message; an order was completed while the AI was off |
| 30 | API key on the server; AI cannot change data | Key found 0 times in the git history; real AI refused to change a price, and it has no write access |

## Pass: buying, payment and communication

| # | Requirement | Evidence |
|---|---|---|
| 31 | Cart shows product, quantity, unit price, discount, total | Cart suite |
| 32 | Server recalculates prices and checks stock; refusal says why | Price, discount, stock and visibility changed during checkout |
| 33 | Last unit: only one customer succeeds, stock never negative | 3 customers at the same moment: one order, others told why |
| 34 | One order per checkout, also with double click and refresh | 6 confirmations at the same moment: one order, stock reduced once |
| 35 | Payment success and failure, input validation, failed payment changes nothing | Both demo cards and invalid inputs |
| 36 | No card number or security code stored | Searched the database and the log |
| 37 | EF Core database with all required tables; permissions on the server | `Data/ApplicationDbContext.cs`; 15 admin pages: customer 403, guest to login |
| 38 | GET/POST, status codes, cookies, login, JSON | 200, 302, 307, 400, 403, 404, 503 and 504 seen in the suites |
| 39 | A customer cannot see another customer's order | 404 |
| 40 | Meaningful errors and realistic data | Every refused action above was checked for a message or an error page |

## Not tested

- Safari, Firefox and a real phone. Phone size was tested only in Chrome.
- The whole README on a really different computer. A fresh copy from git was built without errors on this one.
- Submission to Moodle. The changes are saved in git on this computer.
