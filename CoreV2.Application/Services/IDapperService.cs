using CoreV2.Domain.Models.Common;
using Dapper;
using System.Data;

namespace CoreV2.Application.Services
{
    public interface IDapperService
    {
        //DbConnection GetDbconnection();
        int Execute(string sp, object parms = null);
        T QuerySingle<T>(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null);
        List<T> Query<T>(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null);
        Task<PagedList<T>> QueryPaginationAsync<T>(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null);
        Task<T> QuerySingleAsync<T>(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null);
        Task<List<T>> QueryAsync<T>(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null);
        SqlMapper.GridReader QueryMultiple(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null);
        Task<SqlMapper.GridReader> QueryMultipleAsync(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null);
        ExpandDataTable QueryTable(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null);
        Task<ExpandDataTable> QueryTableAsync(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null);
        T Insert<T>(string sp, object parms = null);
        T Update<T>(string sp, object parms = null);
    }
}

