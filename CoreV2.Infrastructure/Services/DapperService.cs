using CoreV2.Application.Services;
using CoreV2.Domain.Models.Common;
using Dapper;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System.Data;
using System.Reflection;

namespace CoreV2.Infrastructure.Services
{
    public class DapperService : IDapperService, IDisposable
    {
        private readonly IConfiguration _config;
        private readonly IDbConnection _dbConnection;
        private readonly string _connectionstring = "ReadConnection";

        public DapperService(IConfiguration config)
        {
            _config = config;
            _dbConnection = new MySqlConnection(_config.GetConnectionString(_connectionstring));
        }

        //public DbConnection GetDbconnection()
        //{
        //    return new MySqlConnection(_config.GetConnectionString(_connectionstring));
        //}

        public void Dispose()
        {
            if (_dbConnection.State == ConnectionState.Open)
                _dbConnection.Close();

            _dbConnection.Dispose();
        }

        public int Execute(string sp, object parms)
        {
            throw new NotImplementedException();
        }

        public T QuerySingle<T>(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null)
        {
            if (_dbConnection.State == ConnectionState.Closed)
                _dbConnection.Open();

            return _dbConnection.QueryFirstOrDefault<T>(sp, parms, commandType: commandType, transaction: transaction);
        }

        public List<T> Query<T>(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null)
        {
            if (_dbConnection.State == ConnectionState.Closed)
                _dbConnection.Open();

            return _dbConnection.Query<T>(sp, parms, commandType: commandType, transaction: transaction).ToList();
        }

        public async Task<T> QuerySingleAsync<T>(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null)
        {
            if (_dbConnection.State == ConnectionState.Closed)
                _dbConnection.Open();

            return await _dbConnection.QueryFirstOrDefaultAsync<T>(sp, parms, commandType: commandType, transaction: transaction);
        }

        public async Task<PagedList<T>> QueryPaginationAsync<T>(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null)
        {
            if (_dbConnection.State == ConnectionState.Closed)
                _dbConnection.Open();

            var reader = await _dbConnection.QueryMultipleAsync(sp, parms, commandType: commandType, transaction: transaction);

            var count = reader.Read<ulong>().FirstOrDefault();
            List<T> list = reader.Read<T>().ToList();

            return new PagedList<T>(list, GetPropValue<int>(parms, "PageNumber") > 0
               ? GetPropValue<ulong>(parms, "PageNumber")
               : 0, GetPropValue<ulong>(parms, "PageSize"), count);
        }

        public SqlMapper.GridReader QueryMultiple(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null)
        {
            if (_dbConnection.State == ConnectionState.Closed)
                _dbConnection.Open();

            return _dbConnection.QueryMultiple(sp, parms, commandType: commandType, transaction: transaction);
        }

        public async Task<SqlMapper.GridReader> QueryMultipleAsync(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null)
        {
            if (_dbConnection.State == ConnectionState.Closed)
                _dbConnection.Open();

            return await _dbConnection.QueryMultipleAsync(sp, parms, commandType: commandType, transaction: transaction);
        }

        public async Task<List<T>> QueryAsync<T>(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null)
        {
            if (_dbConnection.State == ConnectionState.Closed)
                _dbConnection.Open();

            return (await _dbConnection.QueryAsync<T>(sp, parms, commandType: commandType, transaction: transaction)).ToList();
        }

        public ExpandDataTable QueryTable(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null)
        {
            var items = _dbConnection.Query<dynamic>(sp, parms, commandType: commandType, transaction: transaction).ToList();

            if (items == null)
            {
                return null;
            }

            var data = items.ToArray();
            if (data.Length == 0)
            {
                return null;
            }

            var dataTable = new ExpandDataTable();
            foreach (var pair in ((IDictionary<string, object>)data[0]))
            {
                dataTable.Columns.Add(pair.Key, (pair.Value ?? string.Empty).GetType());
            }

            foreach (var d in data)
            {
                dataTable.Rows.Add(((IDictionary<string, object>)d).Values.ToArray());
            }

            return dataTable;
        }

        public async Task<ExpandDataTable> QueryTableAsync(string sp, object parms = null, CommandType commandType = CommandType.Text, IDbTransaction transaction = null)
        {
            var items = (await _dbConnection.QueryAsync<dynamic>(sp, parms, commandType: commandType, transaction: transaction)).ToList();

            if (items == null)
            {
                return null;
            }

            var data = items.ToArray();
            if (data.Length == 0)
            {
                return null;
            }

            var dataTable = new ExpandDataTable();

            foreach (var pair in (IDictionary<string, object>)data[0])
            {
                dataTable.Columns.Add(pair.Key, (pair.Value ?? string.Empty).GetType());
                dataTable.ExpandColumns.Add(new ExpandColumnDataTable());
                dataTable.ExpandRows.Add(new ExpandRowDataTable());
            }

            foreach (var d in data)
            {
                dataTable.Rows.Add(((IDictionary<string, object>)d).Values.ToArray());
            }

            return dataTable;
        }

        public T Insert<T>(string sp, object parms = null)
        {
            T result;

            try
            {
                if (_dbConnection.State == ConnectionState.Closed)
                    _dbConnection.Open();

                using var tran = _dbConnection.BeginTransaction();

                try
                {
                    result = _dbConnection.Query<T>(sp, parms, transaction: tran).FirstOrDefault();
                    tran.Commit();
                }
                catch (Exception ex)
                {
                    tran.Rollback();
                    throw ex;
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                if (_dbConnection.State == ConnectionState.Open)
                    _dbConnection.Close();
            }

            return result;
        }

        public T Update<T>(string sp, object parms = null)
        {
            T result;

            try
            {
                if (_dbConnection.State == ConnectionState.Closed)
                    _dbConnection.Open();

                using var tran = _dbConnection.BeginTransaction();
                try
                {
                    result = _dbConnection.Query<T>(sp, parms, transaction: tran).FirstOrDefault();
                    tran.Commit();
                }
                catch (Exception ex)
                {
                    tran.Rollback();
                    throw ex;
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                if (_dbConnection.State == ConnectionState.Open)
                    _dbConnection.Close();
            }

            return result;
        }

        // Private
        private static object GetPropValue(object obj, string name)
        {
            foreach (String part in name.Split('.'))
            {
                if (obj == null) { return null; }

                Type type = obj.GetType();
                PropertyInfo info = type.GetProperty(part);
                if (info == null)
                {
                    return null;
                }

                obj = info.GetValue(obj, null);
            }
            return obj;
        }

        private static T GetPropValue<T>(object obj, string name)
        {
            Object retval = GetPropValue(obj, name);
            if (retval == null)
            {
                return default(T);
            }

            // throws InvalidCastException if types are incompatible
            return (T)retval;
        }
    }
}

