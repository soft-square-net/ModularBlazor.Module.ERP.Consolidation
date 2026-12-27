using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.Infrastructure.Data.Config;

public sealed class CompanyCopyConfiguration : IEntityTypeConfiguration<CompanyCopy>
{
    public void Configure(EntityTypeBuilder<CompanyCopy> company)
    {
        company.ToTable("companies");
        company.Property(c => c.Code).HasMaxLength(Rules.CompanyCodeMaxLength);
        company.Property(c => c.NameEn).HasMaxLength(Rules.NameMaxLength);
        company.Property(c => c.NameAr).HasMaxLength(Rules.NameMaxLength);
        company.Property(c => c.BaseCurrency).HasMaxLength(3);
        company.HasIndex(c => new { c.TenantId, c.Code }).IsUnique();
    }
}

public sealed class GroupConfiguration : IEntityTypeConfiguration<Group>
{
    public void Configure(EntityTypeBuilder<Group> group)
    {
        group.ToTable("groups");
        group.Property(g => g.Code).HasMaxLength(Rules.CodeMaxLength);
        group.Property(g => g.NameEn).HasMaxLength(Rules.NameMaxLength);
        group.Property(g => g.NameAr).HasMaxLength(Rules.NameMaxLength);
        group.Property(g => g.Currency).HasMaxLength(3);
        group.Property(g => g.ParentCompany).HasMaxLength(Rules.CompanyCodeMaxLength);
        group.Ignore(g => g.HasMinorities);
        group.HasIndex(g => new { g.TenantId, g.Code }).IsUnique();
        group.OwnsMany(g => g.Members, member =>
        {
            member.ToTable("group_members");
            member.WithOwner().HasForeignKey("GroupId");
            member.HasKey(m => m.Id);
            member.Property(m => m.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
            member.Property(m => m.SharePercent).HasPrecision(5, 2);
            member.HasIndex("GroupId", nameof(GroupMember.CompanyCode)).IsUnique();
        });
        group.Navigation(g => g.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class GroupAccountConfiguration : IEntityTypeConfiguration<GroupAccount>
{
    public void Configure(EntityTypeBuilder<GroupAccount> account)
    {
        account.ToTable("group_accounts");
        account.Property(a => a.GroupCode).HasMaxLength(Rules.CodeMaxLength);
        account.Property(a => a.Code).HasMaxLength(Rules.PartyCodeMaxLength);
        account.Property(a => a.NameEn).HasMaxLength(Rules.NameMaxLength);
        account.Property(a => a.NameAr).HasMaxLength(Rules.NameMaxLength);
        account.Property(a => a.Type).HasMaxLength(20);
        account.HasIndex(a => new { a.TenantId, a.GroupCode, a.Code }).IsUnique();
    }
}

public sealed class AccountMappingConfiguration : IEntityTypeConfiguration<AccountMapping>
{
    public void Configure(EntityTypeBuilder<AccountMapping> mapping)
    {
        mapping.ToTable("account_mappings");
        mapping.Property(m => m.GroupCode).HasMaxLength(Rules.CodeMaxLength);
        mapping.Property(m => m.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        mapping.Property(m => m.MemberAccount).HasMaxLength(Rules.PartyCodeMaxLength);
        mapping.Property(m => m.GroupAccountCode).HasMaxLength(Rules.PartyCodeMaxLength);
        mapping.HasIndex(m => new { m.TenantId, m.GroupCode, m.CompanyCode, m.MemberAccount }).IsUnique();
        mapping.HasIndex(m => new { m.TenantId, m.GroupCode, m.GroupAccountCode });
    }
}
