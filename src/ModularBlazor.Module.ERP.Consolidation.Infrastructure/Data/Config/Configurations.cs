using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.BalanceAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.EliminationAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.RunAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.RateAggregate;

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

public sealed class MemberAccountCopyConfiguration : IEntityTypeConfiguration<MemberAccountCopy>
{
    public void Configure(EntityTypeBuilder<MemberAccountCopy> account)
    {
        account.ToTable("member_accounts");
        account.Property(a => a.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        account.Property(a => a.Code).HasMaxLength(Rules.PartyCodeMaxLength);
        account.Property(a => a.NameEn).HasMaxLength(Rules.NameMaxLength);
        account.Property(a => a.NameAr).HasMaxLength(Rules.NameMaxLength);
        account.Property(a => a.Type).HasMaxLength(20);
        account.HasIndex(a => new { a.TenantId, a.CompanyCode, a.Code }).IsUnique();
    }
}

public sealed class MemberBalanceConfiguration : IEntityTypeConfiguration<MemberBalance>
{
    public void Configure(EntityTypeBuilder<MemberBalance> balance)
    {
        balance.ToTable("member_balances");
        balance.Property(b => b.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        balance.Property(b => b.Account).HasMaxLength(Rules.PartyCodeMaxLength);
        balance.Property(b => b.Debit).HasPrecision(18, 2);
        balance.Property(b => b.Credit).HasPrecision(18, 2);
        balance.HasIndex(b => new { b.TenantId, b.CompanyCode, b.Account, b.Year, b.Month }).IsUnique();
    }
}

public sealed class JournalMarkConfiguration : IEntityTypeConfiguration<JournalMark>
{
    public void Configure(EntityTypeBuilder<JournalMark> mark)
    {
        mark.ToTable("journal_marks");
        mark.Property(m => m.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        mark.Property(m => m.Number).HasMaxLength(50);
        mark.HasIndex(m => new { m.TenantId, m.CompanyCode, m.Number }).IsUnique();
    }
}

public sealed class RateCopyConfiguration : IEntityTypeConfiguration<RateCopy>
{
    public void Configure(EntityTypeBuilder<RateCopy> rate)
    {
        rate.ToTable("exchange_rates");
        rate.Property(r => r.From).HasMaxLength(10);
        rate.Property(r => r.To).HasMaxLength(10);
        rate.Property(r => r.Rate).HasPrecision(18, 8);
        rate.HasIndex(r => new { r.TenantId, r.From, r.To, r.Date }).IsUnique();
    }
}

public sealed class EliminationRuleConfiguration : IEntityTypeConfiguration<EliminationRule>
{
    public void Configure(EntityTypeBuilder<EliminationRule> rule)
    {
        rule.ToTable("elimination_rules");
        rule.Property(r => r.GroupCode).HasMaxLength(Rules.CodeMaxLength);
        rule.Property(r => r.Code).HasMaxLength(Rules.PartyCodeMaxLength);
        rule.Property(r => r.NameEn).HasMaxLength(Rules.NameMaxLength);
        rule.Property(r => r.NameAr).HasMaxLength(Rules.NameMaxLength);
        rule.Property(r => r.DebitAccount).HasMaxLength(Rules.PartyCodeMaxLength);
        rule.Property(r => r.CreditAccount).HasMaxLength(Rules.PartyCodeMaxLength);
        rule.HasIndex(r => new { r.TenantId, r.GroupCode, r.Code }).IsUnique();
    }
}

public sealed class ConsolidationRunConfiguration : IEntityTypeConfiguration<ConsolidationRun>
{
    public void Configure(EntityTypeBuilder<ConsolidationRun> run)
    {
        run.ToTable("runs");
        run.Property(r => r.GroupCode).HasMaxLength(Rules.CodeMaxLength);
        run.Property(r => r.Status).HasMaxLength(20);
        run.Property(r => r.FinalizedBy).HasMaxLength(200);
        run.Ignore(r => r.IsFinal);
        run.Ignore(r => r.WasFinal);
        run.HasIndex(r => new { r.TenantId, r.GroupCode, r.Year, r.Month }).IsUnique();
        run.OwnsMany(r => r.History, entry =>
        {
            entry.ToTable("run_entries");
            entry.WithOwner().HasForeignKey("RunId");
            entry.HasKey(e => e.Id);
            entry.Property(e => e.Action).HasMaxLength(20);
            entry.Property(e => e.By).HasMaxLength(200);
            entry.Property(e => e.Note).HasMaxLength(500);
        });
        run.Navigation(r => r.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
