using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Banking.Shared.Infrastructure.Security;

public sealed record CustomerOwnerRequirement(string RouteParameter = "id") : IAuthorizationRequirement;

public sealed record AccountOwnerRequirement(string RouteParameter = "id") : IAuthorizationRequirement;

public sealed class CustomerOwnerHandler(ResourceOwnership ownership)
    : AuthorizationHandler<CustomerOwnerRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CustomerOwnerRequirement requirement)
    {
        if (context.Resource is not HttpContext http)
        {
            return Task.CompletedTask;
        }

        var id = http.GetRouteValue(requirement.RouteParameter)?.ToString();
        if (ownership.CanAccessCustomer(context.User, id))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public sealed class AccountOwnerHandler(ResourceOwnership ownership)
    : AuthorizationHandler<AccountOwnerRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AccountOwnerRequirement requirement)
    {
        if (context.Resource is not HttpContext http)
        {
            return;
        }

        var id = http.GetRouteValue(requirement.RouteParameter)?.ToString();
        if (await ownership.CanAccessAccountAsync(context.User, id, http.RequestAborted))
        {
            context.Succeed(requirement);
        }
    }
}
