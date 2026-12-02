using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace qatu.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCartItemCreatedOn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedOn",
                table: "CartItems",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "CartItems" AS item
                SET "CreatedOn" = cart."CreatedOn"
                FROM "Carts" AS cart
                WHERE item."CartId" = cart."Id";
                """);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CreatedOn",
                table: "CartItems",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedOn",
                table: "CartItems");
        }
    }
}
