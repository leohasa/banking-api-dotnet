using Banking.Customers.UseCases.Edit.Core;
using FastEndpoints;
using FluentValidation;
using Riok.Mapperly.Abstractions;

namespace Banking.Customers.UseCases.Edit.Http;

internal sealed class EditCustomerEndpoint(EditCustomerUseCase useCase)
    : Endpoint<EditCustomerEndpoint.EditCustomerRequest, EditCustomerEndpoint.EditCustomerResponse>
{
    public override void Configure()
    {
        Put("/api/customers/{id}");
        Roles("TELLER");
    }

    public override async Task HandleAsync(EditCustomerRequest request, CancellationToken ct)
    {
        var result = await useCase.ExecuteAsync(EditCustomerWebMapper.ToCommand(request), ct);
        await Send.ResponseAsync(EditCustomerWebMapper.ToResponse(result), cancellation: ct);
    }

    internal sealed record EditCustomerRequest([property: RouteParam] long Id, string Name, string Email);
    internal sealed record EditCustomerResponse(long Id, string Name, string Email);

    internal sealed class RequestValidator : Validator<EditCustomerRequest>
    {
        public RequestValidator()
        {
            RuleFor(r => r.Id).GreaterThan(0).WithMessage("El identificador debe ser positivo");
            RuleFor(r => r.Name)
                .NotEmpty().WithMessage("El nombre es obligatorio")
                .MaximumLength(120).WithMessage("El nombre admite como máximo 120 caracteres");
            RuleFor(r => r.Email)
                .NotEmpty().WithMessage("El correo es obligatorio")
                .EmailAddress().WithMessage("El correo no tiene un formato válido")
                .MaximumLength(254).WithMessage("El correo admite como máximo 254 caracteres");
        }
    }
}

[Mapper]
internal static partial class EditCustomerWebMapper
{
    public static partial EditCustomerCommand ToCommand(EditCustomerEndpoint.EditCustomerRequest request);
    public static partial EditCustomerEndpoint.EditCustomerResponse ToResponse(EditCustomerResult result);
}
