using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace qatu.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSalespersons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SalespersonId",
                table: "Products",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "QatuSalespersons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Address = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    CompanyName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    BusinessField = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EditedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QatuSalespersons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QatuSalespersons_QatuUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "QatuUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_SalespersonId",
                table: "Products",
                column: "SalespersonId");

            migrationBuilder.CreateIndex(
                name: "IX_QatuSalespersons_UserId",
                table: "QatuSalespersons",
                column: "UserId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_QatuSalespersons_SalespersonId",
                table: "Products",
                column: "SalespersonId",
                principalTable: "QatuSalespersons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_QatuSalespersons_SalespersonId",
                table: "Products");

            migrationBuilder.DropTable(
                name: "QatuSalespersons");

            migrationBuilder.DropIndex(
                name: "IX_Products_SalespersonId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "SalespersonId",
                table: "Products");
        }
    }
}
