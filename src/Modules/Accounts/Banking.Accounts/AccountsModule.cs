using System.Reflection;
using Banking.Accounts.Contracts;
using Banking.Accounts.Core.Ports.Out;
using Banking.Accounts.Infrastructure.Persistence;
using Banking.Accounts.UseCases.AccountStatement.Core;
using Banking.Accounts.UseCases.ListAccountsByCustomer.Core;
using Banking.Accounts.UseCases.OpenAccount.Core;
using Banking.Accounts.UseCases.Transfer.Core;
using Banking.Shared.Infrastructure;
using Banking.Shared.Infrastructure.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Banking.Accounts;

public static class AccountsModule
{
    public static Assembly Assembly => typeof(AccountsModule).Assembly;

    public static IServiceCollection AddAccountsModule(this IServiceCollection services)
    {
        services.AddModuleDbContext<AccountsDbContext>();
        services.AddScoped<IAccountsUnitOfWork>(sp => sp.GetRequiredService<AccountsDbContext>());
        services.AddScoped<IAccountRepository, AccountPersistenceAdapter>();
        services.AddScoped<AccountQueryAdapter>();
        services.AddScoped<IAccountQueries>(sp => sp.GetRequiredService<AccountQueryAdapter>());
        services.AddScoped<IAccountStatementQuery>(sp => sp.GetRequiredService<AccountQueryAdapter>());
        services.AddScoped<IAccountLookup>(sp => sp.GetRequiredService<AccountQueryAdapter>());
        services.AddScoped<IAccountOwnershipLookup>(sp => sp.GetRequiredService<AccountQueryAdapter>());
        services.AddScoped<OpenAccountUseCase>();
        services.AddScoped<ListAccountsByCustomerUseCase>();
        services.AddScoped<AccountStatementUseCase>();
        services.AddScoped<IMovementRepository, MovementPersistenceAdapter>();
        services.AddScoped<TransferUseCase>();
        return services;
    }
}
