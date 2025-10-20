using CoreV2.Domain.Entities;

namespace CoreV2.Application.Features.Account.Extensions
{
    public static class AccountExtension
    {
        public static string Fullname(this User user)
        {
            return $"{user.Firstname ?? ""} {user.Lastname ?? ""}".Trim();
        }
    }
}

