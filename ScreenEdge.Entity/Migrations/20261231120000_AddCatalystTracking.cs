using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ScreenEdge.Entity;

#nullable disable

namespace ScreenEdge.Entity.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261231120000_AddCatalystTracking")]
public partial class AddCatalystTracking : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "catalyst_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                event_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                event_stage = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                title = table.Column<string>(type: "text", nullable: false),
                description = table.Column<string>(type: "text", nullable: true),
                announcement_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                effective_date = table.Column<DateOnly>(type: "date", nullable: true),
                order_value = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                source_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                source_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                earnings_impact = table.Column<string>(type: "text", nullable: true),
                risks = table.Column<string>(type: "text", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                idempotency_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
            }, constraints: table => table.PrimaryKey("PK_catalyst_events", x => x.id));

        migrationBuilder.CreateTable(
            name: "catalyst_stock_mapping",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                catalyst_id = table.Column<Guid>(type: "uuid", nullable: false),
                symbol = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                sector = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                annual_revenue = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                revenue_period = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                order_to_revenue_pct = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                impact_description = table.Column<string>(type: "text", nullable: true),
                beneficiary_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
            }, constraints: table =>
            {
                table.PrimaryKey("PK_catalyst_stock_mapping", x => x.id);
                table.ForeignKey("FK_catalyst_stock_mapping_catalyst_events_catalyst_id", x => x.catalyst_id, "catalyst_events", "id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "catalyst_performance",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                mapping_id = table.Column<Guid>(type: "uuid", nullable: false),
                base_price_date = table.Column<DateOnly>(type: "date", nullable: true),
                base_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                price_1d = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                price_7d = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                price_30d = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                price_90d = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                return_1d = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                return_7d = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                return_30d = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                return_90d = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                last_updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            }, constraints: table =>
            {
                table.PrimaryKey("PK_catalyst_performance", x => x.id);
                table.ForeignKey("FK_catalyst_performance_catalyst_stock_mapping_mapping_id", x => x.mapping_id, "catalyst_stock_mapping", "id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_catalyst_events_idempotency_key", "catalyst_events", "idempotency_key", unique: true);
        migrationBuilder.CreateIndex("IX_catalyst_stock_mapping_catalyst_id_symbol", "catalyst_stock_mapping", new[] { "catalyst_id", "symbol" }, unique: true);
        migrationBuilder.CreateIndex("IX_catalyst_performance_mapping_id", "catalyst_performance", "mapping_id", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("catalyst_performance");
        migrationBuilder.DropTable("catalyst_stock_mapping");
        migrationBuilder.DropTable("catalyst_events");
    }
}
