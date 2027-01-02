#region
using System.Reflection;
using ErpSystem.Application.Behaviors;
using ErpSystem.Application.Features.Auth;
using ErpSystem.Application.Features.Employees;
using ErpSystem.Application.Features.Employees.ChangePosition;
using ErpSystem.Application.Features.Employees.Transfer;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Features.Teams;
using ErpSystem.Application.Features.WorkDomains;
using ErpSystem.Application.Features.Users;
using ErpSystem.Application.Interfaces;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
#endregion

namespace ErpSystem.Application;

public static class ModuleApplicationDependencies
{
    public static IServiceCollection AddApplicationDependencies(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Finds every handler and validator in this project, so a new feature needs no line here.
        services.AddMediatR(options =>
        {
            options.RegisterServicesFromAssembly(assembly);
            options.AddOpenBehavior(typeof(ValidationBehavior<,>));   // <,> = for every request
        });
        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<ReportingLine>();
        services.AddScoped<DepartmentLeads>();
        services.AddScoped<EmployeeLocker>();
        services.AddScoped<EmployeeCodeMaker>();
        services.AddScoped<PositionChangePlanner>();
        services.AddScoped<TransferPlanner>();
        services.AddScoped<TeamAccess>();
        services.AddScoped<TeamLeaver>();
        services.AddScoped<WorkDomainAccess>();
        services.AddScoped<ServiceRoleLeaver>();
        services.AddScoped<LoginCreator>();
        services.AddScoped<EmployeeLink>();
        services.AddScoped<LastAdminRule>();
        services.AddScoped<LoginCloser>();
        services.AddScoped<Notifier>();

        return services;
    }
}
