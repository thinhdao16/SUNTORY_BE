# Last Read Message Management - WayJet

## Tổng quan

Hệ thống Last Read Message được thiết kế để quản lý tin nhắn cuối cùng mà user đã đọc trong từng RoomChat. Hệ thống sử dụng Redis để lưu trữ thông tin với thời gian expired 24 giờ.

## Cấu trúc dữ liệu Redis

### Last Read Message
```
Key: room_last_read:{chatCode}
Type: Hash
Field: {userId}
Value: {last_read_message_id}
TTL: 24 giờ
```

Ví dụ:
```
Key: room_last_read:room_123
Hash Fields:
  - 456: 789 (User 456 đã đọc tin nhắn ID 789)
  - 789: 790 (User 789 đã đọc tin nhắn ID 790)
```

## API Endpoints

### 1. Ping User Active Room (Updated)
**POST** `/api/v1/chat-user/active-room/ping`

Đánh dấu user đang active trong một room chat, reset unread count và cập nhật last read message.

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
    "message": "User active room pinged successfully, unread count reset to 0 and last read message updated"
}
```

**Chức năng:**
- Set user active in room
- Reset unread count to 0
- Lấy message ID mới nhất từ `chat:messages:{chatCode}`
- Lưu message ID mới nhất vào `room_last_read:{chatCode}` với field là userId

### 2. Get Last Read Message
**GET** `/api/v1/chat-user/active-room/last-read/{chatCode}`

Lấy thông tin tin nhắn cuối cùng mà user đã đọc trong room chat.

**Response:**
```json
{
    "result": "SUCCESS",
    "data": {
        "chatCode": "room_123",
        "userId": 456,
        "lastReadMessageId": 789,
        "lastReadTime": "2024-01-01T12:00:00Z"
    },
    "message": "Get last read message successfully"
}
```

## Service Methods

### IRedisRoomChatService

#### SetLastReadMessageAsync
```csharp
Task<bool> SetLastReadMessageAsync(string chatCode, ulong userId, ulong messageId, CancellationToken cancellationToken = default)
```
- Lưu last read message ID của user trong room chat
- Key: `room_last_read:{chatCode}`
- Field: `{userId}`
- Value: `{messageId}`

#### GetLastReadMessageAsync
```csharp
Task<ulong?> GetLastReadMessageAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
```
- Lấy last read message ID của user trong room chat
- Trả về null nếu user chưa có last read message

#### GetAllLastReadMessagesAsync
```csharp
Task<Dictionary<ulong, ulong>> GetAllLastReadMessagesAsync(string chatCode, CancellationToken cancellationToken = default)
```
- Lấy tất cả last read message IDs của một room chat
- Trả về Dictionary với key là userId, value là messageId

#### RemoveLastReadMessageAsync
```csharp
Task<bool> RemoveLastReadMessageAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
```
- Xóa last read message của user trong room chat

#### RemoveAllLastReadMessagesAsync
```csharp
Task<bool> RemoveAllLastReadMessagesAsync(string chatCode, CancellationToken cancellationToken = default)
```
- Xóa tất cả last read messages của room chat

#### GetLatestMessageIdAsync
```csharp
Task<ulong?> GetLatestMessageIdAsync(string chatCode, CancellationToken cancellationToken = default)
```
- Lấy message ID mới nhất của room chat từ `chat:messages:{chatCode}`
- Sử dụng sorted set với score là timestamp

## Luồng hoạt động

### 1. User ping active room
1. User gọi API `active-room/ping` với chatCode
2. Set user active in room
3. Reset unread count to 0
4. Lấy message ID mới nhất từ Redis key `chat:messages:{chatCode}`
5. Lưu message ID mới nhất vào Redis key `room_last_read:{chatCode}` với field là userId

### 2. Lấy thông tin last read
1. User gọi API `active-room/last-read/{chatCode}`
2. Lấy last read message ID từ Redis key `room_last_read:{chatCode}` với field là userId
3. Trả về thông tin last read message

## Lợi ích

1. **Tracking đọc tin nhắn**: Biết được user đã đọc đến tin nhắn nào
2. **Tính toán unread count**: Có thể tính toán số tin nhắn chưa đọc dựa trên last read message
3. **Performance**: Sử dụng Redis để truy xuất nhanh
4. **Scalability**: Hỗ trợ nhiều user trong cùng một room chat

## Error Handling

- Nếu không tìm thấy message mới nhất, không lưu last read message
- Nếu Redis operation thất bại, log error và tiếp tục xử lý
- TTL 24 giờ để tự động cleanup dữ liệu cũ

## Monitoring

- Log tất cả operations với level Information
- Log errors với stack trace đầy đủ
- Track performance của Redis operations 