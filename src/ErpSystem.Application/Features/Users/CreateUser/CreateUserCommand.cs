using ErpSystem.Application.Features.Users.DTOs;
using MediatR;

namespace ErpSystem.Application.Features.Users.CreateUser;

// A login for an employee that HR has recorded (LG-07). The role is always Employee.
public class CreateUserCommand : LoginFields, IRequest<UserResponse>
{
    public int EmployeeId { get; set; }
}
