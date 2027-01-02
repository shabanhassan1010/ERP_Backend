using ErpSystem.Application.Features.Me;
using ErpSystem.Domain.Enums;

namespace ErpSystem.UnitTests.Me;

public class PageListTests
{
    [Theory]
    [InlineData("", null, "profile")]   // a login without a role
    [InlineData("Employee", null, "profile,tickets")]
    [InlineData("Employee", PositionLevel.Employee, "profile,tickets")]   // no dashboard for now
    [InlineData("Employee", PositionLevel.Supervisor, "profile,dashboard,tickets,teams")]
    [InlineData("Employee", PositionLevel.Manager, "profile,dashboard,tickets,teams")]
    [InlineData("Employee", PositionLevel.Owner, "profile,dashboard,tickets")]
    [InlineData("HrAdmin", null, "profile,dashboard,people")]
    [InlineData("HrAdmin,Employee", PositionLevel.Employee, "profile,dashboard,tickets,people")]   // the role alone gives no teams
    [InlineData("SystemAdmin", null, "profile,dashboard,people,users,work-domains")]
    [InlineData("SystemAdmin,Employee", PositionLevel.Employee, "profile,dashboard,tickets,people,users,work-domains")]
    [InlineData("SystemAdmin,HrAdmin,Employee", PositionLevel.Supervisor, "profile,dashboard,tickets,people,teams,users,work-domains")]   // each page only once
    public void For_Should_GiveThePagesOfTheRolesAndThePosition(string roles, PositionLevel? position, string pages)
    {
        var result = PageList.For(roles.Split(',', StringSplitOptions.RemoveEmptyEntries), position, isInATeam: false, hasWorkDomain: false);

        Assert.Equal(pages.Split(','), result);
        Assert.Equal(pages.Contains("dashboard") ? "dashboard" : "profile", PageList.HomeOf(result));
    }

    [Theory]
    [InlineData(PositionLevel.Employee, "profile,tickets,teams")]
    [InlineData(PositionLevel.Supervisor, "profile,dashboard,tickets,teams")]   // only once
    public void For_Should_GiveTheTeams_ToAMember(PositionLevel position, string pages)
    {
        Assert.Equal(pages.Split(','), PageList.For(["Employee"], position, isInATeam: true, hasWorkDomain: false));
    }

    [Theory]
    [InlineData("Employee", PositionLevel.Manager, "profile,dashboard,tickets,teams,work-domains")]
    [InlineData("SystemAdmin,Employee", PositionLevel.Manager, "profile,dashboard,tickets,people,teams,users,work-domains")]   // only once
    public void For_Should_GiveTheWorkDomains_ToTheManagerAndTheSetupAdmin(string roles, PositionLevel position, string pages)
    {
        Assert.Equal(pages.Split(','), PageList.For(roles.Split(','), position, isInATeam: false, hasWorkDomain: true));
    }
}
