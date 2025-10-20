# Unread Count Notification Service - Hướng dẫn sử dụng

## Tổng quan

`UnreadCountNotificationService` là service mới được tạo để gửi SignalR notification khi unread count của room chat thay đổi. Service này giúp client nhận được thông báo real-time về sự thay đổi unread count mà không cần phải polling.

## Các tính năng

### 1. Notification khi unread count thay đổi
- **UnreadCountChanged**: Khi unread count của một user thay đổi
- **UnreadCountsChanged**: Khi unread counts của nhiều user thay đổi
- **UnreadCountReset**: Khi unread count được reset về 0 (user đã đọc tin nhắn)
- **UnreadCountIncremented**: Khi unread count được tăng lên (có tin nhắn mới)

### 2. SignalR Events
Tất cả notifications được gửi qua SignalR group `ChatRoom_{chatCode}` với các event sau:

#### UnreadCountChanged
```javascript
// Client nhận được event này
connection.on("UnreadCountChanged", (data) => {
    console.log(`User ${data.UserId} unread count changed to ${data.UnreadCount} in room ${data.ChatCode}`);
    // Cập nhật UI hiển thị unread count
});
```

#### UnreadCountsChanged
```javascript
// Client nhận được event này khi nhiều user thay đổi
connection.on("UnreadCountsChanged", (data) => {
    console.log(`Multiple users unread counts changed in room ${data.ChatCode}`);
    data.UserUnreadCounts.forEach((unreadCount, userId) => {
        console.log(`User ${userId}: ${unreadCount} unread messages`);
    });
});
```

#### UnreadCountReset
```javascript
// Client nhận được event này khi user đã đọc tin nhắn
connection.on("UnreadCountReset", (data) => {
    console.log(`User ${data.UserId} unread count reset to 0 in room ${data.ChatCode}`);
    // Cập nhật UI hiển thị unread count = 0
});
```

#### UnreadCountIncremented
```javascript
// Client nhận được event này khi có tin nhắn mới
connection.on("UnreadCountIncremented", (data) => {
    console.log(`User ${data.UserId} unread count incremented to ${data.UnreadCount} in room ${data.ChatCode}`);
    // Cập nhật UI hiển thị unread count mới
});
```

## Cách sử dụng

### 1. Inject service
```csharp
public class YourService
{
    private readonly IUnreadCountNotificationService _unreadCountNotificationService;

    public YourService(IUnreadCountNotificationService unreadCountNotificationService)
    {
        _unreadCountNotificationService = unreadCountNotificationService;
    }
}
```

### 2. Gửi notification khi unread count thay đổi
```csharp
// Khi có tin nhắn mới, tăng unread count
var newUnreadCount = currentUnreadCount + 1;
await _redisRoomChatService.UpdateUnreadCountForUserAsync(chatCode, userId, newUnreadCount, cancellationToken);

// Gửi notification
await _unreadCountNotificationService.NotifyUnreadCountIncrementedAsync(chatCode, userId, newUnreadCount, cancellationToken);
```

### 3. Gửi notification khi user đọc tin nhắn
```csharp
// Reset unread count về 0
await _redisRoomChatService.UpdateUnreadCountForUserAsync(chatCode, userId, 0, cancellationToken);

// Gửi notification
await _unreadCountNotificationService.NotifyUnreadCountResetAsync(chatCode, userId, cancellationToken);
```

### 4. Gửi notification cho nhiều user
```csharp
// Cập nhật unread counts cho nhiều user
var userUnreadCounts = new Dictionary<ulong, int>
{
    { userId1, 1 },
    { userId2, 2 },
    { userId3, 0 }
};

await _redisRoomChatService.UpdateUnreadCountsForUsersAsync(chatCode, userUnreadCounts, cancellationToken);

// Gửi notification
await _unreadCountNotificationService.NotifyUnreadCountsChangedAsync(chatCode, userUnreadCounts, cancellationToken);
```

## Tích hợp với RedisRoomChatService

`RedisRoomChatService` đã được cập nhật với các method mới:

### 1. UpdateUnreadCountForUserWithNotificationAsync
```csharp
// Cập nhật unread count và gửi notification trong một lần gọi
await _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(chatCode, userId, newUnreadCount, cancellationToken);
```

### 2. UpdateUnreadCountsForUsersWithNotificationAsync
```csharp
// Cập nhật unread counts cho nhiều user và gửi notification
await _redisRoomChatService.UpdateUnreadCountsForUsersWithNotificationAsync(chatCode, userUnreadCounts, cancellationToken);
```

## Ví dụ thực tế

### Trong SendMessageToChatRoomCommand
```csharp
// Khi gửi tin nhắn mới
foreach (var participant in participants)
{
    if (participant.UserId != message.UserId)
    {
        var currentUnreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(
            request.ChatCode, participant.UserId.Value, cancellationToken);
        
        var newUnreadCount = currentUnreadCount + 1;
        
        // Sử dụng method mới với notification
        await _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(
            request.ChatCode, participant.UserId.Value, newUnreadCount, cancellationToken);
    }
}
```

### Trong PingActiveRoom (khi user đọc tin nhắn)
```csharp
// Reset unread count về 0
await _redisRoomChatService.UpdateUnreadCountForUserAsync(chatCode, userId, 0, cancellationToken);

// Gửi notification
await _unreadCountNotificationService.NotifyUnreadCountResetAsync(chatCode, userId, cancellationToken);
```

## Lợi ích

1. **Real-time Updates**: Client nhận được thông báo ngay lập tức khi unread count thay đổi
2. **Giảm Polling**: Không cần phải liên tục gọi API để kiểm tra unread count
3. **Tối ưu Performance**: Chỉ gửi notification khi có thay đổi thực sự
4. **Dễ dàng tích hợp**: Có thể sử dụng song song với các method hiện tại
5. **Flexible**: Có thể gửi notification cho một user hoặc nhiều user

## Lưu ý

- Tất cả notifications được gửi qua SignalR group `ChatRoom_{chatCode}`
- Client cần join vào group này để nhận notifications
- Service tự động xử lý lỗi và logging
- Có thể sử dụng song song với các method hiện tại của `RedisRoomChatService` 