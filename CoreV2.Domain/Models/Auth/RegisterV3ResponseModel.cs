using CoreV2.Domain.Models.Account;

namespace CoreV2.Domain.Models.Auth
{
    public class RegisterV3ResponseModel
    {
        public AccountModel Account { get; set; } = null!;
        public string Token { get; set; } = null!;
        public string RefreshToken { get; set; } = null!;
    }
}