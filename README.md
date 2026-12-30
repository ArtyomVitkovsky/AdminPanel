# Task 5 — User Management

Web application with registration, cookie authentication and a user management panel.

Live demo: **https://task5-avvitkovsky.runasp.net**

## Stack

- ASP.NET Core 10 (MVC + Razor views)
- Entity Framework Core 10 + Npgsql
- PostgreSQL (Neon in production)
- Bootstrap 5.3 + Bootstrap Icons
- MailKit (Gmail SMTP) + background queue for confirmation emails

## Functionality

- Registration and login. Password can be any non-empty value (even one character).
- Email uniqueness is enforced by a **unique database index** `IX_Users_Email` (Table `Users`).
  Duplicate email on registration is caught from PostgreSQL error `23505`.
- Registered users are created immediately and receive a confirmation link asynchronously.
  `Unverified` becomes `Active` after clicking the link; `Blocked` stays blocked.
- `Unverified` users can sign in and use the application.
- `Blocked` users cannot sign in.
- A middleware checks every request (except login / register / confirm email / static files) that the
  signed-in user still exists and is not blocked. If the user was deleted or blocked, the cookie is
  cleared and the user is redirected to the login page.
- The `/users` page shows a sorted table (default: last seen descending, clickable headers for
  name / email / status / last seen) with a checkbox on every row and a select-all checkbox.
- Toolbar actions: **Block** (button with text), **Unblock**, **Delete**, **Delete unverified** (icon
  buttons with tooltips). There are no buttons inside table rows.
- Deleted users are physically removed from the database, and the same email can be registered again.
- Unblocking restores the previous verification state: `Active` if the email was verified, otherwise
  `Unverified`.
- Short URLs work directly: `/register`, `/login`, `/logout`, `/confirm-email`, `/users`.

## Configuration

Local development (`appsettings.Development.json`, not committed):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=task5_users;Username=postgres;Password=..."
  }
}
```

Email settings are stored in user-secrets or environment variables:

```powershell
dotnet user-secrets set "Email:Address" "your@gmail.com"
dotnet user-secrets set "Email:AppPassword" "xxxxxxxxxxxxxxxx"
dotnet user-secrets set "Email:PublicBaseUrl" "http://localhost:5208"
```

Production environment variables (on the host):

- `ASPNETCORE_ENVIRONMENT=Production`
- `ConnectionStrings__DefaultConnection` — PostgreSQL connection string
- `Email__Address`, `Email__AppPassword` — Gmail account and app password
- `Email__PublicBaseUrl` — public site URL (e.g. `https://task5-avvitkovsky.runasp.net`)
- `Database__MigrateOnStartup=true` — applies pending EF Core migrations on startup

## Run locally

```powershell
dotnet restore
dotnet ef database update
dotnet run --launch-profile http
```

Open `http://localhost:5208/register`.

Optional test data (Development only, Bogus):

```powershell
dotnet run --launch-profile http -- --seed 20
```

Every generated user gets the password `x`; generated emails use the reserved `.test` domain, so no
emails are sent for them.

## Project structure

- `Controllers/` — `AccountController` (auth + confirmation), `UsersController` (table + bulk actions), `HomeController`
- `Data/` — `AppDbContext`, EF migrations, `SeedData`
- `Models/` — entities and view models
- `Services/` — email queue, background sender, templates, `IdGenerator.getUniqIdValue()`, `TimeAgo`
- `Middleware/` — `ActiveUserMiddleware` (blocked/deleted user check)
- `Views/` — Razor views (account pages, users table, shared layout)
- `wwwroot/` — CSS, JS, Bootstrap, Bootstrap Icons
