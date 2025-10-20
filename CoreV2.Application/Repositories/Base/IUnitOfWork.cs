using System;
using Microsoft.EntityFrameworkCore.Storage;

namespace CoreV2.Application.Repositories.Base
{
	public interface IUnitOfWork
	{
        Task<(Guid, IDbContextTransaction)> BeginTransactionAsync(System.Data.IsolationLevel isolationLevel = System.Data.IsolationLevel.ReadCommitted,
            Guid transactionId = new Guid(),
            CancellationToken cancellationToken = default);

        Task CommitTransactionAsync(Guid transactionId = new Guid(), CancellationToken cancellationToken = default);
        Task RollbackTransactionAsync(Guid transactionId = new Guid(), CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}

