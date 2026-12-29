using ErpSystem.Application.Features.Users.DTOs;
using MediatR;

namespace ErpSystem.Application.Features.Users.CreateHrAdmin;

// A login for HR without an employee record. HR needs it to record the first company and the first employees.
public class CreateHrAdminCommand : IRequest<UserResponse>
{
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Password { get; set; } = string.Empty;   // for the first sign-in only
}
