# Active Room SignalR - Hướng dẫn sử dụng

## Tổng quan
Hệ thống Active Room SignalR đã được triển khai để quản lý trạng thái active của user trong các room chat thông qua SignalR thay vì API calls. Hệ thống bao gồm:

- **ActiveRoomSignalRService**: Service quản lý active room thông qua SignalR
- **ChatHub Methods**: Các phương thức SignalR để ping và set inactive
- **Real-time Notifications**: Thông báo real-time về trạng thái active room

## Các Service đã tạo

### IActiveRoomSignalRService
Interface định nghĩa các phương thức quản lý active room:

```csharp
public interface IActiveRoomSignalRService
{
    Task<bool> PingUserActiveRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default);
    Task<bool> SetUserInactiveInRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default);
    Task NotifyActiveRoomStatusAsync(string chatCode, ulong userId, bool isActive, CancellationToken cancellationToken = default);
    Task NotifyUserCountChangedAsync(string chatCode, int activeUserCount, CancellationToken cancellationToken = default);
    Task NotifyUserListChangedAsync(string chatCode, List<ulong> activeUserIds, CancellationToken cancellationToken = default);
}
```

### ActiveRoomSignalRService
Implementation của service quản lý active room:

- **PingUserActiveRoomAsync**: Ping user active room, reset unread count về 0, cập nhật last read message và gửi thông báo real-time
- **SetUserInactiveInRoomAsync**: Set user inactive và gửi thông báo real-time
- **NotifyActiveRoomStatusAsync**: Gửi thông báo trạng thái active room
- **NotifyUserCountChangedAsync**: Gửi thông báo số lượng user thay đổi
- **NotifyUserListChangedAsync**: Gửi thông báo danh sách user thay đổi

## SignalR Hub Methods

### PingActiveRoom
```javascript
// Gọi từ client
await connection.invoke("PingActiveRoom", "CHAT_CODE_123");

// Nhận response
connection.on("ActiveRoomPinged", (result) => {
    console.log("Ping result:", result);
    // result = { 
    //   ChatCode: "CHAT_CODE_123", 
    //   Success: true, 
    //   Message: "User active room pinged successfully, unread count reset to 0 and last read message updated", 
    //   Timestamp: "..." 
    // }
});
```

### SetInactiveInRoom
```javascript
// Gọi từ client
await connection.invoke("SetInactiveInRoom", "CHAT_CODE_123");

// Nhận response
connection.on("InactiveRoomSet", (result) => {
    console.log("Set inactive result:", result);
    // result = { ChatCode: "CHAT_CODE_123", Success: true, Message: "...", Timestamp: "..." }
});
```

## Real-time Notifications

### ActiveRoomStatusChanged
```javascript
connection.on("ActiveRoomStatusChanged", (data) => {
    console.log("Active room status changed:", data);
    // data = { ChatCode: "CHAT_CODE_123", UserId: 123, IsActive: true, Timestamp: "..." }
});
```

### UserCountChanged
```javascript
connection.on("UserCountChanged", (data) => {
    console.log("User count changed:", data);
    // data = { ChatCode: "CHAT_CODE_123", ActiveUserCount: 5, Timestamp: "..." }
});
```

### UserListChanged
```javascript
connection.on("UserListChanged", (data) => {
    console.log("User list changed:", data);
    // data = { ChatCode: "CHAT_CODE_123", ActiveUserIds: [1, 2, 3], Timestamp: "..." }
});
```

## Frontend Implementation

### Kết nối SignalR
```javascript
import * as signalR from "@microsoft/signalr";

const connection = new signalR.HubConnectionBuilder()
    .withUrl("/chatHub", {
        accessTokenFactory: () => localStorage.getItem("token")
    })
    .build();

await connection.start();
await connection.invoke("JoinChatUserRoom", "CHAT_CODE_123");

// Đăng ký các event listeners
connection.on("ActiveRoomStatusChanged", handleActiveRoomStatusChanged);
connection.on("UserCountChanged", handleUserCountChanged);
connection.on("UserListChanged", handleUserListChanged);
connection.on("ActiveRoomPinged", handleActiveRoomPinged);
connection.on("InactiveRoomSet", handleInactiveRoomSet);
```

### Ping Active Room
```javascript
const pingActiveRoom = async (chatCode) => {
    try {
        await connection.invoke("PingActiveRoom", chatCode);
    } catch (error) {
        console.error("Error pinging active room:", error);
    }
};

// Sử dụng
await pingActiveRoom("CHAT_CODE_123");
```

### Set Inactive Room
```javascript
const setInactiveInRoom = async (chatCode) => {
    try {
        await connection.invoke("SetInactiveInRoom", chatCode);
    } catch (error) {
        console.error("Error setting inactive in room:", error);
    }
};

// Sử dụng
await setInactiveInRoom("CHAT_CODE_123");
```

### Event Handlers
```javascript
const handleActiveRoomStatusChanged = (data) => {
    console.log(`User ${data.UserId} is now ${data.IsActive ? 'active' : 'inactive'} in room ${data.ChatCode}`);
    // Cập nhật UI
};

const handleUserCountChanged = (data) => {
    console.log(`Room ${data.ChatCode} now has ${data.ActiveUserCount} active users`);
    // Cập nhật UI
};

const handleUserListChanged = (data) => {
    console.log(`Room ${data.ChatCode} active users:`, data.ActiveUserIds);
    // Cập nhật UI
};

const handleActiveRoomPinged = (result) => {
    if (result.Success) {
        console.log("Active room pinged successfully:", result.Message);
    } else {
        console.error("Failed to ping active room:", result.Message);
    }
};

const handleInactiveRoomSet = (result) => {
    if (result.Success) {
        console.log("User set inactive successfully:", result.Message);
    } else {
        console.error("Failed to set user inactive:", result.Message);
    }
};
```

## Lợi ích của việc sử dụng SignalR

1. **Real-time Updates**: Thông báo real-time về trạng thái active room
2. **Reduced API Calls**: Giảm số lượng API calls cần thiết
3. **Better Performance**: Cải thiện hiệu suất với real-time communication
4. **Automatic Notifications**: Tự động thông báo cho tất cả user trong room
5. **Consistent State**: Đảm bảo trạng thái nhất quán giữa các client
6. **Complete Logic**: Bao gồm đầy đủ logic như API (reset unread count, update last read message)

## Migration từ API sang SignalR

### Trước đây (API):
```javascript
// Gọi API để ping active room
const response = await fetch('/api/v1/chat-user/active-room/ping', {
    method: 'POST',
    headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token}`
    },
    body: JSON.stringify({ chatCode: 'CHAT_CODE_123' })
});
```

### Bây giờ (SignalR):
```javascript
// Gọi SignalR để ping active room
await connection.invoke("PingActiveRoom", "CHAT_CODE_123");
```

## Cấu hình

Service đã được đăng ký trong:
- `CoreV2.Infrastructure/DependencyInjection.cs`: `IActiveRoomSignalRService`
- `CoreV2.MVC/Program.cs`: `ISignalRHubContext`

```csharp
// Infrastructure
services.AddScoped<IActiveRoomSignalRService, ActiveRoomSignalRService>();

// MVC
services.AddScoped<ISignalRHubContext, SignalRHubContextWrapper>();
```

## Lưu ý

1. Đảm bảo user đã join vào room trước khi ping: `await connection.invoke("JoinChatUserRoom", chatCode)`
2. Xử lý lỗi khi kết nối SignalR bị mất
3. Implement retry logic cho các operation quan trọng
4. Log các event để debug và monitor 