using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tripoley.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddChipPurchases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChipPurchases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ProviderTransactionId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Sku = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Chips = table.Column<int>(type: "integer", nullable: false),
                    AmountCents = table.Column<int>(type: "integer", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChipPurchases", x => x.Id);
                    table.CheckConstraint("ck_chip_purchases_positive", "\"Chips\" > 0 AND \"AmountCents\" > 0");
                    table.ForeignKey(
                        name: "FK_ChipPurchases_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChipPurchases_AccountId",
                table: "ChipPurchases",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ChipPurchases_Provider_ProviderTransactionId",
                table: "ChipPurchases",
                columns: new[] { "Provider", "ProviderTransactionId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChipPurchases");
        }
    }
}
