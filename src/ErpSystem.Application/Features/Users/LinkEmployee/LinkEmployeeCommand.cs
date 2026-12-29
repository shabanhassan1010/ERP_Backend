#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Users.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Users.LinkEmployee;

// For a login that was made before its employee record: the first HR person, and the first system admin.
public class LinkEmployeeCommand : IRequest<UserResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public Guid UserId { get; set; }
    public int EmployeeId { get; set; }
}

public class LinkEmployeeCommandValidator : AbstractValidator<LinkEmployeeCommand>
{
    public LinkEmployeeCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Choose the employee.");
    }
}
