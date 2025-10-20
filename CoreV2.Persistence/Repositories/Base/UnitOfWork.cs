using System;
using CoreV2.Application.Repositories.Base;
using CoreV2.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CoreV2.Persistence.Repositories.Base
{
	public class UnitOfWork : IUnitOfWork, IDisposable
    {
        private readonly CustomDBContext _customDBContext;
        private Dictionary<Guid, IDbContextTransaction> _transactions;
        private bool disposed = false;

        public UnitOfWork(CustomDBContext customDBContext)
        {
            _customDBContext = customDBContext;
            _transactions = new Dictionary<Guid, IDbContextTransaction>();
        }

        public async Task<(Guid, IDbContextTransaction)> BeginTransactionAsync(System.Data.IsolationLevel isolationLevel,
            Guid transactionId = new Guid(),
            CancellationToken cancellationToken = default)
        {
            var transaction = await _customDBContext.Database.BeginTransactionAsync(isolationLevel, cancellationToken);

            return (transactionId, transaction);
        }

        public async Task CommitTransactionAsync(Guid transactionId = new Guid(), CancellationToken cancellationToken = default)
        {
            if(_transactions != null && _transactions.ContainsKey(transactionId))
            {
                await _transactions[transactionId].CommitAsync(cancellationToken);
            }
            else
            {
                await _customDBContext.Database.CommitTransactionAsync(cancellationToken);
            }
        }

        public async Task RollbackTransactionAsync(Guid transactionId = new Guid(), CancellationToken cancellationToken = default)
        {
            if (_transactions != null && _transactions.ContainsKey(transactionId))
            {
                await _transactions[transactionId].RollbackAsync(cancellationToken);
                //await _transactions[transactionId].DisposeAsync();
            }
            else
            {
                await _customDBContext.Database.RollbackTransactionAsync(cancellationToken);
            }
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _customDBContext.SaveChangesAsync(cancellationToken);
        }

        protected virtual async void Dispose(bool disposing)
        {
            if (!this.disposed)
            {
                if (disposing)
                {
                    if(_transactions != null)
                    {
                        foreach(var item in _transactions)
                        {
                            await item.Value.DisposeAsync();
                        }
                    }

                    await _customDBContext.DisposeAsync();
                }
            }
            this.disposed = true;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }
}

