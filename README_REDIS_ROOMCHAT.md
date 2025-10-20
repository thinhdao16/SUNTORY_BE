# Redis RoomChat Integration - WayJet

## Tổng quan

Hệ thống Redis RoomChat được tích hợp vào dự án WayJet để quản lý thông tin room chat một cách hiệu quả. Redis được sử dụng để:

- **Cache thông tin room chat**: Tăng tốc độ truy xuất danh sách room chat
- **Quản lý tin nhắn cuối cùng**: Lưu trữ thông tin tin nhắn mới nhất
- **Theo dõi tin nhắn chưa đọc**: Quản lý số lượng tin nhắn chưa đọc cho từng user
- **Đồng bộ dữ liệu**: Đảm bảo tính nhất quán giữa database và cache

## Cấu trúc dữ liệu Redis

### 1. Room Chat Information
```
Key: chat:room:{chatCode}
Type: String
Value: JSON ChatHistoryModel object
TTL: 24 giờ
```

### 2. User Room Chats List
```
Key: chat:user:{userId}:rooms
Type: String
Value: JSON List<ChatHistoryModel> object
TTL: 24 giờ
```

### 3. Unread Message Count
```
Key: chat:unread:{userId}:{chatCode}
Type: String
Value: unread count (integer)
TTL: 24 giờ
```

## API Redis RoomChat Service

### Lưu thông tin room chat
```csharp
await _redisRoomChatService.SaveRoomChatAsync(chatCode, roomChat);
```

### Lấy thông tin room chat
```csharp
var roomChat = await _redisRoomChatService.GetRoomChatAsync(chatCode);
```

### Cập nhật thông tin room chat
```csharp
await _redisRoomChatService.UpdateRoomChatAsync(chatCode, roomChat);
```

### Lưu danh sách room chat của user
```csharp
await _redisRoomChatService.SaveUserRoomChatsAsync(userId, roomChats);
```

### Lấy danh sách room chat của user
```csharp
var roomChats = await _redisRoomChatService.GetUserRoomChatsAsync(userId);
```

### Thêm room chat vào danh sách user
```csharp
// Thêm room chat với fallback từ database
await _redisRoomChatService.AddRoomChatToUserWithDatabaseFallbackAsync(userId, roomChat);

// Hoặc thêm room chat thông thường
await _redisRoomChatService.AddRoomChatToUserAsync(userId, roomChat);
```

### Cập nhật tin nhắn cuối cùng
```csharp
await _redisRoomChatService.UpdateLastMessageAsync(chatCode, lastMessage);
```

### Quản lý tin nhắn chưa đọc
```csharp
// Cập nhật số tin nhắn chưa đọc
await _redisRoomChatService.UpdateUnreadCountAsync(userId, chatCode, unreadCount);

// Lấy số tin nhắn chưa đọc
var unreadCount = await _redisRoomChatService.GetUnreadCountAsync(userId, chatCode);
```

## Tích hợp với CreateGroupChatCommand

Khi tạo group chat mới, hệ thống sẽ:

1. **Lưu thông tin room chat vào Redis**
2. **Thêm room chat vào danh sách của tất cả participants**
3. **Khởi tạo số tin nhắn chưa đọc = 0**

```csharp
// Trong CreateGroupChatCommand
var roomChatModel = new ChatHistoryModel
{
    Id = chatInfo.Id,
    Code = chatInfo.Code,
    Title = chatInfo.Title,
    Type = chatInfo.Type,
    Topic = chatInfo.Topic,
    Status = chatInfo.Status,
    CreateDate = chatInfo.CreateDate,
    UpdateDate = chatInfo.UpdateDate,
    UnreadCount = 0
};

// Lưu room chat vào Redis
await _redisRoomChatService.SaveRoomChatAsync(chatInfo.Code, roomChatModel, cancellationToken);

// Thêm room chat vào danh sách của tất cả participants
foreach (var userId in request.UserIds)
{
    await _redisRoomChatService.AddRoomChatToUserAsync(userId, roomChatModel, cancellationToken);
}
```

