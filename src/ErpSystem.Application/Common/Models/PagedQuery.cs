using FluentValidation;

namespace ErpSystem.Application.Common.Models;

// What every list accepts in the address: ?search=cairo&isActive=true&page=2&pageSize=20
public abstract class PagedQuery
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }   // empty = active and inactive
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class PagedQueryValidator : AbstractValidator<PagedQuery>
{
    public PagedQueryValidator()
    {
        RuleFor(x => x.Search).MaximumLength(150);
        RuleFor(x => x.Page).InclusiveBetween(1, 1_000_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);   // nobody can ask for the whole table at once
    }
}
