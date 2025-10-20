# Ví dụ sử dụng UnreadCountNotificationService

## 1. Trong SendMessageToChatRoomCommand

Thay vì sử dụng method cũ, bạn có thể sử dụng method mới với notification:

### Cách cũ (không có notification):
```csharp
// Cập nhật unread count riêng lẻ vào Redis
var updateUnreadTask = _redisRoomChatService.UpdateUnreadCountForUserAsync(
    request.ChatCode, member.UserId.Value, newUnreadCount, cancellationToken);
updateUnreadCountTasks.Add(updateUnreadTask);
```

### Cách mới (có notification):
```csharp
// Cập nhật unread count và gửi notification trong một lần gọi
var updateUnreadTask = _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(
    request.ChatCode, member.UserId.Value, newUnreadCount, cancellationToken);
updateUnreadCountTasks.Add(updateUnreadTask);
```

## 2. Trong ActiveRoomSignalRService (PingActiveRoom)

Khi user đọc tin nhắn, bạn có thể gửi notification:

```csharp
public async Task<bool> PingUserActiveRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default)
{
    try
    {
        // ... existing code ...
        
        // Reset unread count về 0
        await _redisRoomChatService.UpdateUnreadCountForUserAsync(chatCode, userId, 0, cancellationToken);
        
        // Gửi notification về unread count reset
        await _unreadCountNotificationService.NotifyUnreadCountResetAsync(chatCode, userId, cancellationToken);
        
        // ... existing code ...
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, $"Error pinging user {userId} active room {chatCode}");
        return false;
    }
}
```

## 3. Trong ChatMessageBatchProcessor

Khi xử lý batch messages, bạn có thể gửi notification cho nhiều user:

```csharp
public async Task ProcessUnreadCountsAsync(string chatCode, List<ulong> userIds, CancellationToken cancellationToken = default)
{
    try
    {
        var userUnreadCounts = new Dictionary<ulong, int>();
        
        foreach (var userId in userIds)
        {
            var currentUnreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(chatCode, userId, cancellationToken);
            var newUnreadCount = currentUnreadCount + 1;
            
            userUnreadCounts[userId] = newUnreadCount;
        }
        
        // Cập nhật tất cả unread counts và gửi notification
        await _redisRoomChatService.UpdateUnreadCountsForUsersWithNotificationAsync(chatCode, userUnreadCounts, cancellationToken);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, $"Error processing unread counts for room {chatCode}");
    }
}
```

## 4. Trong Custom Service

Bạn có thể tạo service riêng để quản lý unread count notifications:

```csharp
public class ChatUnreadCountService
{
    private readonly IRedisRoomChatService _redisRoomChatService;
    private readonly IUnreadCountNotificationService _unreadCountNotificationService;
    private readonly ILogger<ChatUnreadCountService> _logger;

    public ChatUnreadCountService(
        IRedisRoomChatService redisRoomChatService,
        IUnreadCountNotificationService unreadCountNotificationService,
        ILogger<ChatUnreadCountService> logger)
    {
        _redisRoomChatService = redisRoomChatService;
        _unreadCountNotificationService = unreadCountNotificationService;
        _logger = logger;
    }

    public async Task IncrementUnreadCountAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var currentUnreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(chatCode, userId, cancellationToken);
            var newUnreadCount = currentUnreadCount + 1;
            
            // Cập nhật unread count và gửi notification
            await _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(chatCode, userId, newUnreadCount, cancellationToken);
            
            _logger.LogInformation($"Incremented unread count for user {userId} in room {chatCode} to {newUnreadCount}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error incrementing unread count for user {userId} in room {chatCode}");
        }
    }

    public async Task ResetUnreadCountAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
    {
        try
        {
            // Reset unread count về 0
            await _redisRoomChatService.UpdateUnreadCountForUserAsync(chatCode, userId, 0, cancellationToken);
            
            // Gửi notification
            await _unreadCountNotificationService.NotifyUnreadCountResetAsync(chatCode, userId, cancellationToken);
            
            _logger.LogInformation($"Reset unread count for user {userId} in room {chatCode}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error resetting unread count for user {userId} in room {chatCode}");
        }
    }

    public async Task UpdateMultipleUnreadCountsAsync(string chatCode, Dictionary<ulong, int> userUnreadCounts, CancellationToken cancellationToken = default)
    {
        try
        {
            // Cập nhật tất cả unread counts và gửi notification
            await _redisRoomChatService.UpdateUnreadCountsForUsersWithNotificationAsync(chatCode, userUnreadCounts, cancellationToken);
            
            _logger.LogInformation($"Updated unread counts for {userUnreadCounts.Count} users in room {chatCode}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error updating multiple unread counts for room {chatCode}");
        }
    }
}
```

## 5. Client-side JavaScript

### Kết nối SignalR
```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/chatHub")
    .withAutomaticReconnect()
    .build();

// Join vào chat room
await connection.invoke("JoinChatRoom", "CHAT_CODE_123");

// Lắng nghe unread count changes
connection.on("UnreadCountChanged", (data) => {
    console.log(`User ${data.UserId} unread count: ${data.UnreadCount}`);
    updateUnreadCountUI(data.UserId, data.UnreadCount);
});

connection.on("UnreadCountsChanged", (data) => {
    console.log("Multiple users unread counts changed");
    data.UserUnreadCounts.forEach((unreadCount, userId) => {
        updateUnreadCountUI(userId, unreadCount);
    });
});

connection.on("UnreadCountReset", (data) => {
    console.log(`User ${data.UserId} unread count reset to 0`);
    updateUnreadCountUI(data.UserId, 0);
});

connection.on("UnreadCountIncremented", (data) => {
    console.log(`User ${data.UserId} unread count incremented to ${data.UnreadCount}`);
    updateUnreadCountUI(data.UserId, data.UnreadCount);
    showNotification(`Bạn có ${data.UnreadCount} tin nhắn chưa đọc`);
});

// Hàm cập nhật UI
function updateUnreadCountUI(userId, unreadCount) {
    const unreadElement = document.querySelector(`[data-user-id="${userId}"] .unread-count`);
    if (unreadElement) {
        unreadElement.textContent = unreadCount;
        unreadElement.style.display = unreadCount > 0 ? 'block' : 'none';
    }
}

// Hàm hiển thị notification
function showNotification(message) {
    if ('Notification' in window && Notification.permission === 'granted') {
        new Notification('Tin nhắn mới', { body: message });
    }
}
```

## 6. Lợi ích của cách tiếp cận mới

1. **Real-time Updates**: Client nhận được thông báo ngay lập tức
2. **Giảm API Calls**: Không cần polling để kiểm tra unread count
3. **Better UX**: User thấy unread count thay đổi ngay lập tức
4. **Scalable**: Có thể xử lý nhiều user cùng lúc
5. **Flexible**: Có thể gửi notification cho một user hoặc nhiều user
6. **Consistent**: Tất cả notifications đều qua cùng một channel SignalR 