## Tích hợp với GetPaginationUserChatInfoQuery

Khi lấy danh sách room chat của user:

1. **Thử lấy từ Redis trước**
2. **Nếu có dữ liệu trong Redis**: Lọc, sắp xếp, phân trang và trả về
3. **Nếu không có dữ liệu**: Lấy từ database và lưu vào Redis
4. **Cập nhật số tin nhắn chưa đọc từ Redis**

```csharp
// Thử lấy từ Redis trước
var redisRoomChats = await _redisRoomChatService.GetUserRoomChatsAsync(query.UserId, cancellationToken);

if (redisRoomChats.Any())
{
    // Lọc theo keyword nếu có
    var filteredRoomChats = redisRoomChats;
    if (!string.IsNullOrEmpty(query.Keyword))
    {
        filteredRoomChats = redisRoomChats.Where(r => 
            r.Title.Contains(query.Keyword, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    // Sắp xếp theo thời gian cập nhật (mới nhất trước)
    var sortedRoomChats = filteredRoomChats
        .OrderByDescending(r => r.UpdateDate)
        .ThenByDescending(r => r.CreateDate)
        .ToList();

    // Phân trang
    var totalCount = sortedRoomChats.Count;
    var skip = (int)((query.PageNumber - 1) * query.PageSize);
    var pagedRoomChats = sortedRoomChats
        .Skip(skip)
        .Take((int)query.PageSize)
        .ToList();

    // Cập nhật số tin nhắn chưa đọc từ Redis
    foreach (var roomChat in pagedRoomChats)
    {
        var unreadCount = await _redisRoomChatService.GetUnreadCountAsync(query.UserId, roomChat.Code, cancellationToken);
        roomChat.UnreadCount = unreadCount;
    }

    return new Paged<List<ChatHistoryModel>>(
        pagedRoomChats, 
        query.PageNumber, 
        query.PageSize, 
        (ulong)totalCount);
}
```

## Database Fallback Mechanism

Hệ thống Redis RoomChat có cơ chế fallback từ database để đảm bảo tính nhất quán dữ liệu:

### Tách biệt Dependency
Để tránh circular dependency, `RedisRoomChatService` và `ChatSyncService` được tách biệt:

- **RedisRoomChatService**: Chỉ xử lý Redis operations
- **ChatSyncService**: Xử lý sync từ database
- **Command/Query Handlers**: Inject cả hai service và điều phối

### Khi Redis không có dữ liệu
Khi cần thêm room chat và Redis không có dữ liệu:

1. **Sync từ database trước**: Gọi `ChatSyncService.SyncUserRoomChatsFromDatabaseAsync()`
2. **Thêm room chat mới**: Sử dụng `RedisRoomChatService.AddRoomChatToUserAsync()`
3. **Xử lý lỗi gracefully**: Nếu sync thất bại, vẫn tiếp tục thêm room chat

### Sử dụng trong CreateGroupChatCommand
```csharp
// Thử sync từ database trước
try
{
    await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(userId, cancellationToken);
}
catch (Exception syncEx)
{
    _logger.LogWarning(syncEx, "Failed to sync from database, continuing...");
}

// Thêm room chat mới
await _redisRoomChatService.AddRoomChatToUserAsync(userId, roomChatModel, cancellationToken);
```

### Sử dụng trong GetPaginationUserChatInfoQuery
```csharp
// Thử sync từ database nếu Redis rỗng
if (!redisRoomChats.Any())
{
    try
    {
        await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(query.UserId, cancellationToken);
        redisRoomChats = await _redisRoomChatService.GetUserRoomChatsAsync(query.UserId, cancellationToken);
    }
    catch (Exception syncEx)
    {
        _logger.LogWarning(syncEx, "Failed to sync from database, falling back to database query");
    }
}
```

## ChatSyncService - Đồng bộ dữ liệu

