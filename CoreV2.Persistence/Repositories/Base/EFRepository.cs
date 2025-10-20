using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Models.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using System.Linq.Expressions;

namespace CoreV2.Persistence.Repositories.Base
{
    public class EFRepository<T> : IEFRepository<T> where T : class
    {
        private readonly DbContext _context;
        private readonly DbSet<T> _dbSet;
        private readonly IMapper _mapper;

        public EFRepository(DbContext context,
            IMapper mapper)
        {
            _context = context;
            _dbSet = _context.Set<T>();
            _mapper = mapper;
        }

        public virtual IQueryable<T> Get(
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            ulong pageNumber = 0, ulong pageSize = 0)
        {
            IQueryable<T> query = _dbSet;

            if (filter != null)
            {
                query = query.Where(filter);
            }

            if (includes != null)
            {
                query = includes(query);
            }

            if (orderBy != null)
            {
                query = orderBy(query);
            }

            if (pageSize > 0)
            {
                query = query.Skip(Convert.ToInt32(pageNumber * pageSize)).Take(Convert.ToInt32(pageSize));
            }

            return query;
        }

        public virtual IQueryable<TType> Get<TType>(
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            Expression<Func<T, TType>>? selector = null,
            ulong pageNumber = 0, ulong pageSize = 0) where TType : class
        {
            IQueryable<T> query = _dbSet;

            if (filter != null)
            {
                query = query.Where(filter);
            }

            if (includes != null)
            {
                query = includes(query);
            }

            if (orderBy != null)
            {
                query = orderBy(query);
            }

            if (pageSize > 0)
            {
                query = query.Skip(Convert.ToInt32(pageNumber * pageSize)).Take(Convert.ToInt32(pageSize));
            }

            return query.Select(selector);
        }

        public virtual async Task<Paged<IQueryable<T>>> GetPagination(
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            ulong pageNumber = 0, ulong pageSize = 0,
            CancellationToken cancellationToken = default)
        {
            var data = Get(filter, orderBy, includes, pageNumber, pageSize);

            if (pageSize > 0)
            {
                var total = filter != null
                    ? await _dbSet.Where(filter).CountAsync(cancellationToken)
                    : await _dbSet.CountAsync(cancellationToken);

                return PagedHelper.CreatePagedReponse(data, new PagedFilter(pageNumber, pageSize), total);
            }

            return new Paged<IQueryable<T>>(data, pageNumber, pageSize);
        }

        public virtual async Task<Paged<IQueryable<TType>>> GetPagination<TType>(
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            Expression<Func<T, TType>>? selector = null,
            ulong pageNumber = 0, ulong pageSize = 0,
            CancellationToken cancellationToken = default) where TType : class
        {
            var data = Get(filter, orderBy, includes, selector, pageNumber, pageSize);

            if (pageSize > 0)
            {
                var total = filter != null
                    ? await _dbSet.Where(filter).CountAsync(cancellationToken)
                    : await _dbSet.CountAsync(cancellationToken);

                return PagedHelper.CreatePagedReponse(data, new PagedFilter(pageNumber, pageSize), total);
            }

            return new Paged<IQueryable<TType>>(data, pageNumber, pageSize);
        }

        public virtual async Task<T> GetOne(Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            CancellationToken cancellationToken = default)
        {
            IQueryable<T> query = _dbSet;

            if (filter != null)
            {
                query = query.Where(filter);
            }

            if (includes != null)
            {
                query = includes(query);
            }

            if (orderBy != null)
            {
                query = orderBy(query);
            }

            return await query.FirstOrDefaultAsync(cancellationToken: cancellationToken);
        }

        public virtual async Task<TType> GetOne<TType>(Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? includes = null,
            CancellationToken cancellationToken = default) where TType : class
        {
            IQueryable<T> query = _dbSet;

            if (filter != null)
            {
                query = query.Where(filter);
            }

            if (includes != null)
            {
                query = includes(query);
            }

            if (orderBy != null)
            {
                query = orderBy(query);
            }

            var mappedQuery = _mapper.ProjectTo<TType>(query);

            return await mappedQuery.FirstOrDefaultAsync(cancellationToken);
        }

        public virtual async Task<T> GetById(object id, CancellationToken cancellationToken = default)
        {
            return await _dbSet.FindAsync(id, cancellationToken);
        }

        public virtual T Add(T entity)
        {
            _dbSet.Add(entity);
            return entity;
        }

        public virtual async Task<T> AddAsync(T entity)
        {
            await _dbSet.AddAsync(entity);
            return entity;
        }

        public virtual async Task<List<T>> AddRangeAsync(List<T> entity, CancellationToken cancellationToken = default)
        {
            await _dbSet.AddRangeAsync(entity, cancellationToken);
            return entity;
        }

        public virtual void Update(T entityToUpdate)
        {
            _dbSet.Attach(entityToUpdate);
            _context.Entry(entityToUpdate).State = EntityState.Modified;
        }

        public virtual async Task Remove(object id, CancellationToken cancellationToken = default)
        {
            T entityToDelete = await _dbSet.FindAsync(id, cancellationToken);
            Remove(entityToDelete);
        }

        public virtual void Remove(T entityToDelete)
        {
            if (_context.Entry(entityToDelete).State == EntityState.Detached)
            {
                _context.Attach(entityToDelete);
            }
            _context.Remove(entityToDelete);
        }
    }
}

