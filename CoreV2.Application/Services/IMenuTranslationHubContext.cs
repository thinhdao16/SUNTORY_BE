namespace CoreV2.Application.Services
{
    public interface IMenuTranslationHubContext
    {
        Task SendToGroupAsync(string groupName, string method, object data, CancellationToken cancellationToken = default);
    }
}