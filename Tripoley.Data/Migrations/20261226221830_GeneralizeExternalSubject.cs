using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tripoley.Data.Migrations
{
    /// <inheritdoc />
    public partial class GeneralizeExternalSubject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "GoogleSubject",
                table: "Accounts",
                newName: "ExternalSubject");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_GoogleSubject",
                table: "Accounts",
                newName: "IX_Accounts_ExternalSubject");

            migrationBuilder.Sql(
                "UPDATE \"Accounts\" SET \"ExternalSubject\" = 'google:' || \"ExternalSubject\" " +
                "WHERE \"ExternalSubject\" NOT LIKE '%:%';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE \"Accounts\" SET \"ExternalSubject\" = regexp_replace(\"ExternalSubject\", '^[^:]+:', '');");

            migrationBuilder.RenameColumn(
                name: "ExternalSubject",
                table: "Accounts",
                newName: "GoogleSubject");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_ExternalSubject",
                table: "Accounts",
                newName: "IX_Accounts_GoogleSubject");
        }
    }
}
