using FluentValidation;

namespace ErpSystem.Application.Common.Models;

// Which page of a list: ?page=2&pageSize=20
public abstract class PageRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class PageRequestValidator : AbstractValidator<PageRequest>
{
    public PageRequestValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 1_000_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);   // nobody can ask for the whole table at once
    }
}
