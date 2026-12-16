using Microsoft.EntityFrameworkCore;

namespace Tripoley.Data;

public sealed class TripoleyDbContext(DbContextOptions<TripoleyDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("citext");

        modelBuilder.Entity<Account>(account =>
        {
            account.HasKey(a => a.Id);

            account.Property(a => a.GoogleSubject).IsRequired();
            account.HasIndex(a => a.GoogleSubject).IsUnique();

            account.Property(a => a.Username).HasColumnType("citext").IsRequired();
            account.HasIndex(a => a.Username).IsUnique();

            account.Property(a => a.ChipBalance).HasDefaultValue(Account.StartingChips);
            account.ToTable(table =>
                table.HasCheckConstraint("ck_accounts_chip_balance_non_negative", "\"ChipBalance\" >= 0"));
        });
    }
}
