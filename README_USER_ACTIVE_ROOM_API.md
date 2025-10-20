# User Active Room API - WayJet

## Tổng quan

Hệ thống User Active Room API được thiết kế để quản lý trạng thái active của user trong các RoomChat. Hệ thống sử dụng Redis để lưu trữ thông tin với thời gian expired 60 giây.

## Cấu trúc dữ liệu Redis

### 1. User Active Rooms
```
Key: user_active_rooms:{userId}
Type: Set
Value: Danh sách các chatCode mà user đang active
TTL: 60 giây
```

### 2. Room Active Users
```
Key: room_active_users:{chatCode}
Type: Set
Value: Danh sách các userId đang active trong room
TTL: 60 giây
```

## API Endpoints

### 1. Ping User Active Room
**POST** `/api/v1/chat-user/active-room/ping`

Đánh dấu user đang active trong một room chat và gia hạn thời gian expired.

**Request Body:**
```json
{
    "chatCode": "room_123"
}
```

**Response:**
```json
{
    "result": "SUCCESS",
    "data": null,
    "message": "User active room pinged successfully"
}
```

### 2. Set User Inactive in Room
**POST** `/api/v1/chat-user/active-room/inactive`

Đánh dấu user không còn active trong một room chat.

**Request Body:**
```json
{
    "chatCode": "room_123"
}
```

**Response:**
```json
{
    "result": "SUCCESS",
    "data": null,
    "message": "User set inactive in room successfully"
}
```

### 3. Get User Active Rooms
**GET** `/api/v1/chat-user/active-room/user-rooms`

Lấy danh sách các room chat mà user đang active.

**Response:**
```json
{
    "result": "SUCCESS",
    "data": {
        "userId": 123,
        "activeRooms": ["room_123", "room_456"],
        "lastActiveTime": "2024-01-01T12:00:00Z"
    },
    "message": "Get user active rooms successfully"
}
```

### 4. Get Room Active Users
**GET** `/api/v1/chat-user/active-room/room-users/{chatCode}`

Lấy thông tin về số lượng và danh sách user đang active trong một room chat.

**Response:**
```json
{
    "result": "SUCCESS",
    "data": {
        "chatCode": "room_123",
        "activeUserCount": 5,
        "activeUserIds": [123, 456, 789, 101, 112],
        "lastUpdatedTime": "2024-01-01T12:00:00Z"
    },
    "message": "Get room active users successfully"
}
```

### 5. Disconnect User from All Rooms
**POST** `/api/v1/chat-user/active-room/disconnect`

Xóa user khỏi tất cả các room chat (khi user disconnect hoặc logout).

**Response:**
```json
{
    "result": "SUCCESS",
    "data": null,
    "message": "User disconnected from all rooms successfully"
}
```

## Cách sử dụng

### 1. Client Ping để duy trì trạng thái active
```javascript
// Ping mỗi 30 giây để duy trì trạng thái active
setInterval(async () => {
    try {
        await fetch('/api/v1/chat-user/active-room/ping', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${token}`
            },
            body: JSON.stringify({
                chatCode: 'room_123'
            })
        });
    } catch (error) {
        console.error('Failed to ping active room:', error);
    }
}, 30000);
```

### 2. Khi user join room
```javascript
// Khi user join vào một room
await fetch('/api/v1/chat-user/active-room/ping', {
    method: 'POST',
    headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token}`
    },
    body: JSON.stringify({
        chatCode: roomCode
    })
});
```

### 3. Khi user leave room
```javascript
// Khi user rời khỏi một room
await fetch('/api/v1/chat-user/active-room/inactive', {
    method: 'POST',
    headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token}`
    },
    body: JSON.stringify({
        chatCode: roomCode
    })
});
```

### 4. Khi user disconnect
```javascript
// Khi user disconnect hoặc logout
await fetch('/api/v1/chat-user/active-room/disconnect', {
    method: 'POST',
    headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token}`
    }
});
```

### 5. Lấy thông tin active users trong room
```javascript
// Lấy số lượng user đang active trong room
const response = await fetch(`/api/v1/chat-user/active-room/room-users/${roomCode}`, {
    headers: {
        'Authorization': `Bearer ${token}`
    }
});
const data = await response.json();
console.log(`Room ${roomCode} has ${data.data.activeUserCount} active users`);
```

## Lưu ý quan trọng

1. **TTL 60 giây**: Dữ liệu sẽ tự động xóa sau 60 giây nếu không có ping mới
2. **Client ping**: Client nên ping mỗi 30-45 giây để duy trì trạng thái active
3. **Automatic cleanup**: Redis sẽ tự động xóa dữ liệu hết hạn
4. **Real-time updates**: Sử dụng SignalR để cập nhật real-time khi có thay đổi
5. **Error handling**: Luôn xử lý lỗi khi gọi API để tránh mất trạng thái active

## Tích hợp với SignalR

Để cập nhật real-time số lượng user active, có thể sử dụng SignalR Hub:

```csharp
// Trong ChatHub.cs
public async Task JoinRoom(string chatCode)
{
    await Groups.AddToGroupAsync(Context.ConnectionId, chatCode);
    
    // Cập nhật trạng thái active
    await _userActiveRoomService.SetUserActiveInRoomAsync(userId, chatCode);
    
    // Thông báo cho các user khác
    await Clients.Group(chatCode).SendAsync("UserJoined", userId, chatCode);
}

public async Task LeaveRoom(string chatCode)
{
    await Groups.RemoveFromGroupAsync(Context.ConnectionId, chatCode);
    
    // Cập nhật trạng thái inactive
    await _userActiveRoomService.SetUserInactiveInRoomAsync(userId, chatCode);
    
    // Thông báo cho các user khác
    await Clients.Group(chatCode).SendAsync("UserLeft", userId, chatCode);
}
``` 