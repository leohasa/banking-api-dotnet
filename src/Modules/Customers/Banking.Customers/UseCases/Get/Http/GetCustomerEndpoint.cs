using Banking.Customers.Core.ReadModel;
using Banking.Customers.UseCases.Get.Core;
using FastEndpoints;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Riok.Mapperly.Abstractions;

namespace Banking.Customers.UseCases.Get.Http;

internal sealed class GetCustomerEndpoint(GetCustomerUseCase useCase)
    : Endpoint<GetCustomerEndpoint.GetCustomerRequest, GetCustomerEndpoint.GetCustomerResponse>
{
    public override void Configure()
    {
        Get("/api/customers/{id}");
        Roles("TELLER", "CUSTOMER");
        Policy(policy => policy.RequireAssertion(context =>
            context.User.IsInRole("TELLER") ||
            (context.Resource is HttpContext http &&
             context.User.FindFirst("customer_id")?.Value is { } customerId &&
             string.Equals(customerId, http.Request.RouteValues["id"] as string, StringComparison.Ordinal))));
    }

    public override async Task HandleAsync(GetCustomerRequest request, CancellationToken ct)
    {
        var result = await useCase.ExecuteAsync(GetCustomerWebMapper.ToQuery(request), ct);
        await Send.ResponseAsync(GetCustomerWebMapper.ToResponse(result), cancellation: ct);
    }

    internal sealed record GetCustomerRequest([property: RouteParam] long Id);
    internal sealed record GetCustomerResponse(long Id, string Name, string Email, string? PhotoReference);

    internal sealed class RequestValidator : Validator<GetCustomerRequest>
    {
        public RequestValidator()
        {
            RuleFor(r => r.Id).GreaterThan(0).WithMessage("El identificador debe ser positivo");
        }
    }
}

[Mapper]
internal static partial class GetCustomerWebMapper
{
    public static partial GetCustomerQuery ToQuery(GetCustomerEndpoint.GetCustomerRequest request);
    public static partial GetCustomerEndpoint.GetCustomerResponse ToResponse(CustomerDetails details);
}
