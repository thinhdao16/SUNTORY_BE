using System;
namespace CoreV2.Domain.Models.Common
{
	public class BaseSelectionModel
	{
        public ulong Id { get; set; }
        public required string Code { get; set; }
    }
}

