# Demo script (about 12 minutes)

Every step says what to **do**, what you will **see**, and what to **say**.

## Before the lecturer arrives

1. Open Docker Desktop, then run `docker start cartificial-sql` and wait 15 seconds.
2. In `Cartificial.Web`, run `dotnet run -- --reset-db`. This deletes everything in the demo database, also accounts you made yourself, and starts the discounts again (they last 7 days).
3. Run `dotnet run`. Keep this terminal visible: it shows the server's side.
4. Open https://localhost:7240 in Chrome. Press **Cmd+Option+I** (Windows: F12), open the **Network** tab and tick **Preserve log**.
5. Ask Carti one question, to be sure that the internet and the key work.
6. The passwords of the demo accounts are in `Cartificial.Web/appsettings.Development.json`.

Google's free plan allows only a few questions a minute. Wait about 15 seconds between questions.

## 1. HTTPS and GET

- **Do:** type `http://localhost:5054` in the address bar.
- **See:** in Network, the first request has status **307** and the next one goes to `https://localhost:7240` with **200**.
- **Say:** "HTTP is redirected to HTTPS, so everything between the browser and the server is encrypted. The certificate is a development certificate that this computer trusts."
- **Do:** open Products, choose a category and a highest price.
- **See:** a **GET** request. The filters are in the address, after the `?`.
- **Say:** "GET only reads. It never changes data, so I can refresh it or share the link. The price filter uses the current price, with discounts."

## 2. POST and cookies

- **Do:** without logging in, add the MacBook Air 13 to the cart. Click the **Add** request in Network.
- **See:** method **POST**, status **302**, then a **GET** of the next page. The form data contains `__RequestVerificationToken`.
- **Say:** "Changing data is always a POST. The token proves that the form came from our own site. After the POST we redirect, so a refresh does not send it again."
- **Do:** open **Application > Cookies > https://localhost:7240**.
- **See:** `Cartificial.Guest`, with HttpOnly, Secure and SameSite=Lax.
- **Say:** "HTTP does not remember who I am between requests. The cookie holds only a random ID. The cart itself is in the database."

## 3. Login and permissions

- **Do:** open Checkout. The site asks you to log in. Log in as `maya.haddad@example.com`.
- **See:** a new cookie, `.AspNetCore.Identity.Application`. The guest cart is now Maya's cart.
- **Say:** "The password is stored only as a hash. The login cookie is encrypted and signed by the server, and JavaScript cannot read it."
- **Do:** type these addresses:

| Address | Status | Why |
|---|---|---|
| `/Admin` | **403** | Logged in, but not an administrator |
| `/Orders/Details/1` | **404** | It is another customer's order. We do not even say that it exists |
| `/nothing-here` | **404** | No such page |

- **Say:** "The server checks this with `[Authorize]` and by filtering orders by user. Hiding a button would not be enough."

## 4. Both payment results and double confirmation

Stay logged in as Maya, with the MacBook in the cart. Use expiry `12/30` and code `123`. After a database reset, Maya's shipping address is already filled in.

1. **Declined.** Open Checkout and pay with `4000 0000 0000 0002`.
   - **See:** "The card was declined. You were not charged and nothing was ordered." The cart is still full.
2. **Success.** Pay with `4242 4242 4242 4242`, and **double-click** the button.
   - **See:** one order. `Confirm` is a **POST** with **302**, then a **GET** of the order. My orders has only one new order.
3. **Refresh** the order page. Nothing is bought again, because it is a GET.
4. **Send the same payment again.** In Network, right-click the successful `Confirm` > **Copy** > **Copy as fetch**. Paste it in the **Console** and press Enter. (Chrome may first ask you to type `allow pasting`.) Then open My orders.
   - **See:** still one order.
- **Say:** "Each checkout page has its own CheckoutId, and the database allows it only once. If the same one comes again, the server shows the existing order. The disabled button is only for comfort; the protection is on the server."

## 5. Two customers, one last unit

Use a normal window and an **incognito** window, because each has its own cookies. The product is **Keychron K2 Mechanical Keyboard** (stock 1 after a reset).

