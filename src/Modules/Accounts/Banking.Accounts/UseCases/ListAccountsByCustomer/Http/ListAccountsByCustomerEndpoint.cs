using Banking.Accounts.Core.ReadModel;
using Banking.Accounts.Http;
using Banking.Accounts.UseCases.ListAccountsByCustomer.Core;
using Banking.Shared.Infrastructure.Security;
using FastEndpoints;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Riok.Mapperly.Abstractions;

namespace Banking.Accounts.UseCases.ListAccountsByCustomer.Http;

internal sealed class ListAccountsByCustomerEndpoint
    : Endpoint<ListAccountsByCustomerEndpoint.ListAccountsByCustomerRequest, ListAccountsByCustomerEndpoint.ListAccountsByCustomerResponse[]>
{
    public override void Configure()
    {
        Get("/api/customers/{id}/accounts");
        Roles("TELLER", "CUSTOMER");
        Policies(AuthorizationPolicies.TellerOrCustomerOwner);
    }

    public override async Task HandleAsync(ListAccountsByCustomerRequest request, CancellationToken ct)
    {
        var useCase = HttpContext.RequestServices.GetRequiredService<ListAccountsByCustomerUseCase>();
        var result = await useCase.ExecuteAsync(ListAccountsByCustomerWebMapper.ToQuery(request), ct);
        await Send.OkAsync(ListAccountsByCustomerWebMapper.ToResponse(result), ct);
    }

    internal sealed record ListAccountsByCustomerRequest([property: RouteParam] string? Id);

    internal sealed record ListAccountsByCustomerResponse(long Id, long CustomerId, string Type, decimal Balance);

    internal sealed class RequestValidator : Validator<ListAccountsByCustomerRequest>
    {
        public RequestValidator() =>
            RuleFor(r => r.Id).Cascade(CascadeMode.Stop)
                .Must(AccountRequestParameters.IsId).WithMessage("El parámetro 'id' no tiene un valor válido")
                .WithErrorCode("invalid-parameter")
                .Must(id => AccountRequestParameters.ParseId(id) > 0).WithMessage("El identificador debe ser positivo");
    }
}

[Mapper]
internal static partial class ListAccountsByCustomerWebMapper
{
    public static partial ListAccountsByCustomerQuery ToQuery(ListAccountsByCustomerEndpoint.ListAccountsByCustomerRequest request);

    public static partial ListAccountsByCustomerEndpoint.ListAccountsByCustomerResponse[] ToResponse(
        IReadOnlyList<AccountDetails> accounts);

    private static long ToRouteId(string? value) => AccountRequestParameters.ParseId(value);
}
