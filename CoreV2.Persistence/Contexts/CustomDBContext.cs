using System;
using CoreV2.Domain.Models.Common;
using CoreV2.Persistence.CompileModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CoreV2.Persistence.Contexts
{
	public class CustomDBContext : DatabaseContext
    {
        private readonly ConnectionStrings _connectionStrings;

        public CustomDBContext()
        {

        }

        public CustomDBContext(IOptions<ConnectionStrings> connectionStrings,
            DbContextOptions<DatabaseContext> options) : base(options)
        {
            _connectionStrings = connectionStrings.Value;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder
                .UseModel(DatabaseContextModel.Instance)
                .UseMySql(_connectionStrings.WriteConnection, ServerVersion.Parse("8.0.36-mysql"));
        }
    }
}

