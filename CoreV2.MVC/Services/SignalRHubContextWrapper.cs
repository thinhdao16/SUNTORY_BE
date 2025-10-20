using CoreV2.Application.Services;
using Microsoft.AspNetCore.SignalR;
using CoreV2.MVC.Hubs;

namespace CoreV2.MVC.Services
{
    public class SignalRHubContextWrapper : ISignalRHubContext
    {
        private readonly IHubContext<ChatHub> _hubContext;

        public SignalRHubContextWrapper(IHubContext<ChatHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task SendToGroupAsync(string groupName, string method, object data, CancellationToken cancellationToken = default)
        {
            await _hubContext.Clients.Group(groupName).SendAsync(method, data, cancellationToken);
        }
    }
} 