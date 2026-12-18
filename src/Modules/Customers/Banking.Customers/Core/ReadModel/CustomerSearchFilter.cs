namespace Banking.Customers.Core.ReadModel;

internal enum CustomerSort { NameAscending, NameDescending, IdAscending, IdDescending }

internal sealed record CustomerSearchFilter(string? Name, int Page, int Size, CustomerSort Sort);
