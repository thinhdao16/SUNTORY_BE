using static CoreV2.Domain.Constants.AppEnums;

namespace CoreV2.Domain.Constants
{
    public class Constants
    {
        public static readonly string ClaimUId = "uid";
        public static readonly string ClaimOrganization = "uOrganization";
        public static readonly string ClaimOrganizationUserRole = "uOrganizationRole";
        public static readonly string ClaimUType = "utype";

        public static readonly int HashIteration = 3;

        public static readonly string AvatarStorage = "/ht/data/image/avatar/";
        public static readonly string OrganizationStorage = "/ht/data/image/organization/";
        public static readonly string HealthDocumentsStorage = "/ht/data/image/health-document/";
        public static readonly string FileChatStorage = "/ht/data/chat/file/";
        public static readonly string S3Prefix = "Develop_WayJet";

        public static readonly Dictionary<OrganizationUserRole, string> OrganizationUserRoleKey = new Dictionary<OrganizationUserRole, string>
        {
            { OrganizationUserRole.Master, "Owner" },
            { OrganizationUserRole.Controller, "Controller" },
            { OrganizationUserRole.Member, "Member" },
        };

        public static readonly List<string> DefaultCategoryImages = new List<string>
        {
            "Bonds",
            "Cryptocurrency",
            "Economy",
            "ETFs",
            "Forex",
            "Fund",
            "FuturesandOptions",
            "PersonalFinance",
            "PreciousMetals",
            "PrivateEquity",
            "Stock",
            "TechnologyInvestment",
        };
    }
}

