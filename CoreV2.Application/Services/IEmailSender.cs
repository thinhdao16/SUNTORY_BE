using CoreV2.Domain.Models.MailTool;
using Hangfire;

namespace CoreV2.Application.Services
{
    public interface IEmailSender
    {
        [Queue("email_queue")]
        Task<bool> SendAsync(MailData mailData, CancellationToken ct = default);
    }
}

