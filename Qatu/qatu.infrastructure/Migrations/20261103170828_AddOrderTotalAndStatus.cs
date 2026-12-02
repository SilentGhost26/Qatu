using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace qatu.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderTotalAndStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "QatuOrders",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Total",
                table: "QatuOrders",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "QatuOrders" AS orders
                SET "Total" = COALESCE(
                    (
                        SELECT SUM(items."UnitPrice" * items."Quantity")
                        FROM "OrderItems" AS items
                        WHERE items."OrderId" = orders."Id"
                    ),
                    0
                ),
                "Status" = 'Pending'
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "QatuOrders",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Total",
                table: "QatuOrders",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(12,2)",
                oldPrecision: 12,
                oldScale: 2,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "QatuOrders");

            migrationBuilder.DropColumn(
                name: "Total",
                table: "QatuOrders");
        }
    }
}
