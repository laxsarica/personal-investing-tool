using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using ScreenEdge.Entity;

#nullable disable

namespace ScreenEdge.Entity.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261231100000_AddStockSectorMappings")]
public partial class AddStockSectorMappings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StockSectorMappings",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Sector = table.Column<string>(type: "text", nullable: false),
                Symbol = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_StockSectorMappings", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_StockSectorMappings_Symbol",
            table: "StockSectorMappings",
            column: "Symbol",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "StockSectorMappings");
    }
}
