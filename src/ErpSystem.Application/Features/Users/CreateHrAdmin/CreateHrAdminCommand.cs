using ErpSystem.Application.Features.Users.DTOs;
using MediatR;

namespace ErpSystem.Application.Features.Users.CreateHrAdmin;

// A login for HR without an employee record. HR needs it to record the first company and the first employees.
public class CreateHrAdminCommand : LoginFields, IRequest<UserResponse>
{
}
