namespace Banking.Shared.Persistence;

/// <summary>Transaction boundary of a module, the .NET counterpart of Spring's @Transactional.</summary>
public interface IUnitOfWork
{
    Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}

/// <summary>Disposing a transaction that was not committed rolls it back and discards its events.</summary>
public interface ITransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
