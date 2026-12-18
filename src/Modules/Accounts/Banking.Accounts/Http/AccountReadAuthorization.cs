using System.Globalization;
using Banking.Accounts.Core.Ports.Out;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Banking.Accounts.Http;

internal static class AccountReadAuthorization
{
    public const string List = "Accounts.ListByCustomer";
    public const string Statement = "Accounts.Statement";

    public static void AddPolicies(IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, StatementOwnerHandler>();
        services.AddAuthorizationBuilder()
            .AddPolicy(List, policy => policy.RequireAssertion(context =>
                context.User.IsInRole("TELLER") ||
                (context.Resource is HttpContext http &&
                    AccountsCaller.CustomerId(context.User) is long customerId &&
                    http.Request.RouteValues["id"] as string == customerId.ToString(CultureInfo.InvariantCulture))))
            .AddPolicy(Statement, policy => policy.AddRequirements(new StatementOwnerRequirement()));
    }

    private sealed class StatementOwnerRequirement : IAuthorizationRequirement;

    private sealed class StatementOwnerHandler(IAccountQueries accounts)
        : AuthorizationHandler<StatementOwnerRequirement, HttpContext>
    {
        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context, StatementOwnerRequirement requirement, HttpContext http)
        {
            if (context.User.IsInRole("TELLER") ||
                (AccountsCaller.CustomerId(context.User) is long customerId &&
                    long.TryParse(http.Request.RouteValues["id"] as string, NumberStyles.AllowLeadingSign,
                        CultureInfo.InvariantCulture, out var id) &&
                    await accounts.IsOwnedByAsync(id, customerId, http.RequestAborted)))
            {
                context.Succeed(requirement);
            }
        }
    }
}
