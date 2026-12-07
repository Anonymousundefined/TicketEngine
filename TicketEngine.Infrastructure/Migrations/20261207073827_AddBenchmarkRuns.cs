using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketEngine.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBenchmarkRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BenchmarkRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Environment = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    VUs = table.Column<int>(type: "integer", nullable: false),
                    TotalRequests = table.Column<int>(type: "integer", nullable: false),
                    RequestsPerSecond = table.Column<double>(type: "double precision", nullable: false),
                    P50Ms = table.Column<double>(type: "double precision", nullable: false),
                    P95Ms = table.Column<double>(type: "double precision", nullable: false),
                    P99Ms = table.Column<double>(type: "double precision", nullable: false),
                    MaxMs = table.Column<double>(type: "double precision", nullable: false),
                    SuccessCount = table.Column<int>(type: "integer", nullable: false),
                    ConflictCount = table.Column<int>(type: "integer", nullable: false),
                    ServerErrorCount = table.Column<int>(type: "integer", nullable: false),
                    DoubleBookingsDetected = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BenchmarkRuns", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BenchmarkRuns_CreatedAtUtc",
                table: "BenchmarkRuns",
                column: "CreatedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BenchmarkRuns");
        }
    }
}
