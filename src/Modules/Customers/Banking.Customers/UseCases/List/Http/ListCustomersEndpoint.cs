using Banking.Customers.Core.ReadModel;
using Banking.Customers.UseCases.List.Core;
using FastEndpoints;
using FluentValidation;
using Riok.Mapperly.Abstractions;

namespace Banking.Customers.UseCases.List.Http;

internal sealed class ListCustomersEndpoint(ListCustomersUseCase useCase)
    : Endpoint<ListCustomersEndpoint.ListCustomersRequest, ListCustomersEndpoint.ListCustomersPageResponse>
{
    public override void Configure()
    {
        Get("/api/customers");
        Roles("TELLER");
    }

    public override async Task HandleAsync(ListCustomersRequest request, CancellationToken ct)
    {
        var result = await useCase.ExecuteAsync(ListCustomersWebMapper.ToQuery(request), ct);
        await Send.ResponseAsync(ListCustomersWebMapper.ToResponse(result), cancellation: ct);
    }

    internal sealed record ListCustomersRequest(string? Name, int? Page, int? Size, string? Sort);
    internal sealed record ListCustomersResponse(long Id, string Name, string Email, string? PhotoReference);
    internal sealed record ListCustomersPageResponse(IReadOnlyList<ListCustomersResponse> Content, PageMetadata Page);
    internal sealed record PageMetadata(int Size, int Number, long TotalElements, int TotalPages);

    internal sealed class RequestValidator : Validator<ListCustomersRequest>
    {
        public RequestValidator()
        {
            RuleFor(r => r.Name).MaximumLength(120).WithMessage("El filtro por nombre admite como máximo 120 caracteres");
            RuleFor(r => r.Page).GreaterThanOrEqualTo(0).WithMessage("La página debe ser 0 o mayor");
            RuleFor(r => r.Size)
                .GreaterThanOrEqualTo(1).WithMessage("El tamaño de página debe ser al menos 1")
                .LessThanOrEqualTo(100).WithMessage("El tamaño de página debe ser como máximo 100");
            RuleFor(r => r.Sort).Must(sort => sort is null or "id,asc" or "id,desc" or "name,asc" or "name,desc")
                .WithMessage("El orden debe ser id o name, seguido de asc o desc (por ejemplo, name,asc)");
        }
    }
}

[Mapper]
internal static partial class ListCustomersWebMapper
{
    public static ListCustomersQuery ToQuery(ListCustomersEndpoint.ListCustomersRequest request) =>
        new(string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim(),
            request.Page ?? 0, request.Size ?? 20, request.Sort switch
            {
                "id,asc" => CustomerSort.IdAscending,
                "id,desc" => CustomerSort.IdDescending,
                "name,desc" => CustomerSort.NameDescending,
                _ => CustomerSort.NameAscending,
            });

    public static partial ListCustomersEndpoint.ListCustomersPageResponse ToResponse(CustomerPage page);
    private static partial ListCustomersEndpoint.ListCustomersResponse ToResponse(CustomerDetails details);
    private static partial ListCustomersEndpoint.PageMetadata ToResponse(CustomerPageMetadata page);
}
