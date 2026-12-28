using Microsoft.EntityFrameworkCore;
using Task_5.Models;

namespace Task_5.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        BuildUserModel(modelBuilder);


    }

    // Important: the unique index below is created in the database itself,
    // so Email uniqueness is guaranteed even for concurrent inserts.
    // Note: the primary key on Id is a separate index.
    private void BuildUserModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
        .HasIndex(u => u.Email)
        .IsUnique()
        .HasDatabaseName("IX_Users_Email");

        modelBuilder.Entity<User>()
            .Property(u => u.Email)
            .HasMaxLength(256)
            .IsRequired();

        modelBuilder.Entity<User>()
            .Property(u => u.Name)
            .HasMaxLength(100)
            .IsRequired();

        modelBuilder.Entity<User>()
            .Property(u => u.PasswordHash)
            .IsRequired();

        modelBuilder.Entity<User>()
            .Property(u => u.VerificationToken)
            .HasMaxLength(64);

        modelBuilder.Entity<User>()
            .Property(u => u.Status)
            .HasConversion<int>();
    }
}