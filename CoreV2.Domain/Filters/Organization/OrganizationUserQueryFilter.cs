using System;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Filters.Organization
{
	public class OrganizationUserQueryFilter : BaseFields
    {
		public ulong MemberId { get; set; }
        public List<ulong>? MemberIds { get; set; }
        public ulong FilterOrganizationId { get; set; }
    }
}

