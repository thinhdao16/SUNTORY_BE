using System;
using System.Linq.Expressions;
using CoreV2.Domain.Models.Common;
using Microsoft.EntityFrameworkCore.Query;

namespace CoreV2.Application.Repositories.Base
{
	public interface IEFRepository<T>
    {
        IQueryable<T> Get(
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            ulong pageNumber = 0, ulong pageSize = 0);

        IQueryable<TType> Get<TType>(
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            Expression<Func<T, TType>>? selector = null,
            ulong pageNumber = 0, ulong pageSize = 0) where TType : class;

        Task<Paged<IQueryable<T>>> GetPagination(
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            ulong pageNumber = 0, ulong pageSize = 0,
            CancellationToken cancellationToken = default);

        Task<Paged<IQueryable<TType>>> GetPagination<TType>(
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            Expression<Func<T, TType>>? selector = null,
            ulong pageNumber = 0, ulong pageSize = 0,
            CancellationToken cancellationToken = default) where TType : class;

        Task<T> GetOne(Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            CancellationToken cancellationToken = default);

        Task<TType> GetOne<TType>(Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            CancellationToken cancellationToken = default) where TType : class;

        Task<T> GetById(object id, CancellationToken cancellationToken = default);
        T Add(T entity);
        Task<List<T>> AddRangeAsync(List<T> entity, CancellationToken cancellationToken = default);
        Task Remove(object id, CancellationToken cancellationToken = default);
        void Remove(T entityToDelete);
        void Update(T entityToUpdate);
    }
}

