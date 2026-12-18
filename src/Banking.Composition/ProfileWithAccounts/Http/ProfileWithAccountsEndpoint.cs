using Banking.Accounts.Contracts;
using Banking.Composition.ProfileWithAccounts.Core;
using Banking.Customers.Contracts;
using Banking.Shared.Infrastructure.Security;
using FastEndpoints;
using FluentValidation;
using Riok.Mapperly.Abstractions;

namespace Banking.Composition.ProfileWithAccounts.Http;

internal sealed class ProfileWithAccountsEndpoint(ProfileWithAccountsComposition composition)
    : Endpoint<ProfileWithAccountsEndpoint.ProfileWithAccountsRequest, ProfileWithAccountsEndpoint.ProfileWithAccountsResponse>
{
    public override void Configure()
    {
        Get("/api/customers/{id}/profile-with-accounts");
        Roles("TELLER", "CUSTOMER");
        Policies(AuthorizationPolicies.TellerOrCustomerOwner);
    }

    public override async Task HandleAsync(ProfileWithAccountsRequest request, CancellationToken ct)
    {
        var result = await composition.ExecuteAsync(ProfileWithAccountsWebMapper.ToQuery(request), ct);
        await Send.OkAsync(ProfileWithAccountsWebMapper.ToResponse(result), ct);
    }

    internal sealed record ProfileWithAccountsRequest([property: RouteParam] long Id);

    internal sealed record ProfileWithAccountsResponse(
        CustomerResponse Customer,
        IReadOnlyList<AccountResponse> Accounts);

    internal sealed record CustomerResponse(long Id, string Name, string Email);

    internal sealed record AccountResponse(long Id, string Type, decimal Balance);

    internal sealed class RequestValidator : Validator<ProfileWithAccountsRequest>
    {
        public RequestValidator()
        {
            RuleFor(r => r.Id).GreaterThan(0).WithMessage("El identificador debe ser positivo");
        }
    }
}

[Mapper]
internal static partial class ProfileWithAccountsWebMapper
{
    [MapProperty(nameof(ProfileWithAccountsEndpoint.ProfileWithAccountsRequest.Id), nameof(ProfileWithAccountsQuery.CustomerId))]
    public static partial ProfileWithAccountsQuery ToQuery(ProfileWithAccountsEndpoint.ProfileWithAccountsRequest request);

    public static partial ProfileWithAccountsEndpoint.ProfileWithAccountsResponse ToResponse(ProfileWithAccountsResult result);

    private static partial ProfileWithAccountsEndpoint.CustomerResponse MapCustomer(CustomerSummary summary);

    private static partial ProfileWithAccountsEndpoint.AccountResponse MapAccount(AccountSummary summary);
}
