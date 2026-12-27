using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class EliminationRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "elimination_rules",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    GroupCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    NameEn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DebitAccount = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreditAccount = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_elimination_rules", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_elimination_rules_TenantId",
                schema: "erp_consolidation",
                table: "elimination_rules",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_elimination_rules_TenantId_GroupCode_Code",
                schema: "erp_consolidation",
                table: "elimination_rules",
                columns: new[] { "TenantId", "GroupCode", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "elimination_rules",
                schema: "erp_consolidation");
        }
    }
}
