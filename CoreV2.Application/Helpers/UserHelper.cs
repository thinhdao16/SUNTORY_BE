using CoreV2.Domain.Constants;
using System;
namespace CoreV2.Application.Helpers
{
	public static class UserHelper
	{
        public readonly static int CellAdmin = 50;
        public readonly static int CellOrganizationUser = 100;
        public readonly static int CellOwner = 10;

        public static bool IsOrganizationUser(this int role)
        {
            if (role <= CellOrganizationUser && role > CellAdmin)
            {
                return true;
            }

            return false;
        }

        public static bool IsAdmin(this int role)
        {
            if (role > 0 && role <= CellAdmin)
            {
                return true;
            }

            return false;
        }

        public static bool IsOwnerOrMember(this int role)
        {
            if (role == CellOrganizationUser || role == CellOwner)
            {
                return true;
            }

            return false;
        }
    }
}

