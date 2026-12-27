using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "erp_consolidation");

            migrationBuilder.CreateTable(
                name: "account_mappings",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    GroupCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CompanyCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MemberAccount = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GroupAccountCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_mappings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "companies",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BaseCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SourceVersion = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_companies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "group_accounts",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    GroupCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_group_accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "groups",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ParentCompany = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_groups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "integration_inbox",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_integration_inbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "integration_outbox",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Envelope = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_integration_outbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "group_members",
                schema: "erp_consolidation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SharePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    GroupId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_group_members", x => x.Id);
                    table.ForeignKey(
                        name: "FK_group_members_groups_GroupId",
                        column: x => x.GroupId,
                        principalSchema: "erp_consolidation",
                        principalTable: "groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_account_mappings_TenantId",
                schema: "erp_consolidation",
                table: "account_mappings",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_account_mappings_TenantId_GroupCode_CompanyCode_MemberAccount",
                schema: "erp_consolidation",
                table: "account_mappings",
                columns: new[] { "TenantId", "GroupCode", "CompanyCode", "MemberAccount" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_account_mappings_TenantId_GroupCode_GroupAccountCode",
                schema: "erp_consolidation",
                table: "account_mappings",
                columns: new[] { "TenantId", "GroupCode", "GroupAccountCode" });

            migrationBuilder.CreateIndex(
                name: "IX_companies_TenantId",
                schema: "erp_consolidation",
                table: "companies",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_companies_TenantId_Code",
                schema: "erp_consolidation",
                table: "companies",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_group_accounts_TenantId",
                schema: "erp_consolidation",
                table: "group_accounts",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_group_accounts_TenantId_GroupCode_Code",
                schema: "erp_consolidation",
                table: "group_accounts",
                columns: new[] { "TenantId", "GroupCode", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_group_members_GroupId_CompanyCode",
                schema: "erp_consolidation",
                table: "group_members",
                columns: new[] { "GroupId", "CompanyCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_groups_TenantId",
                schema: "erp_consolidation",
                table: "groups",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_groups_TenantId_Code",
                schema: "erp_consolidation",
                table: "groups",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_integration_inbox_ProcessedAt",
                schema: "erp_consolidation",
                table: "integration_inbox",
                column: "ProcessedAt");

            migrationBuilder.CreateIndex(
                name: "IX_integration_outbox_SentAt_OccurredAt",
                schema: "erp_consolidation",
                table: "integration_outbox",
                columns: new[] { "SentAt", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_mappings",
                schema: "erp_consolidation");

            migrationBuilder.DropTable(
                name: "companies",
                schema: "erp_consolidation");

            migrationBuilder.DropTable(
                name: "group_accounts",
                schema: "erp_consolidation");

            migrationBuilder.DropTable(
                name: "group_members",
                schema: "erp_consolidation");

            migrationBuilder.DropTable(
                name: "integration_inbox",
                schema: "erp_consolidation");

            migrationBuilder.DropTable(
                name: "integration_outbox",
                schema: "erp_consolidation");

            migrationBuilder.DropTable(
                name: "groups",
                schema: "erp_consolidation");
        }
    }
}
