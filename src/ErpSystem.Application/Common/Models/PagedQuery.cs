using FluentValidation;

namespace ErpSystem.Application.Common.Models;

// What the lists with a search accept in the address: ?search=cairo&isActive=true&page=2&pageSize=20
public abstract class PagedQuery : PageRequest
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }   // empty = active and inactive
}

public class PagedQueryValidator : AbstractValidator<PagedQuery>
{
    public PagedQueryValidator()
    {
        RuleFor(x => x.Search).MaximumLength(150);
        Include(new PageRequestValidator());
    }
}
