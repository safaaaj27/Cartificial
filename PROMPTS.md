# Prompts for Claude Code, in order

Paste one prompt at a time. Move on only when the "Check yourself" list passes.
If something breaks, paste the exact error and say: "Find the cause first, explain it, then fix it."

## Before you start (you, about 30 minutes)

1. Make an empty folder. Put `CLAUDE.md` and the project .docx in it, and open it in VS Code.
2. Fill in the 4 `[FILL IN]` lines at the top of `CLAUDE.md` from your lab material.
3. Install the .NET SDK that matches your labs.
4. Create a free API key in Google AI Studio. Copy the exact name of a free Flash or Flash-Lite model from there. Do not paste the key into the chat.

---

## Day 1: Plan and foundation

**Prompt 1 (use Plan mode)**

> Read CLAUDE.md and the project .docx completely. Check which .NET SDK and database are installed here. Do not write code yet. Give me: (1) any conflict or gap between the brief and CLAUDE.md, (2) the list of entities and relationships, (3) the controllers and their actions, (4) anything you need me to decide.

**Prompt 2**

> Do phase 1: create the MVC project, git repository with a proper .gitignore, entities, DbContext with all constraints, first migration, and the seed data described in CLAUDE.md. Add a simple shared layout and a home page showing the number of visible products from the database. Run it over HTTPS and confirm the data is in the database.

Check yourself: the site opens on https, and the home page shows the product count.

## Day 2: Accounts and catalog

**Prompt 3**

> Do phase 2: registration, login, logout, the two roles, and friendly 403, 404 and 500 pages. Test that a guest and a customer cannot open admin pages by typing the URL, and that nobody can register as an admin.

**Prompt 4**

> Do phase 3: the catalog and product details page. Include search by partial name, category or keyword; filters for category, price range, availability and discount; sorting by price up, price down and popularity; discounts with the old price crossed out; and correct buttons for in-stock and out-of-stock products. Filters must combine and stay selected. Filter in the database, not in memory. Buttons can lead to the cart in phase 5.

Check yourself: combine a search, a filter and a sort. Enter a minimum price above the maximum and see a clear error.

## Day 3: Admin

**Prompt 5**

> Do phase 4: the admin area. Products (add, edit, hide, remove, image upload, specifications), categories, restocking, prices, discounts, customers with their order history, and orders with status updates. Validate everything on the server. Check uploaded image type and size, and generate the file name on the server. A category that contains products cannot be deleted.

Check yourself: try price -5, stock -1 and an 8-day discount. All must be rejected. Hide a product and see the home page count drop.

## Day 4: Cart and checkout

**Prompt 6**

> Do phase 5: the cart for guests and customers, quantity changes, remove, Buy Now, and merging the guest cart at login. Show product, quantity, unit price, discount and total.

**Prompt 7**

> Do phase 6: checkout, simulated payment, order history and order details. Follow the checkout steps in CLAUDE.md exactly. Then add automated tests against the real database engine, not the in-memory provider: (a) two customers buy the last unit at the same time and only one succeeds, (b) the same CheckoutId sent twice at the same time creates one order and reduces stock once, (c) a declined payment changes nothing, (d) a multi-item order where one item is unavailable changes nothing, (e) a customer cannot open another customer's order. Show me the test results.

Check yourself: buy with each demo card, refresh after success, and double-click Confirm Payment.

## Day 5: AI assistant

**Prompt 8**

> Do phase 7: the AI shopping assistant, following the AI section of CLAUDE.md exactly. Check the provider's current documentation before writing the call. Tell me the user-secrets command to run and wait until I say the key is set. Add tests using a fake AI service for: invalid IDs, hidden products, out-of-stock products, over-budget products, more than 3 results, broken JSON, timeout, and API failure.

Check yourself, waiting between questions because of the free limit:
- "Laptop under $800 with 16 GB RAM"
- "Compare [product A] and [product B]"
- "Does [product] have [a spec that is not stored]?" It must say it is not available.
- "Laptop under $20" It must say nothing suitable was found.
- Set `Ai:SimulateFailure` to true, restart, ask a question, then buy a product normally.

## Day 6: Audit and polish

**Prompt 9 (start a new chat first)**

> Read CLAUDE.md and the project .docx. Act as a strict grader who has not seen this code. For every requirement in the brief, make a table: requirement, pass / partial / fail, and evidence (file, or what you did in the running app). Do not trust earlier notes. Do not fix anything yet.

**Prompt 10**

> Fix every partial and fail, most serious first, and re-test each one. Then make the design clean and consistent, and check it on a phone-sized screen. Do not add bonus features.

## Day 7: Defense

**Prompt 11**

> Write docs/DEMO_SCRIPT.md: a step-by-step demo covering GET and POST, status codes, cookies, login, HTTPS, the AI request in the Network tab with its JSON, the server-to-AI call, AI failure while the shop still works, both payment results, double confirmation, and two customers buying the last unit. Also write a README explaining how to run the project on a clean computer, including setting the AI key. Confirm no key is in any file or in the git history.

**Prompt 12**

> Be my lecturer. Ask me one question at a time about this code, wait for my answer, tell me what was wrong or missing, and show me the relevant file. Focus on checkout, permissions and the AI flow. If I have a partner, quiz us separately on the whole project.

Before submitting: download your submission into a new folder, run it from the README, and reset the demo database so discounts are active on defense day.
