using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Task_5.Data;
using Task_5.Middleware;
using Task_5.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services
.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
.AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Login";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.Name = "Task5.Auth";
});


var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.AddSingleton<EmailQueue>();
builder.Services.AddHostedService<EmailBackgroundService>();

var app = builder.Build();

// Note: fake users can be generated with: dotnet run --launch-profile http -- --seed 20
// Important: seeding is allowed only in Development so production data cannot be touched by accident.
if (args.Contains("--seed"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("Seeding is allowed only in the Development environment.");
        return;
    }

    var count = 20;
    var seedIndex = Array.IndexOf(args, "--seed");
    if (seedIndex + 1 < args.Length && int.TryParse(args[seedIndex + 1], out var parsed) && parsed > 0)
    {
        count = parsed;
    }

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await SeedData.SeedAsync(db, count);
    Console.WriteLine($"Seeded {count} users.");
    return;
}

// Note: on the first production deploy set Database__MigrateOnStartup=true and the app
// will create/update the database schema automatically using EF Core migrations.
// Nota bene: migrations are idempotent, already applied ones are skipped.
if (builder.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();

app.UseMiddleware<ActiveUserMiddleware>();

app.UseAuthorization();

app.MapStaticAssets();

// Note: simple health endpoint used to check that the deployed app is alive.
app.MapGet("/health", () => Results.Text("ok")).AllowAnonymous();

// Note: short lowercase URLs work directly: /register, /login, /logout, /confirm-email, /users.
app.MapControllerRoute("register", "register", new { controller = "Account", action = "Register" });
app.MapControllerRoute("login", "login", new { controller = "Account", action = "Login" });
app.MapControllerRoute("logout", "logout", new { controller = "Account", action = "Logout" });
app.MapControllerRoute("confirm-email", "confirm-email", new { controller = "Account", action = "ConfirmEmail" });
app.MapControllerRoute("users", "users", new { controller = "Users", action = "Index" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
