using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class MemberBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "journal_marks",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_marks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "member_accounts",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsGroup = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Removed = table.Column<bool>(type: "bit", nullable: false),
                    SourceVersion = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_member_accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "member_balances",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Account = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Debit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Credit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_member_balances", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_journal_marks_TenantId",
                schema: "erp_consolidation",
                table: "journal_marks",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_marks_TenantId_CompanyCode_Number",
                schema: "erp_consolidation",
                table: "journal_marks",
                columns: new[] { "TenantId", "CompanyCode", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_member_accounts_TenantId",
                schema: "erp_consolidation",
                table: "member_accounts",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_member_accounts_TenantId_CompanyCode_Code",
                schema: "erp_consolidation",
                table: "member_accounts",
                columns: new[] { "TenantId", "CompanyCode", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_member_balances_TenantId",
                schema: "erp_consolidation",
                table: "member_balances",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_member_balances_TenantId_CompanyCode_Account_Year_Month",
                schema: "erp_consolidation",
                table: "member_balances",
                columns: new[] { "TenantId", "CompanyCode", "Account", "Year", "Month" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "journal_marks",
                schema: "erp_consolidation");

            migrationBuilder.DropTable(
                name: "member_accounts",
                schema: "erp_consolidation");

            migrationBuilder.DropTable(
                name: "member_balances",
                schema: "erp_consolidation");
        }
    }
}
