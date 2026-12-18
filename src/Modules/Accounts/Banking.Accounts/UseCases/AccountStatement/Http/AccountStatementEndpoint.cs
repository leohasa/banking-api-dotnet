using Banking.Accounts.Http;
using Banking.Accounts.UseCases.AccountStatement.Core;
using FastEndpoints;
using FluentValidation;
using Riok.Mapperly.Abstractions;

namespace Banking.Accounts.UseCases.AccountStatement.Http;

internal sealed class AccountStatementEndpoint(AccountStatementUseCase useCase)
    : Endpoint<AccountStatementEndpoint.AccountStatementRequest, AccountStatementEndpoint.AccountStatementResponse>
{
    public override void Configure()
    {
        Get("/api/accounts/{id}/statement");
        Roles("TELLER", "CUSTOMER");
        Policies(Banking.Shared.Infrastructure.Security.AuthorizationPolicies.TellerOrAccountOwner);
    }

    public override async Task HandleAsync(AccountStatementRequest request, CancellationToken ct)
    {
        var result = await useCase.ExecuteAsync(AccountStatementWebMapper.ToQuery(request), ct);
        await Send.OkAsync(AccountStatementWebMapper.ToResponse(result), ct);
    }

    internal sealed record AccountStatementRequest(
        [property: RouteParam] string? Id, [property: QueryParam] string? From, [property: QueryParam] string? To);

    internal sealed record AccountStatementResponse(long AccountId, DateOnly From, DateOnly To, Line[] Lines);

    internal sealed record Line(DateTime OccurredAt, string Type, decimal Amount, Guid TransferId);

    internal sealed class RequestValidator : Validator<AccountStatementRequest>
    {
        public RequestValidator()
        {
            RuleFor(r => r.Id).Cascade(CascadeMode.Stop)
                .Must(AccountRequestParameters.IsId).WithMessage("El parámetro 'id' no tiene un valor válido")
                .WithErrorCode("invalid-parameter")
                .Must(id => AccountRequestParameters.ParseId(id) > 0).WithMessage("El identificador debe ser positivo");
            RuleFor(r => r.From).Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Required parameter 'from' is not present.").WithErrorCode("missing-parameter")
                .Must(AccountRequestParameters.IsDate).WithMessage("El parámetro 'from' no tiene un valor válido")
                .WithErrorCode("invalid-parameter");
            RuleFor(r => r.To).Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Required parameter 'to' is not present.").WithErrorCode("missing-parameter")
                .Must(AccountRequestParameters.IsDate).WithMessage("El parámetro 'to' no tiene un valor válido")
                .WithErrorCode("invalid-parameter");
        }
    }
}

[Mapper]
internal static partial class AccountStatementWebMapper
{
    public static partial AccountStatementQuery ToQuery(AccountStatementEndpoint.AccountStatementRequest request);
    public static partial AccountStatementEndpoint.AccountStatementResponse ToResponse(AccountStatementResult result);

    private static long ToRouteId(string? value) => AccountRequestParameters.ParseId(value);
    private static DateOnly ToBankDate(string? value) => AccountRequestParameters.ParseDate(value);
}
