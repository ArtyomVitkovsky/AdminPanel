using Bogus;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Task_5.Models;
using Task_5.Services;

namespace Task_5.Data;

// Important: this seeder inserts fake users directly into the database and never enqueues emails.
// Note: generated addresses use the reserved .test TLD, so nothing is ever sent to them.
// Nota bene: seeding is allowed only in the Development environment (see Program.cs).
public static class SeedData
{
    public static async Task SeedAsync(AppDbContext db, int count = 20)
    {
        if (count <= 0)
        {
            return;
        }

        var faker = new Faker("en");
        var hasher = new PasswordHasher<User>();

        // Note: existing emails are loaded so repeated seeding never violates IX_Users_Email.
        var usedEmails = new HashSet<string>(
            await db.Users.Select(u => u.Email).ToListAsync(),
            StringComparer.OrdinalIgnoreCase);

        var statuses = BuildStatuses(faker, count);

        for (int i = 0; i < count; i++)
        {
            var user = new User
            {
                Id = Guid.NewGuid(),
                Name = faker.Name.FullName(),
                Email = GenerateUniqueEmail(faker, usedEmails),
                RegisteredAt = DateTime.UtcNow
                    .AddDays(-faker.Random.Int(0, 90))
                    .AddHours(-faker.Random.Int(0, 23))
                    .AddMinutes(-faker.Random.Int(0, 59)),
                Status = statuses[i]
            };

            // Note: every seeded user can sign in with the password "x".
            user.PasswordHash = hasher.HashPassword(user, "x");

            if (user.Status == UserStatus.Active)
            {
                user.EmailVerifiedAt = user.RegisteredAt.AddMinutes(faker.Random.Int(1, 120));
                user.LastLoginAt = DateTime.UtcNow.AddMinutes(-faker.Random.Int(0, 14 * 24 * 60));
                user.LastSeenAt = user.LastLoginAt.Value.AddMinutes(faker.Random.Int(0, 30));
                if (user.LastSeenAt > DateTime.UtcNow)
                {
                    user.LastSeenAt = DateTime.UtcNow;
                }
            }
            else if (user.Status == UserStatus.Blocked)
            {
                user.LastLoginAt = DateTime.UtcNow.AddDays(-faker.Random.Int(1, 30));
                user.LastSeenAt = user.LastLoginAt;
            }
            else
            {
                user.VerificationToken = IdGenerator.getUniqIdValue();
            }

            db.Users.Add(user);
        }

        await db.SaveChangesAsync();
    }

    // Important: the database unique index is still the final guarantee, but checking the set
    // avoids collisions before SaveChanges and keeps the seed fast.
    private static string GenerateUniqueEmail(Faker faker, HashSet<string> usedEmails)
    {
        while (true)
        {
            var local = faker.Internet.UserName().ToLowerInvariant();
            var email = $"{local}{faker.Random.Int(1, 99999)}@example.test";
            if (usedEmails.Add(email))
            {
                return email;
            }
        }
    }

    // Note: a fixed mix keeps the seeded table representative:
    // about 60% Active, 25% Unverified and the rest Blocked.
    private static List<UserStatus> BuildStatuses(Faker faker, int count)
    {
        int active = (int)Math.Ceiling(count * 0.6);
        int unverified = count >= 3 ? Math.Max(1, (int)Math.Ceiling(count * 0.25)) : 0;
        int blocked = Math.Max(count >= 3 ? 1 : 0, count - active - unverified);
        if (active + unverified + blocked > count)
        {
            active = count - unverified - blocked;
        }

        var list = new List<UserStatus>();
        for (int i = 0; i < active; i++)
        {
            list.Add(UserStatus.Active);
        }
        for (int i = 0; i < unverified; i++)
        {
            list.Add(UserStatus.Unverified);
        }
        for (int i = 0; i < blocked; i++)
        {
            list.Add(UserStatus.Blocked);
        }

        // Note: simple Fisher-Yates shuffle so statuses are mixed across rows.
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = faker.Random.Int(0, i);
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }
}
