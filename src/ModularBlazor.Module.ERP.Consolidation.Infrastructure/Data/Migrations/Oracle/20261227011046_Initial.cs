using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_consolidation_account_mappings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    GroupCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    MemberAccount = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    GroupAccountCode = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_account_mappings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_consolidation_companies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    BaseCurrency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    IsActive = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    SourceVersion = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_companies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_consolidation_group_accounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    GroupCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    NameEn = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    Version = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_group_accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_consolidation_groups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Currency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    ParentCompany = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    Version = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_groups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_consolidation_integration_inbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Source = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_integration_inbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_consolidation_integration_outbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    Envelope = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Attempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastError = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_consolidation_integration_outbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "group_members",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    CompanyCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    SharePercent = table.Column<decimal>(type: "DECIMAL(5,2)", precision: 5, scale: 2, nullable: false),
                    GroupId = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_group_members", x => x.Id);
                    table.ForeignKey(
                        name: "FK_group_members_erp_consolidation_groups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "erp_consolidation_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_account_mappings_TenantId",
                table: "erp_consolidation_account_mappings",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_account_mappings_TenantId_GroupCode_CompanyCode_MemberAccount",
                table: "erp_consolidation_account_mappings",
                columns: new[] { "TenantId", "GroupCode", "CompanyCode", "MemberAccount" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_account_mappings_TenantId_GroupCode_GroupAccountCode",
                table: "erp_consolidation_account_mappings",
                columns: new[] { "TenantId", "GroupCode", "GroupAccountCode" });

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_companies_TenantId",
                table: "erp_consolidation_companies",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_companies_TenantId_Code",
                table: "erp_consolidation_companies",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_group_accounts_TenantId",
                table: "erp_consolidation_group_accounts",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_group_accounts_TenantId_GroupCode_Code",
                table: "erp_consolidation_group_accounts",
                columns: new[] { "TenantId", "GroupCode", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_groups_TenantId",
                table: "erp_consolidation_groups",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_groups_TenantId_Code",
                table: "erp_consolidation_groups",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_integration_inbox_ProcessedAt",
                table: "erp_consolidation_integration_inbox",
                column: "ProcessedAt");

            migrationBuilder.CreateIndex(
                name: "IX_erp_consolidation_integration_outbox_SentAt_OccurredAt",
                table: "erp_consolidation_integration_outbox",
                columns: new[] { "SentAt", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_group_members_GroupId_CompanyCode",
                table: "group_members",
                columns: new[] { "GroupId", "CompanyCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_consolidation_account_mappings");

            migrationBuilder.DropTable(
                name: "erp_consolidation_companies");

            migrationBuilder.DropTable(
                name: "erp_consolidation_group_accounts");

            migrationBuilder.DropTable(
                name: "erp_consolidation_integration_inbox");

            migrationBuilder.DropTable(
                name: "erp_consolidation_integration_outbox");

            migrationBuilder.DropTable(
                name: "group_members");

            migrationBuilder.DropTable(
                name: "erp_consolidation_groups");
        }
    }
}
