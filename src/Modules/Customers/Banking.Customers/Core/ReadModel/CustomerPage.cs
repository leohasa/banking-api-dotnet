namespace Banking.Customers.Core.ReadModel;

internal sealed record CustomerPage(IReadOnlyList<CustomerDetails> Content, CustomerPageMetadata Page);

internal sealed record CustomerPageMetadata(int Size, int Number, long TotalElements, int TotalPages);
