using Microsoft.Extensions.DependencyInjection;

namespace ErpSystem.Application;

public static class ModuleApplicationDependencies
{
    // Empty for now: MediatR and FluentValidation are added with the first feature.
    public static IServiceCollection AddApplicationDependencies(this IServiceCollection services)
    {
        return services;
    }
}
