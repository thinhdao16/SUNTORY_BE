using CoreV2.MVC.DTOs.Common;

namespace CoreV2.MVC.DTOs.Organization
{
    public class OrganizationPaginationDTO : BasePaginationDTO
    {
        public string? Statuses { get; set; }
        public string? SortBy { get; set; }
        public string? SortOrder { get; set; }
        public string? Keyword { get; set; }
    }
}

