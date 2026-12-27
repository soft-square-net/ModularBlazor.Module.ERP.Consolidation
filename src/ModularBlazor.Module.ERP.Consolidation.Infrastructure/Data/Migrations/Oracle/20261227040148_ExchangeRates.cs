using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class ExchangeRates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_consolidation_exchange_rates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    From = table.Column<string>(type: "NVARCHAR2(10)", maxLength: 10, nullable: false),
                    To = table.Column<string>(type: "NVARCHAR2(10)", maxLength: 10, nullable: false),
                    Date = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    Rate = table.Column<decimal>(type: "DECIMAL(18,8)", precision: 18, scale: 8, nullable: false),
                    Removed = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    SourceVersion = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_exchange_rates", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_exchange_rates_TenantId",
                table: "erp_consolidation_exchange_rates",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_exchange_rates_TenantId_From_To_Date",
                table: "erp_consolidation_exchange_rates",
                columns: new[] { "TenantId", "From", "To", "Date" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_consolidation_exchange_rates");
        }
    }
}
