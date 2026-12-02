using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Qatu.Infrastructure.Persistence;

namespace qatu.infrastructure.Migrations;

[DbContext(typeof(QatuDbContext))]
[Migration("20261031000100_AddProductSearchIndexes")]
public sealed class AddProductSearchIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");
        migrationBuilder.CreateIndex(
            name: "IX_Products_Category",
            table: "Products",
            column: "Category");
        migrationBuilder.Sql("CREATE INDEX \"IX_Products_ProductName_Trgm\" ON \"Products\" USING gin (\"ProductName\" gin_trgm_ops);");
        migrationBuilder.Sql("CREATE INDEX \"IX_Products_ProductCode_Trgm\" ON \"Products\" USING gin (\"ProductCode\" gin_trgm_ops);");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Products_ProductCode_Trgm\";");
        migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Products_ProductName_Trgm\";");
        migrationBuilder.DropIndex(name: "IX_Products_Category", table: "Products");
    }
}