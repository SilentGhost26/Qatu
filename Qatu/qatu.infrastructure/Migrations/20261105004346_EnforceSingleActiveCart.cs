using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace qatu.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnforceSingleActiveCart : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCheckedOut",
                table: "Carts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                """
                UPDATE "Carts" AS cart
                SET "IsCheckedOut" = TRUE
                WHERE EXISTS (
                    SELECT 1 FROM "QatuOrders" AS purchase WHERE purchase."CartId" = cart."Id"
                );
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Carts_ActiveOwnerId",
                table: "Carts",
                column: "OwnerId",
                unique: true,
                filter: "NOT \"Deleted\" AND NOT \"IsCheckedOut\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Carts_ActiveOwnerId",
                table: "Carts");

            migrationBuilder.DropColumn(
                name: "IsCheckedOut",
                table: "Carts");
        }
    }
}
