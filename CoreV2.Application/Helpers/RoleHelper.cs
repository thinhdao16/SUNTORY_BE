using System;
using CoreV2.Domain.Constants;

namespace CoreV2.Application.Helpers
{
    public static class RoleHelper
    {
        public static bool IsOrganizationMember(this int role)
        {
            if (role > Convert.ToInt32(AppEnums.OrganizationUserRole.Controller))
            {
                return true;
            }

            return false;
        }

    }
}

