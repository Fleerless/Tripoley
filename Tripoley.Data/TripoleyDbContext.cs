using Microsoft.EntityFrameworkCore;

namespace Tripoley.Data;

public sealed class TripoleyDbContext(DbContextOptions<TripoleyDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountStats> AccountStats => Set<AccountStats>();
    public DbSet<AccountAchievement> AccountAchievements => Set<AccountAchievement>();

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
    }
}
