#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Domain.Enums;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Users.ChangeRoles;

// All the roles that the person must have after the save, not only the new one. A role that is left out is taken away.
public class ChangeRolesCommand : IRequest<UserResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public Guid UserId { get; set; }
    public List<AppRole> Roles { get; set; } = [];
}

public class ChangeRolesCommandValidator : AbstractValidator<ChangeRolesCommand>
{
    public ChangeRolesCommandValidator()
    {
        // A login without a role could sign in and see almost nothing. To stop a person, the admin disables the login.
        RuleFor(x => x.Roles).NotEmpty().WithMessage("Choose at least one role.");
        RuleFor(x => x.Roles).Must(roles => roles.All(role => Enum.IsDefined(role))).WithMessage("One of the roles does not exist.")
            .When(x => x.Roles is not null);
    }
}
