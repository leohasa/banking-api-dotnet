using Banking.Shared.Persistence;

namespace Banking.Customers.Core.Ports.Out;

/// <summary>Transaction boundary of the customers module (its own DbContext).</summary>
internal interface ICustomersUnitOfWork : IUnitOfWork;
