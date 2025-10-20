# Hệ thống Quản lý Unread Count theo Room Chat

## Tổng quan

Hệ thống đã được cập nhật để quản lý unread count theo room chat thay vì theo user. Điều này giúp tối ưu hóa hiệu suất và dễ dàng quản lý hơn.

## Cấu trúc dữ liệu mới

### Redis Storage Format
```
unread:{chatCode} -> Hash
├── userId1 -> unreadCount1
├── userId2 -> unreadCount2
└── userIdN -> unreadCountN
```

Ví dụ:
```
unread:8888 -> Hash
├── 1002 -> 1
├── 1003 -> 1
└── 1004 -> 0
```

## API Methods mới

### IRedisRoomChatService

#### 1. UpdateUnreadCountForUserAsync
```csharp
Task<bool> UpdateUnreadCountForUserAsync(string chatCode, ulong userId, int unreadCount, CancellationToken cancellationToken = default)
```
- **Mục đích**: Cập nhật số tin nhắn chưa đọc của user trong room chat
- **Tham số**:
  - `chatCode`: Mã room chat
  - `userId`: ID của user
  - `unreadCount`: Số tin nhắn chưa đọc
- **Trả về**: `true` nếu thành công, `false` nếu thất bại

#### 2. GetUnreadCountForUserAsync
```csharp
Task<int> GetUnreadCountForUserAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
```
- **Mục đích**: Lấy số tin nhắn chưa đọc của user trong room chat
- **Tham số**:
  - `chatCode`: Mã room chat
  - `userId`: ID của user
- **Trả về**: Số tin nhắn chưa đọc

#### 3. GetAllUnreadCountsForRoomAsync
```csharp
Task<Dictionary<ulong, int>> GetAllUnreadCountsForRoomAsync(string chatCode, CancellationToken cancellationToken = default)
```
- **Mục đích**: Lấy tất cả unread count của một room chat
- **Tham số**:
  - `chatCode`: Mã room chat
- **Trả về**: Dictionary với key là userId, value là unreadCount

#### 4. RemoveUnreadCountForUserAsync
```csharp
Task<bool> RemoveUnreadCountForUserAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
```
- **Mục đích**: Xóa unread count của user trong room chat
- **Tham số**:
  - `chatCode`: Mã room chat
  - `userId`: ID của user
- **Trả về**: `true` nếu thành công, `false` nếu thất bại

#### 5. RemoveAllUnreadCountsForRoomAsync
```csharp
Task<bool> RemoveAllUnreadCountsForRoomAsync(string chatCode, CancellationToken cancellationToken = default)
```
- **Mục đích**: Xóa tất cả unread count của room chat
- **Tham số**:
  - `chatCode`: Mã room chat
- **Trả về**: `true` nếu thành công, `false` nếu thất bại

## IUnreadCountSyncService

### 1. SyncUnreadCountsFromRedisToDatabaseAsync
```csharp
Task<bool> SyncUnreadCountsFromRedisToDatabaseAsync(CancellationToken cancellationToken = default)
```
- **Mục đích**: Sync tất cả unread count từ Redis về Database
- **Trả về**: `true` nếu thành công, `false` nếu thất bại

### 2. SyncUnreadCountsForRoomAsync
```csharp
Task<bool> SyncUnreadCountsForRoomAsync(string chatCode, CancellationToken cancellationToken = default)
```
- **Mục đích**: Sync unread count của một room chat cụ thể
- **Tham số**:
  - `chatCode`: Mã room chat
- **Trả về**: `true` nếu thành công, `false` nếu thất bại

### 3. SyncUnreadCountForUserInRoomAsync
```csharp
Task<bool> SyncUnreadCountForUserInRoomAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
```
- **Mục đích**: Sync unread count của một user cụ thể trong room
- **Tham số**:
  - `chatCode`: Mã room chat
  - `userId`: ID của user
- **Trả về**: `true` nếu thành công, `false` nếu thất bại

## Job định kỳ

### UnreadCountSyncJob
- **Tần suất**: Mỗi 5 phút
- **Mục đích**: Tự động sync unread count từ Redis về Database
- **Cấu hình**: 
  - BackgroundService chạy liên tục
  - Hangfire RecurringJob với cron expression `*/5 * * * *`

## Cách sử dụng

### 1. Cập nhật unread count khi có tin nhắn mới
```csharp
// Tăng unread count cho tất cả user trong room (trừ người gửi)
foreach (var participant in participants)
{
    if (participant.UserId != message.UserId)
    {
        var currentUnreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(chatCode, participant.UserId ?? 0, cancellationToken);
        await _redisRoomChatService.UpdateUnreadCountForUserAsync(chatCode, participant.UserId ?? 0, currentUnreadCount + 1, cancellationToken);
    }
}
```

### 2. Reset unread count khi user đọc tin nhắn
```csharp
// Reset unread count về 0
await _redisRoomChatService.UpdateUnreadCountForUserAsync(chatCode, userId, 0, cancellationToken);
```

### 3. Lấy unread count cho user
```csharp
var unreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(chatCode, userId, cancellationToken);
```

### 4. Sync unread count về database
```csharp
// Sync tất cả
await _unreadCountSyncService.SyncUnreadCountsFromRedisToDatabaseAsync(cancellationToken);

// Sync một room cụ thể
await _unreadCountSyncService.SyncUnreadCountsForRoomAsync(chatCode, cancellationToken);

// Sync một user cụ thể
await _unreadCountSyncService.SyncUnreadCountForUserInRoomAsync(chatCode, userId, cancellationToken);
```

## Migration từ hệ thống cũ

### Các method đã thay đổi:
- `UpdateUnreadCountAsync(userId, chatCode, count)` → `UpdateUnreadCountForUserAsync(chatCode, userId, count)`
- `GetUnreadCountAsync(userId, chatCode)` → `GetUnreadCountForUserAsync(chatCode, userId)`

### Lợi ích của hệ thống mới:
1. **Hiệu suất tốt hơn**: Lưu trữ theo room thay vì theo user
2. **Dễ quản lý**: Tất cả unread count của một room được lưu trong một hash
3. **Tiết kiệm bộ nhớ**: Giảm số lượng key trong Redis
4. **Dễ sync**: Có thể sync toàn bộ room một lần

## Monitoring và Logging

### Log messages:
- `[JOB UNREAD COUNT SYNC]`: Log từ job sync định kỳ
- `Updated unread count for user {userId} in room {chatCode} to {unreadCount}`
- `Synced unread count for user {userId} in room {chatCode}: {oldCount} -> {newCount}`

### Dashboard:
- Hangfire Dashboard: `/backgroundjobs`
- Có thể theo dõi job `unread-count-sync` trong Hangfire

## Troubleshooting

### 1. Unread count không được cập nhật
- Kiểm tra Redis connection
- Kiểm tra log để xem có lỗi gì không
- Verify key format: `unread:{chatCode}`

### 2. Sync job không chạy
- Kiểm tra Hangfire configuration
- Kiểm tra database connection
- Verify service registration trong DI

### 3. Performance issues
- Monitor Redis memory usage
- Kiểm tra TTL của keys (24 giờ)
- Consider batch operations cho nhiều user 