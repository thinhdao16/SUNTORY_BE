using Microsoft.AspNetCore.SignalR;
using CoreV2.Domain.Constants;

namespace CoreV2.MVC.Hubs
{
    public class MenuTranslationHub : Hub
    {
        private readonly ILogger<MenuTranslationHub> _logger;

        public MenuTranslationHub(ILogger<MenuTranslationHub> logger)
        {
            _logger = logger;
        }

        public override async Task OnConnectedAsync()
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;

            if (string.IsNullOrWhiteSpace(userIdClaim))
            {
                _logger.LogError("User ID claim is null or empty");
                return;
            }
            _logger.LogInformation($"User connected to MenuTranslationHub: ConnectionId: {Context.ConnectionId} - UserId: {userIdClaim}");

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            _logger.LogInformation($"User disconnected from MenuTranslationHub: ConnectionId: {Context.ConnectionId}");
            await base.OnDisconnectedAsync(exception);
        }

        public async Task JoinFoodImageGroup(string menuId)
        {
            var groupName = $"MenuTranslation_{menuId}_food_image";
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
            _logger.LogInformation($"User {Context.ConnectionId} joined group: {groupName}");
        }

        public async Task LeaveFoodImageGroup(string menuId)
        {
            var groupName = $"MenuTranslation_{menuId}_food_image";
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
            _logger.LogInformation($"User {Context.ConnectionId} left group: {groupName}");
        }
    }
}