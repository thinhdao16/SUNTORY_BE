using System;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Filters.Country
{
	public class CountryQueryFilter : BaseFields
    {
        public ulong? Id { get; set; }
        public List<ulong>? Ids { get; set; }
    }
}

