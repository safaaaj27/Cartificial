# Cartificial

An online shop with an AI shopping assistant. University project: ASP.NET Core MVC (.NET 10), Entity Framework Core, SQL Server, Bootstrap. It runs on localhost, and no real payments are made.

## Run it every day

1. Open Docker Desktop.
2. `docker start cartificial-sql` and wait about 15 seconds.
3. `cd Cartificial.Web`
4. `dotnet run`
5. Open https://localhost:7240

Stop the website with Ctrl+C.

## First setup on a new computer

You need:

- the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`dotnet --version` must start with 10)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), open and running
- internet, the first time (it downloads SQL Server, about 1.5 GB, and the NuGet packages)

Get the project (git clone, or unzip it), open a terminal in its main folder and run these commands. They are for macOS or Linux; on Windows use Git Bash.

```bash
cd Cartificial.Web

# Create a random database password without printing it
DB_PASSWORD="Ct1!$(openssl rand -hex 16)"

# Keep the connection string outside the project folder
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,14333;Database=Cartificial;User Id=sa;Password=$DB_PASSWORD;TrustServerCertificate=True" > /dev/null

# Start SQL Server
docker run -d --platform linux/amd64 --name cartificial-sql -e ACCEPT_EULA=Y -e MSSQL_PID=Developer -e MSSQL_SA_PASSWORD="$DB_PASSWORD" -p 127.0.0.1:14333:1433 -v cartificial-sql-data:/var/opt/mssql mcr.microsoft.com/mssql/server:2022-latest

# Let the browser trust the local HTTPS certificate (asks for your computer password)
dotnet dev-certs https --trust

# Give SQL Server time for its first start, then start the website
sleep 30
dotnet run
```

The first start creates the tables and the demo data. Open https://localhost:7240.

## Set the AI key

Carti uses the Google Gemini API (free tier). Create a key at https://aistudio.google.com/apikey, then run this in `Cartificial.Web`. The key stays invisible while you paste it:

```bash
printf "Gemini API key: "; read -rs AI_KEY; echo
dotnet user-secrets set "Ai:ApiKey" "$AI_KEY" > /dev/null; unset AI_KEY
```

Restart the website afterwards. Without a key the shop works, but Carti says it is not available. The model and timeout are in `appsettings.json` under `Ai`.

On the free tier Google may use the questions to improve its products, so do not write personal details in the chat.

## Send real confirmation emails

Registration emails a 4-digit code, and "Forgot your password?" emails a link. Without this setup, both are printed in the terminal running `dotnet run` (development only). Emails to the demo accounts are always printed there, because their addresses are invented. The link opens only on the computer that runs the shop.

1. Use a Gmail account with 2-Step Verification, and create an app password at https://myaccount.google.com/apppasswords. This is not your normal password.
2. Run this in `Cartificial.Web`, with your own Gmail address. The app password stays invisible while you paste it:

```bash
dotnet user-secrets set "Email:Username" "YOUR_ADDRESS@gmail.com"
printf "Gmail app password: "; read -rs APP_PASSWORD; echo
dotnet user-secrets set "Email:Password" "${APP_PASSWORD// /}" > /dev/null; unset APP_PASSWORD
```

3. Restart the website.

To return to codes in the terminal, run `dotnet user-secrets remove "Email:Password"`.

## Exchange rate

Shekel prices use one fixed rate, `Currency:ShekelsPerDollar` in `Cartificial.Web/appsettings.json` (3.31, about the Bank of Israel rate of December 23, 2026). Change it there (two decimals) and restart the website.

## Reset the demo database

Demo discounts expire after 7 days, so reset on the day of the defense. Stop the website first. This **deletes everything** in the demo database and creates it again:

```bash
dotnet run -- --reset-db
```

Pictures uploaded in the admin area are saved in `Cartificial.Web/wwwroot/images/uploads`. They are not in git, and a reset does not delete them. After a reset you can delete that folder.

## Run the automated tests

With the database container running, in the main project folder:

```bash
dotnet test
```

The tests use a separate database and delete it afterwards. They do not touch the demo database.

## If it does not start

- **Database error:** SQL Server is still starting, or it is stopped. Run `docker start cartificial-sql`, wait 15 seconds and try again.
- **The name `cartificial-sql` is already in use:** the database was already set up on this computer. Follow "Run it every day" instead.
- **The address is already in use:** the website is already running in another terminal.
- **The browser says "Not secure":** run `dotnet dev-certs https --trust`, then quit the browser and open it again.

## Documents

- `docs/PROJECT_MAP.md`: every file, where it is and what it is
- `docs/DEMO_SCRIPT.md`: the demo, step by step
- `docs/DEFENSE_NOTES.md`: how the code works, with questions and answers
- `docs/AUDIT.md`: every requirement and how it was checked
- `docs/IMAGE_CREDITS.md`: where the photos come from

## Demo accounts

Log in at https://localhost:7240/Account/Login. The admin area is at https://localhost:7240/Admin. Emails: `admin@cartificial.example` (Administrator) and `noa.levi@example.com`, `daniel.cohen@example.com`, `maya.haddad@example.com`, `omar.khalil@example.com` (Customers).

To use a real address for the administrator, run this in `Cartificial.Web` **before** the first start or a database reset:

```bash
dotnet user-secrets set "DemoAccounts:AdminEmail" "YOUR_ADDRESS@gmail.com"
```

Their passwords are in `appsettings.Development.json`. They are for this localhost demo only. Never use them anywhere else.
