using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data.Migrations.PostgreSql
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
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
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
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    NameEn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsGroup = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Removed = table.Column<bool>(type: "boolean", nullable: false),
                    SourceVersion = table.Column<int>(type: "integer", nullable: false)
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
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CompanyCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Account = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    Debit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Credit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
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
