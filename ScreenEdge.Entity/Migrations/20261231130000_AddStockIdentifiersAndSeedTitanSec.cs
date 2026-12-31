using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ScreenEdge.Entity;

#nullable disable

namespace ScreenEdge.Entity.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261231130000_AddStockIdentifiersAndSeedTitanSec")]
public partial class AddStockIdentifiersAndSeedTitanSec : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "BseCode",
            table: "DistinctStocks",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Isin",
            table: "DistinctStocks",
            type: "text",
            nullable: true);

        migrationBuilder.Sql("""
            INSERT INTO "DistinctStocks" ("Symbol", "CompanyName", "BseCode", "Isin", "Exchange", "TotalTradingDays")
            SELECT 'TITANSEC', 'Titan Securities Limited', '530045', 'INE090D01017', 'NSE', 0
            WHERE NOT EXISTS (
                SELECT 1 FROM "DistinctStocks" WHERE UPPER("Symbol") = 'TITANSEC'
            );
            """);

        migrationBuilder.Sql("""
            INSERT INTO "StockSectorMappings" ("Symbol", "Sector")
            SELECT 'TITANSEC', 'Financial Services'
            WHERE NOT EXISTS (
                SELECT 1 FROM "StockSectorMappings" WHERE UPPER("Symbol") = 'TITANSEC'
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "BseCode", table: "DistinctStocks");
        migrationBuilder.DropColumn(name: "Isin", table: "DistinctStocks");
    }
}
