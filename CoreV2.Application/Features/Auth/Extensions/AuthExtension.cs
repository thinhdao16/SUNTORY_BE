using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Invitation;
using CoreV2.Domain.Models.MailTool;

namespace CoreV2.Application.Features.Auth.Extensions
{
    public static class AuthExtension
    {
        public static RefreshToken GenerateRefreshToken(this AuthenticationModel authentication,
            string token, string refreshToken, string IPAddress, DateTime dateNow)
        {
            return new RefreshToken
            {
                Value = refreshToken,
                Token = token,
                Expiration = DateTime.UtcNow.AddDays(7),
                IsUsed = 0,
                Ipaddress = IPAddress,
                UserId = authentication.Id,
                Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                CreateDate = dateNow,
                CreateUser = authentication.Id,
            };
        }

        public static MailData GenerateEmail(this RegisterEmailModel registerEmail)
        {
            return new MailData(to: new List<string> { registerEmail.ReceiverEmail },
                subject: $"[{registerEmail.BrandName}] Email Confirmation",
                body: EmailTempleteHelper.GetEmailTemplate(EmailTemplate.RegisterEmail, registerEmail),
                displayName: registerEmail.BrandName);
        }

        public static MailData GenerateEmail(this RegisterOTPEmailModel registerOTPEmail)
        {
            return new MailData(to: new List<string> { registerOTPEmail.ReceiverEmail },
                subject: $"[{registerOTPEmail.BrandName}] OTP Verification",
                body: EmailTempleteHelper.GetEmailTemplate(EmailTemplate.RegisterOTPEmail, registerOTPEmail),
                displayName: registerOTPEmail.BrandName);
        }

        public static MailData GenerateEmail(this ForgetPasswordEmailModel forgetPasswordEmail)
        {
            return new MailData(to: new List<string> { forgetPasswordEmail.ReceiverEmail },
                subject: $"[{forgetPasswordEmail.BrandName}] Reset Your Password",
                body: EmailTempleteHelper.GetEmailTemplate(EmailTemplate.ForgetPasswordEmail, forgetPasswordEmail),
                displayName: forgetPasswordEmail.BrandName);
        }

        public static MailData GenerateEmail(this ForgetPasswordOTPEmailModel forgetPasswordEmail)
        {
            return new MailData(to: new List<string> { forgetPasswordEmail.ReceiverEmail },
                subject: $"[{forgetPasswordEmail.BrandName}] Password Reset OTP",
                body: EmailTempleteHelper.GetEmailTemplate(EmailTemplate.ForgetPasswordOTPEmail, forgetPasswordEmail),
                displayName: forgetPasswordEmail.BrandName);
        }

        public static MailData GenerateEmail(this InvitationEmailModel invitationEmail)
        {
            return new MailData(to: new List<string> { invitationEmail.ReceiverEmail },
                subject: $"[{invitationEmail.OrganizationName}] Invitation to {invitationEmail.OrganizationName} with {invitationEmail.OrganizationUserRole} role",
                body: EmailTempleteHelper.GetEmailTemplate(EmailTemplate.InvitationEmail, invitationEmail),
                displayName: invitationEmail.OrganizationName);
        }
    }
}

