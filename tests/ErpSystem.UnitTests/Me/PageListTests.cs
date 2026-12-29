using ErpSystem.Application.Features.Me;

namespace ErpSystem.UnitTests.Me;

public class PageListTests
{
    [Theory]
    [InlineData("", "profile")]   // a login without a role
    [InlineData("Employee", "profile,tickets")]
    [InlineData("HrAdmin", "profile,people")]
    [InlineData("HrAdmin,Employee", "profile,tickets,people")]
    [InlineData("SystemAdmin", "profile,people,users,work-domains")]
    [InlineData("SystemAdmin,Employee", "profile,tickets,people,users,work-domains")]
    [InlineData("SystemAdmin,HrAdmin,Employee", "profile,tickets,people,users,work-domains")]   // people only once
    public void For_Should_GiveThePagesOfTheRoles(string roles, string pages)
    {
        var result = PageList.For(roles.Split(',', StringSplitOptions.RemoveEmptyEntries));

        Assert.Equal(pages.Split(','), result);
    }
}
