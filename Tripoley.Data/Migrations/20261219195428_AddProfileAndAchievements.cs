using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tripoley.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileAndAchievements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AvatarKey",
                table: "Accounts",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AccountAchievements",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    UnlockedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountAchievements", x => new { x.AccountId, x.Type });
                    table.ForeignKey(
                        name: "FK_AccountAchievements_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AccountStats",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    GamesPlayed = table.Column<int>(type: "integer", nullable: false),
                    PokerHandsPlayed = table.Column<int>(type: "integer", nullable: false),
                    PokerHandsWon = table.Column<int>(type: "integer", nullable: false),
                    MichiganRoundsWon = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountStats", x => x.AccountId);
                    table.CheckConstraint("ck_account_stats_non_negative", "\"GamesPlayed\" >= 0 AND \"PokerHandsPlayed\" >= 0 AND \"PokerHandsWon\" >= 0 AND \"MichiganRoundsWon\" >= 0");
                    table.ForeignKey(
                        name: "FK_AccountStats_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                "INSERT INTO \"AccountStats\" (\"AccountId\", \"GamesPlayed\", \"PokerHandsPlayed\", \"PokerHandsWon\", \"MichiganRoundsWon\") " +
                "SELECT \"Id\", 0, 0, 0, 0 FROM \"Accounts\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountAchievements");

            migrationBuilder.DropTable(
                name: "AccountStats");

            migrationBuilder.DropColumn(
                name: "AvatarKey",
                table: "Accounts");
        }
    }
}
