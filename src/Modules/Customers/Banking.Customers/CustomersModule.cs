using System.Reflection;
using Banking.Customers.Core.Ports.Out;
using Banking.Customers.Infrastructure.Persistence;
using Banking.Customers.UseCases.Create.Core;
using Banking.Shared.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Banking.Customers;

/// <summary>The only public entry point of the module besides Banking.Customers.Contracts.</summary>
public static class CustomersModule
{
    /// <summary>Assembly scanned by FastEndpoints for endpoints and validators.</summary>
    public static Assembly Assembly => typeof(CustomersModule).Assembly;

    public static IServiceCollection AddCustomersModule(this IServiceCollection services)
    {
        services.AddModuleDbContext<CustomersDbContext>();
        services.AddScoped<ICustomersUnitOfWork>(sp => sp.GetRequiredService<CustomersDbContext>());
        services.AddScoped<ICustomerRepository, CustomerPersistenceAdapter>();
        services.AddScoped<CreateCustomerUseCase>();
        return services;
    }
}
