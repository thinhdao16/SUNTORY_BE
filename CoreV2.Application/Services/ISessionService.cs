namespace CoreV2.Application.Services
{
    public interface ISessionService
    {
        Task<string> CreateNewSessionAsync(string chatCode, CancellationToken cancellationToken = default);
    }
} 