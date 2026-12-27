using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class EliminationRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_consolidation_elimination_rules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    GroupCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    NameEn = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    DebitAccount = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    CreditAccount = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    IsActive = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    Version = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_elimination_rules", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_elimination_rules_TenantId",
                table: "erp_consolidation_elimination_rules",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_elimination_rules_TenantId_GroupCode_Code",
                table: "erp_consolidation_elimination_rules",
                columns: new[] { "TenantId", "GroupCode", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_consolidation_elimination_rules");
        }
    }
}
