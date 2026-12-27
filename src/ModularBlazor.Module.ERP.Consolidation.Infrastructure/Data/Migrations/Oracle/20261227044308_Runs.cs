using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Runs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_consolidation_runs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    GroupCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Year = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Month = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Version = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Snapshot = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    FinalizedAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    FinalizedBy = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_runs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "run_entries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    Action = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    At = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    By = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Note = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RunId = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_run_entries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_run_entries_erp_consolidation_runs_RunId",
                        column: x => x.RunId,
                        principalTable: "erp_consolidation_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_runs_TenantId",
                table: "erp_consolidation_runs",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_runs_TenantId_GroupCode_Year_Month",
                table: "erp_consolidation_runs",
                columns: new[] { "TenantId", "GroupCode", "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_run_entries_RunId",
                table: "run_entries",
                column: "RunId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "run_entries");

            migrationBuilder.DropTable(
                name: "erp_consolidation_runs");
        }
    }
}
