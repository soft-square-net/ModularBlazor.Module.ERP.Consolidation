using ModularBlazor.Module.ERP.Consolidation.Core;
using ModularBlazor.Module.ERP.Consolidation.Core.ChartAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.GroupAggregate;
using ModularBlazor.Module.ERP.Consolidation.Core.MappingAggregate;

namespace ModularBlazor.Module.ERP.Consolidation.UnitTests;

public sealed class GroupRules
{
    private static Group Make(params (string Company, decimal Share)[] members) =>
        Group.Create(" nile ", "Nile Group", null, "egp", "hq", members.Length == 0 ? [("HQ", 100m), ("BR", 60m)] : members);

    [Fact]
    public void AGroupTakesTheCodeAndCurrencyInCapitalsAndTheOtherNameFromTheFirst()
    {
        var group = Make();

        (group.Code, group.Currency, group.ParentCompany, group.NameAr, group.IsActive, group.Version).ShouldBe(("NILE", "EGP", "HQ", "Nile Group", true, 0));
        group.Members.Select(m => (m.CompanyCode, m.SharePercent)).ShouldBe([("HQ", 100m), ("BR", 60m)]);
        group.HasMinorities.ShouldBeTrue();
        group.Has("BR").ShouldBeTrue();
        group.Has("XX").ShouldBeFalse();
    }

    [Fact]
    public void TheParentMustBeAMemberAndOwned100Percent()
    {
        Should.Throw<DomainException>(() => Make(("BR", 100m))).Message.ShouldContain("parent");
        Should.Throw<DomainException>(() => Make(("HQ", 80m), ("BR", 100m))).Message.ShouldContain("100 percent");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(100.01)]
    public void ASharePastTheEndsIsRefused(double share) =>
        Should.Throw<DomainException>(() => Make(("HQ", 100m), ("BR", (decimal)share))).Message.ShouldContain("share");

    [Fact]
    public void ACompanyCannotJoinTwiceAndAGroupHasAtMostFiftyCompanies()
    {
        Should.Throw<DomainException>(() => Make(("HQ", 100m), ("br", 50m), ("BR", 20m))).Message.ShouldContain("only once");
        var many = Enumerable.Range(0, 51).Select(i => (i == 0 ? "HQ" : $"C{i}", 100m)).ToArray();
        Should.Throw<DomainException>(() => Make(many)).Message.ShouldContain("at most 50");
    }

    [Theory]
    [InlineData("EG")]
    [InlineData("EGPS")]
    [InlineData("E1P")]
    public void ACurrencyIsThreeLetters(string currency) =>
        Should.Throw<DomainException>(() => Group.Create("G", "G", null, currency, "HQ", [("HQ", 100m)]));

    [Fact]
    public void EditingReplacesTheMembersAndRaisesTheVersionButKeepsTheCode()
    {
        var group = Make();

        group.Edit("Nile 2", "النيل", "usd", "BR", [("BR", 100m), ("HQ", 51m), ("NEW", 30m)], false);

        (group.Code, group.NameEn, group.NameAr, group.Currency, group.ParentCompany, group.IsActive, group.Version).ShouldBe(("NILE", "Nile 2", "النيل", "USD", "BR", false, 1));
        group.Members.Select(m => m.CompanyCode).ShouldBe(["BR", "HQ", "NEW"]);
    }

    [Fact]
    public void AFailedEditChangesNothingThatWasValid()
    {
        var group = Make();

        Should.Throw<DomainException>(() => group.Edit("X", null, "EGP", "ZZ", [("HQ", 100m)], true));

        group.Version.ShouldBe(0);
    }

    [Fact]
    public void AGroupAccountHasATypeFromTheList()
    {
        var account = GroupAccount.Create("NILE", "1000", "Cash", null, " Asset ");

        (account.Code, account.GroupCode, account.Type, account.NameAr, account.IsActive).ShouldBe(("1000", "NILE", "asset", "Cash", true));
        Should.Throw<DomainException>(() => GroupAccount.Create("NILE", "1000", "Cash", null, "income")).Message.ShouldContain("account type");
        Should.Throw<DomainException>(() => GroupAccount.Create("NILE", "", "Cash", null, "asset"));
        Should.Throw<DomainException>(() => GroupAccount.Create("NILE", "1000", "", "", "asset")).Message.ShouldContain("name");
    }

    [Fact]
    public void EditingAnAccountKeepsItsCodeAndRaisesTheVersion()
    {
        var account = GroupAccount.Create("NILE", "1000", "Cash", null, "asset");

        account.Edit("Cash and bank", "النقدية", "liability", false);

        (account.Code, account.NameEn, account.Type, account.IsActive, account.Version).ShouldBe(("1000", "Cash and bank", "liability", false, 1));
    }

    [Fact]
    public void AMappingKeepsTheCompanyAccountTrimmedInCapitalsAndCanBeRemapped()
    {
        var mapping = AccountMapping.Create("NILE", "HQ", " a-101 ", "1000");

        (mapping.MemberAccount, mapping.GroupAccountCode).ShouldBe(("A-101", "1000"));
        mapping.MapTo("1100");
        mapping.GroupAccountCode.ShouldBe("1100");
        Should.Throw<DomainException>(() => AccountMapping.Create("NILE", "HQ", " ", "1000"));
        Should.Throw<DomainException>(() => AccountMapping.Create("NILE", "HQ", new string('9', Rules.PartyCodeMaxLength + 1), "1000"));
    }
}
