using Microsoft.EntityFrameworkCore;

namespace Tripoley.Data;

public sealed class TripoleyDbContext(DbContextOptions<TripoleyDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountStats> AccountStats => Set<AccountStats>();
    public DbSet<AccountAchievement> AccountAchievements => Set<AccountAchievement>();
    public DbSet<ChipPurchase> ChipPurchases => Set<ChipPurchase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("citext");

        modelBuilder.Entity<Account>(account =>
        {
            account.HasKey(a => a.Id);

            account.Property(a => a.ExternalSubject).IsRequired();
            account.HasIndex(a => a.ExternalSubject).IsUnique();

            account.Property(a => a.Username).HasColumnType("citext").IsRequired();
            account.HasIndex(a => a.Username).IsUnique();

            account.Property(a => a.AvatarKey).HasMaxLength(32);

            account.Property(a => a.ChipBalance).HasDefaultValue(Account.StartingChips);
            account.ToTable(table =>
                table.HasCheckConstraint("ck_accounts_chip_balance_non_negative", "\"ChipBalance\" >= 0"));
        });

        modelBuilder.Entity<AccountStats>(stats =>
        {
            stats.HasKey(s => s.AccountId);
            stats.HasOne<Account>().WithOne().HasForeignKey<AccountStats>(s => s.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
            stats.ToTable(table =>
                table.HasCheckConstraint("ck_account_stats_non_negative",
                    "\"GamesPlayed\" >= 0 AND \"PokerHandsPlayed\" >= 0 AND \"PokerHandsWon\" >= 0 AND \"MichiganRoundsWon\" >= 0"));
        });

        modelBuilder.Entity<AccountAchievement>(achievement =>
        {
            achievement.HasKey(a => new { a.AccountId, a.Type });
            achievement.Property(a => a.Type).HasConversion<string>().HasMaxLength(40);
            achievement.HasOne<Account>().WithMany().HasForeignKey(a => a.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChipPurchase>(purchase =>
        {
            purchase.HasKey(p => p.Id);
            purchase.Property(p => p.Provider).HasMaxLength(20).IsRequired();
            purchase.Property(p => p.ProviderTransactionId).HasMaxLength(255).IsRequired();
            purchase.Property(p => p.Sku).HasMaxLength(40).IsRequired();
            purchase.Property(p => p.Currency).HasMaxLength(3).IsRequired();
            purchase.HasIndex(p => new { p.Provider, p.ProviderTransactionId }).IsUnique();
            purchase.HasIndex(p => p.AccountId);
            purchase.HasOne<Account>().WithMany().HasForeignKey(p => p.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
            purchase.ToTable(table =>
                table.HasCheckConstraint("ck_chip_purchases_positive", "\"Chips\" > 0 AND \"AmountCents\" > 0"));
        });
    }
}