ChatSyncService đảm bảo tính nhất quán giữa database và Redis:

### Khi có tin nhắn mới
```csharp
await _chatSyncService.SyncRoomChatOnNewMessageAsync(chatCode, message);
```

### Khi tin nhắn được cập nhật
```csharp
await _chatSyncService.SyncRoomChatOnMessageUpdateAsync(chatCode, message);
```

### Khi tin nhắn bị xóa
```csharp
await _chatSyncService.SyncRoomChatOnMessageDeleteAsync(chatCode, messageId);
```

### Khi user đọc tin nhắn
```csharp
await _chatSyncService.SyncRoomChatOnMessageReadAsync(userId, chatCode, messageId);
```

### Đồng bộ từ database sang Redis
```csharp
// Đồng bộ tất cả room chats
await _chatSyncService.SyncAllRoomChatsFromDatabaseAsync();

// Đồng bộ room chat cụ thể
await _chatSyncService.SyncRoomChatFromDatabaseAsync(chatCode);

// Đồng bộ danh sách room chat của user
await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(userId);
```

## Khởi động Redis

### Sử dụng script tự động
```bash
chmod +x start-redis.sh
./start-redis.sh
```

### Hoặc chạy thủ công
```bash
docker-compose -f docker-compose-redis.yaml up -d
```

## Monitoring và Maintenance

### Kiểm tra trạng thái Redis
```bash
# Kết nối Redis CLI
docker exec -it redis-waychat redis-cli -a 12345678

# Kiểm tra thông tin
INFO
MONITOR

# Xem các key liên quan đến room chat
KEYS chat:room:*
KEYS chat:user:*:rooms
KEYS chat:unread:*
```

### Xóa cache khi cần
```csharp
// Xóa cache room chat
await _chatSyncService.ClearRoomChatCacheAsync(chatCode);

// Xóa cache user room chat
await _chatSyncService.ClearUserRoomChatCacheAsync(userId, chatCode);
```

## Performance Benefits

### 1. Tốc độ truy xuất nhanh
- **Cache hit**: < 1ms
- **Database query**: 10-100ms

### 2. Giảm tải database
- Giảm số lượng query đến database
- Tăng throughput của hệ thống

### 3. Scalability
- Redis có thể handle hàng nghìn concurrent connections
- Horizontal scaling với Redis Cluster

## Troubleshooting

### 1. Redis không kết nối được
```bash
# Kiểm tra container
docker ps | grep redis

# Kiểm tra logs
docker logs redis-waychat

# Kiểm tra kết nối
docker exec redis-waychat redis-cli -a 12345678 ping
```

### 2. Dữ liệu không đồng bộ
```csharp
// Đồng bộ lại từ database
await _chatSyncService.SyncAllRoomChatsFromDatabaseAsync();
```

### 3. Memory usage cao
```bash
# Kiểm tra memory usage
docker exec redis-waychat redis-cli -a 12345678 INFO memory

# Xóa cache
docker exec redis-waychat redis-cli -a 12345678 FLUSHDB
```

## Best Practices

### 1. Error Handling
- Luôn wrap Redis operations trong try-catch
- Fallback về database khi Redis lỗi
- Log errors để debug

### 2. TTL Management
- Set TTL phù hợp (24 giờ cho room chat)
- Monitor memory usage
- Implement cache eviction policy

### 3. Data Consistency
- Sử dụng ChatSyncService để đồng bộ
- Implement retry mechanism
- Monitor sync status

### 4. Monitoring
- Monitor Redis performance
- Track cache hit/miss ratio
- Alert khi Redis down

## Future Enhancements

1. **Redis Cluster**: Cho high availability
2. **Redis Sentinel**: Cho failover
3. **Redis Streams**: Cho message queuing
4. **Redis Modules**: Cho advanced features
5. **Monitoring**: Redis Exporter + Prometheus
6. **Backup**: Redis RDB/AOF backup
7. **Security**: Redis ACL và encryption 