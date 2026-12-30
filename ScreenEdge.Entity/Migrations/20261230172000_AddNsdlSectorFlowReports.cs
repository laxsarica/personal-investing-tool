using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using ScreenEdge.Entity;

#nullable disable

namespace ScreenEdge.Entity.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261230172000_AddNsdlSectorFlowReports")]
public partial class AddNsdlSectorFlowReports : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SectorFlowReports",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ReportDate = table.Column<DateTime>(type: "date", nullable: false),
                PeriodStart = table.Column<DateTime>(type: "date", nullable: false),
                PeriodEnd = table.Column<DateTime>(type: "date", nullable: false),
                SourceUrl = table.Column<string>(type: "text", nullable: false),
                ContentSha256 = table.Column<string>(type: "text", nullable: false),
                RawHtml = table.Column<string>(type: "text", nullable: false),
                ImportedAtUtc = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_SectorFlowReports", x => x.Id));

        migrationBuilder.CreateTable(
            name: "SectorFlowSnapshots",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SectorFlowReportId = table.Column<long>(type: "bigint", nullable: false),
                Sector = table.Column<string>(type: "text", nullable: false),
                NetEquityFlowCr = table.Column<decimal>(type: "numeric", nullable: false),
                EquityAucCr = table.Column<decimal>(type: "numeric", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SectorFlowSnapshots", x => x.Id);
                table.ForeignKey(
                    name: "FK_SectorFlowSnapshots_SectorFlowReports_SectorFlowReportId",
                    column: x => x.SectorFlowReportId,
                    principalTable: "SectorFlowReports",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SectorFlowReports_ReportDate",
            table: "SectorFlowReports",
            column: "ReportDate",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SectorFlowSnapshots_SectorFlowReportId_Sector",
            table: "SectorFlowSnapshots",
            columns: new[] { "SectorFlowReportId", "Sector" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "SectorFlowSnapshots");
        migrationBuilder.DropTable(name: "SectorFlowReports");
    }
}
