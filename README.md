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

You need the .NET 10 SDK and Docker. Commands are for macOS or Linux; on Windows use Git Bash.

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

dotnet run
```

The first start creates the tables and the demo data.

## Send real confirmation emails

Registration emails a 4-digit code. Without this setup, the code is printed in the terminal running `dotnet run` (development only).

1. Use a Gmail account with 2-Step Verification, and create an app password at https://myaccount.google.com/apppasswords. This is not your normal password.
2. Run this in `Cartificial.Web`, with your own Gmail address. The app password stays invisible while you paste it:

```bash
dotnet user-secrets set "Email:Username" "YOUR_ADDRESS@gmail.com"
printf "App password: "; read -rs APP_PASSWORD; echo
dotnet user-secrets set "Email:Password" "$APP_PASSWORD" > /dev/null; unset APP_PASSWORD
```

3. Restart the website.

To return to codes in the terminal, run `dotnet user-secrets remove "Email:Password"`.

## Reset the demo database

Demo discounts expire after 7 days, so reset on the day of the defense. Stop the website first. This **deletes everything** in the demo database and creates it again:

```bash
dotnet run -- --reset-db
```

## Demo accounts

Log in at https://localhost:7240/Account/Login. The admin area is at https://localhost:7240/Admin. Emails: `admin@cartificial.example` (Administrator) and `noa.levi@example.com`, `daniel.cohen@example.com`, `maya.haddad@example.com`, `omar.khalil@example.com` (Customers).

Their passwords are in `appsettings.Development.json`. They are for this localhost demo only. Never use them anywhere else.
