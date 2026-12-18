using Banking.Accounts.Domain;
using Banking.Accounts.UseCases.OpenAccount.Core;
using FastEndpoints;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Riok.Mapperly.Abstractions;

namespace Banking.Accounts.UseCases.OpenAccount.Http;

internal sealed class OpenAccountEndpoint
    : Endpoint<OpenAccountEndpoint.OpenAccountRequest, OpenAccountEndpoint.OpenAccountResponse>
{
    public override void Configure()
    {
        Post("/api/accounts");
        Roles("TELLER");
    }

    public override async Task HandleAsync(OpenAccountRequest request, CancellationToken ct)
    {
        var useCase = HttpContext.RequestServices.GetRequiredService<OpenAccountUseCase>();
        var result = await useCase.ExecuteAsync(OpenAccountWebMapper.ToCommand(request.Body!), ct);
        await Send.ResponseAsync(OpenAccountWebMapper.ToResponse(result), StatusCodes.Status201Created, ct);
    }

    internal sealed class OpenAccountRequest
    {
        [FromBody]
        public OpenAccountBody? Body { get; set; }
    }

    internal sealed record OpenAccountBody(long? CustomerId, string? Type);

    internal sealed record OpenAccountResponse(long Id, long CustomerId, string Type, decimal Balance);

    internal sealed class RequestValidator : Validator<OpenAccountRequest>
    {
        public RequestValidator()
        {
            RuleFor(r => r.Body).NotNull()
                .WithMessage("El cuerpo no es un JSON válido o contiene valores no permitidos")
                .WithErrorCode("malformed-body");

            When(r => r.Body is not null, () =>
            {
                RuleFor(r => r.Body!.CustomerId)
                    .NotNull().WithMessage("El cliente es obligatorio")
                    .GreaterThan(0).WithMessage("El identificador del cliente debe ser positivo")
                    .OverridePropertyName("customerId");
                RuleFor(r => r.Body!.Type)
                    .NotNull().WithMessage("El tipo de cuenta es obligatorio")
                    .Must(type => type is null or nameof(AccountType.CHECKING) or nameof(AccountType.SAVINGS))
                    .WithMessage("El cuerpo no es un JSON válido o contiene valores no permitidos")
                    .WithErrorCode("malformed-body")
                    .OverridePropertyName("type");
            });
        }
    }
}

[Mapper]
internal static partial class OpenAccountWebMapper
{
    public static partial OpenAccountCommand ToCommand(OpenAccountEndpoint.OpenAccountBody request);

    public static partial OpenAccountEndpoint.OpenAccountResponse ToResponse(OpenAccountResult result);
}
