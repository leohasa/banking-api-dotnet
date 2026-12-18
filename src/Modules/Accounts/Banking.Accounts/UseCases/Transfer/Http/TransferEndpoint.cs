using Banking.Accounts.Core.Ports.Out;
using Banking.Accounts.Http;
using Banking.Accounts.UseCases.Transfer.Core;
using FastEndpoints;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Riok.Mapperly.Abstractions;

namespace Banking.Accounts.UseCases.Transfer.Http;

internal sealed class TransferEndpoint(TransferUseCase useCase, IAccountQueries accounts)
    : Endpoint<TransferEndpoint.TransferRequest, TransferEndpoint.TransferResponse>
{
    public override void Configure()
    {
        Post("/api/transfers");
        Roles("CUSTOMER");
    }

    public override async Task HandleAsync(TransferRequest request, CancellationToken ct)
    {
        var command = TransferWebMapper.ToCommand(request.Body!);
        if (AccountsCaller.CustomerId(User) is not long customerId ||
            !await accounts.IsOwnedByAsync(command.SourceAccountId, customerId, ct))
        {
            await HttpContext.ForbidAsync();
            return;
        }

        var result = await useCase.ExecuteAsync(command, ct);
        await Send.ResponseAsync(TransferWebMapper.ToResponse(result), StatusCodes.Status201Created, ct);
    }

    internal sealed class TransferRequest
    {
        [FromBody]
        public TransferBody? Body { get; set; }
    }

    internal sealed record TransferBody(long? SourceAccountId, long? TargetAccountId, decimal? Amount);

    internal sealed record TransferResponse(Guid TransferId, long SourceAccountId, decimal SourceBalance,
        long TargetAccountId, decimal TargetBalance, decimal Amount, DateTime OccurredAt);

    internal sealed class RequestValidator : Validator<TransferRequest>
    {
        public RequestValidator()
        {
            RuleFor(r => r.Body).NotNull()
                .WithMessage("El cuerpo no es un JSON válido o contiene valores no permitidos")
                .WithErrorCode("malformed-body");

            When(r => r.Body is not null, () =>
            {
                RuleFor(r => r.Body!.SourceAccountId)
                    .NotNull().WithMessage("La cuenta de origen es obligatoria")
                    .GreaterThan(0).WithMessage("El identificador de la cuenta de origen debe ser positivo")
                    .OverridePropertyName("sourceAccountId");
                RuleFor(r => r.Body!.TargetAccountId)
                    .NotNull().WithMessage("La cuenta de destino es obligatoria")
                    .GreaterThan(0).WithMessage("El identificador de la cuenta de destino debe ser positivo")
                    .OverridePropertyName("targetAccountId");
                RuleFor(r => r.Body!.Amount)
                    .NotNull().WithMessage("El monto es obligatorio")
                    .GreaterThan(0).WithMessage("El monto debe ser mayor que cero")
                    .Must(amount => amount is null || (decimal.Abs(amount.Value) < 100_000_000_000_000_000m &&
                        amount.Value.Scale <= 2)).WithMessage("El monto admite como máximo dos decimales")
                    .OverridePropertyName("amount");
                RuleFor(r => r.Body!)
                    .Must(body => body.SourceAccountId is null || body.SourceAccountId != body.TargetAccountId)
                    .WithMessage("La cuenta de origen y la de destino deben ser distintas")
                    .OverridePropertyName("differentAccounts");
            });
        }
    }
}

[Mapper]
internal static partial class TransferWebMapper
{
    public static partial TransferCommand ToCommand(TransferEndpoint.TransferBody request);
    public static partial TransferEndpoint.TransferResponse ToResponse(TransferResult result);
}
