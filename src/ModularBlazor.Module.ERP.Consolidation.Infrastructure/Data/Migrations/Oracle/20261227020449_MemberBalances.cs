using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class MemberBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_consolidation_journal_marks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_journal_marks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_consolidation_member_accounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    NameEn = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    IsGroup = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    IsActive = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    Removed = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    SourceVersion = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_member_accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_consolidation_member_balances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Account = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    Year = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Month = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Debit = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false),
                    Credit = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_member_balances", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_journal_marks_TenantId",
                table: "erp_consolidation_journal_marks",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_journal_marks_TenantId_CompanyCode_Number",
                table: "erp_consolidation_journal_marks",
                columns: new[] { "TenantId", "CompanyCode", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_member_accounts_TenantId",
                table: "erp_consolidation_member_accounts",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_member_accounts_TenantId_CompanyCode_Code",
                table: "erp_consolidation_member_accounts",
                columns: new[] { "TenantId", "CompanyCode", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_member_balances_TenantId",
                table: "erp_consolidation_member_balances",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_member_balances_TenantId_CompanyCode_Account_Year_Month",
                table: "erp_consolidation_member_balances",
                columns: new[] { "TenantId", "CompanyCode", "Account", "Year", "Month" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_consolidation_journal_marks");

            migrationBuilder.DropTable(
                name: "erp_consolidation_member_accounts");

            migrationBuilder.DropTable(
                name: "erp_consolidation_member_balances");
        }
    }
}