1. Window A: log in as `daniel.cohen@example.com`. Window B: log in as `omar.khalil@example.com`.
2. In **both**, add the keyboard to the cart and open Checkout. Fill in the good card in both, but do not pay yet.
3. Pay in A. **See:** the order is placed.
4. Pay in B. **See:** "Keychron K2 Mechanical Keyboard is no longer available in this quantity. You were not charged and nothing was ordered."
- **Say:** "Both saw one in stock, but the database decides. `UPDATE ... SET Stock = Stock - 1 WHERE Stock >= 1` checks and subtracts in one step, inside a transaction. The second update changes 0 rows, so everything is rolled back."
- **Show:** `Services/CheckoutService.cs`, the `ExecuteUpdateAsync` part.

## 6. Carti, the AI assistant

- **Do:** open the chat and ask `Laptop under $800 with 16 GB RAM`. Click the **Ask** request in Network.
- **See:**
  - **Headers:** POST to `https://localhost:7240/Assistant/Ask`, status **200**
  - **Payload:** `{"question":"Laptop under $800 with 16 GB RAM"}`
  - **Response:** JSON with `type`, `message` and `products`
  - No request from the browser to Google, and no key anywhere
- **Do:** show the terminal.
- **See:** `Sending HTTP request POST https://generativelanguage.googleapis.com/v1beta/interactions`
- **Say:** "The browser talks only to my server. My server chooses products from the database, sends them to Google with the secret key, and checks the answer. The AI returns only product IDs and a short text. Names, prices and stock come from our database."
- **Do:** ask `Compare MacBook Air 13 and Dell XPS 13`. **See:** exactly two products side by side.
- **Status 400:** in the Console, paste:

```js
fetch("/Assistant/Ask", { method: "POST", headers: { "Content-Type": "application/json", "RequestVerificationToken": document.querySelector("#chat-form [name=__RequestVerificationToken]").value }, body: JSON.stringify({ question: "" }) }).then(async r => console.log(r.status, await r.text()))
```

- **See:** `400 {"message":"Write a question first."}`

## 7. The AI fails, the shop still works

- **Do:** stop the site with **Ctrl+C** and start it with `Ai__SimulateFailure=true dotnet run`. Refresh the page and ask Carti something.
- **See:** status **503** and "Sorry, I can't answer right now... You can keep shopping as usual."
- **Do:** open Products, add something to the cart and open Checkout. Everything works.
- **Say:** "The AI is an extra. Its errors are caught in one place and become a readable message. If Google is too slow, we stop waiting after 15 seconds and answer 504."
- **Do:** stop the site and start it normally with `dotnet run`.

## 8. Administrator (if there is time)

- Log in as the administrator (`admin@cartificial.example`, or the address in the user-secret `DemoAccounts:AdminEmail`). Show the dashboard, then **Hide** a product. In the incognito window it is gone from the shop, and its address gives **404**. Show it again afterwards.
- Try a discount of 8 days. **See:** a clear error next to the form.

## 9. Bonus features (if there is time)

- Click the globe and choose עברית or العربية. **See:** the page is mirrored. In Network: **POST** `/Preferences/Language`, status **302**, and the cookie `.AspNetCore.Culture`.
- Click the **$** icon and choose **₪**. The cart also shows the amount in dollars, because that is what is charged.
- Ask Carti `מחשב נייד עד 3000 שקל`, then `ומה הכי קל מביניהם?`. **See:** the second answer is about the same laptops. Open another page: the conversation is still there.
- Log in as a customer with past orders, open Carti and click **Suggestions for me**. Then write `add the first one to my cart`. **See:** Carti asks first; the cart changes only after **Yes, add it**.
- Log in as a customer with a **Delivered** order, open the order and click a product at the bottom. Choose stars and save. **See:** the review and the average. Another customer who did not receive the product has no form.
- Open a new order and click **Cancel order**. **See:** the stock of the product goes back up.

## If something goes wrong

| Problem | What to do |
|---|---|
| The site does not start, database error | `docker start cartificial-sql`, wait 15 seconds, `dotnet run` |
| Carti says there are too many questions | Wait one minute. Meanwhile show the checkout |
| No internet | Do step 7. It works without internet |
| A new account does not get its email code | Check spam. Or log in with a demo account: they need no code |
| "Not secure" in the browser | `dotnet dev-certs https --trust`, then quit the browser and open it again |
| The keyboard is already sold | Log in as administrator > Products > Stock > set the correct quantity to 1 |
