using CoreV2.Domain.Constants;

namespace CoreV2.MVC.DTOs.Auth
{
    public record ForgetPasswordDTO(string Email, bool IsForce, AppEnums.ForgetPasswordType Type);
}

