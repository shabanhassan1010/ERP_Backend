using ErpSystem.Application.Features.Dashboard.DTOs;
using MediatR;

namespace ErpSystem.Application.Features.Dashboard;

// Empty on purpose: "me" comes from the token, so nobody can ask for the dashboard of another person.
public record GetDashboardQuery : IRequest<DashboardResponse>;

// The people of one department. The owner and HR open it from the list of departments.
public record GetDepartmentDashboardQuery(int DepartmentId) : IRequest<DepartmentDashboard>;
