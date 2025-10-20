# Redis Integration cho Group Chat Commands - WayJet

## Tổng quan

Hệ thống Redis đã được tích hợp vào hai command chính để quản lý group chat:

1. **UpdateGroupChatCommand**: Cập nhật thông tin group chat và quản lý participants
2. **RemoveGroupChatCommand**: Xóa group chat và dọn dẹp cache

## Tích hợp Redis trong UpdateGroupChatCommand

### Chức năng chính
- Cập nhật thông tin room chat trong Redis
- Thêm room chat vào danh sách của participants mới
- Xóa room chat khỏi danh sách của users bị kick
- Đồng bộ cache với database

### Các bước thực hiện

#### 1. Cập nhật thông tin room chat
```csharp
// Tạo ChatHistoryModel để cập nhật Redis
var chatHistoryModel = new ChatHistoryModel
{
    Id = chatInfo.Id,
    Code = chatInfo.Code,
    Title = chatInfo.Title,
    Type = chatInfo.Type,
    Topic = chatInfo.Topic,
    Status = chatInfo.Status,
    CreateDate = chatInfo.CreateDate,
    UpdateDate = chatInfo.UpdateDate,
    UnreadCount = 0,
    LastMessageInfo = null
};

// Cập nhật thông tin room chat trong Redis
await _redisRoomChatService.UpdateRoomChatAsync(chatInfo.Code, chatHistoryModel, cancellationToken);
```

#### 2. Cập nhật danh sách room chat cho participants
```csharp
// Cập nhật danh sách room chat cho tất cả participants
var allParticipantUserIds = updatedParticipants.Select(cp => cp.UserId.Value).ToList();
foreach (var userId in allParticipantUserIds)
{
    // Thêm room chat vào danh sách của user với fallback từ database
    await _redisRoomChatService.AddRoomChatToUserWithDatabaseFallbackAsync(userId, chatHistoryModel, cancellationToken);
}
```

#### 3. Xóa room chat khỏi users bị kick
```csharp
// Xóa room chat khỏi danh sách của những user bị kick
foreach (var userId in kickedUserIds)
{
    await _redisRoomChatService.RemoveRoomChatFromUserAsync(userId, chatInfo.Code, cancellationToken);
}
```

### Lợi ích
- **Hiệu suất cao**: Cache thông tin room chat giúp truy xuất nhanh
- **Đồng bộ dữ liệu**: Đảm bảo tính nhất quán giữa cache và database
- **Quản lý participants**: Tự động cập nhật danh sách room chat cho users

## Tích hợp Redis trong RemoveGroupChatCommand

### Chức năng chính
- Xóa thông tin room chat khỏi Redis
- Xóa tất cả tin nhắn của chat room
- Xóa room chat khỏi danh sách của tất cả participants
- Reset unread count cho tất cả participants

### Các bước thực hiện

#### 1. Xóa thông tin room chat
```csharp
// Xóa thông tin room chat khỏi Redis
await _redisRoomChatService.DeleteRoomChatAsync(chatInfo.Code, cancellationToken);
```

#### 2. Xóa tất cả tin nhắn
```csharp
// Xóa tất cả tin nhắn của chat room khỏi Redis
await _redisChatService.ClearChatMessagesAsync(chatInfo.Code, cancellationToken);
```

#### 3. Xóa room chat khỏi danh sách participants
```csharp
// Xóa room chat khỏi danh sách của tất cả participants
foreach (var userId in participantUserIds)
{
    await _redisRoomChatService.RemoveRoomChatFromUserAsync(userId, chatInfo.Code, cancellationToken);
}
```

#### 4. Reset unread count
```csharp
// Xóa thông tin unread count cho tất cả participants
foreach (var userId in participantUserIds)
{
    await _redisRoomChatService.UpdateUnreadCountAsync(userId, chatInfo.Code, 0, cancellationToken);
}
```

### Lợi ích
- **Dọn dẹp cache**: Đảm bảo không còn dữ liệu cũ trong cache
- **Tiết kiệm bộ nhớ**: Xóa dữ liệu không cần thiết
- **Tính nhất quán**: Đảm bảo cache phản ánh đúng trạng thái thực tế

## Cấu trúc dữ liệu Redis được sử dụng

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

### 3. Chat Messages
```
Key: chat:messages:{chatCode}
Type: Sorted Set
Score: Timestamp
Value: JSON message object
TTL: 1440 minutes (24 giờ)
```

### 4. Unread Message Count
```
Key: chat:unread:{userId}:{chatCode}
Type: String
Value: unread count (integer)
TTL: 24 giờ
```

## Error Handling

### UpdateGroupChatCommand
```csharp
try
{
    // Redis operations
    await _redisRoomChatService.UpdateRoomChatAsync(chatInfo.Code, chatHistoryModel, cancellationToken);
    // ... other Redis operations
    _logger.LogInformation($"Updated Redis cache for room chat {chatInfo.Code}");
}
catch (Exception redisEx)
{
    _logger.LogError(redisEx, $"Error updating Redis cache for room chat {chatInfo.Code}");
    // Không throw exception vì đây chỉ là cache, không ảnh hưởng đến logic chính
}
```

### RemoveGroupChatCommand
```csharp
try
{
    // Redis operations
    await _redisRoomChatService.DeleteRoomChatAsync(chatInfo.Code, cancellationToken);
    await _redisChatService.ClearChatMessagesAsync(chatInfo.Code, cancellationToken);
    // ... other Redis operations
    _logger.LogInformation($"Cleared Redis cache for removed room chat {chatInfo.Code}");
}
catch (Exception redisEx)
{
    _logger.LogError(redisEx, $"Error clearing Redis cache for removed room chat {chatInfo.Code}");
    // Không throw exception vì đây chỉ là cache, không ảnh hưởng đến logic chính
}
```

## Performance Optimization

### 1. Batch Operations
- Sử dụng vòng lặp để xử lý nhiều users cùng lúc
- Tối ưu hóa việc cập nhật cache

### 2. Error Resilience
- Redis operations không ảnh hưởng đến logic chính
- Logging chi tiết để debug

### 3. Memory Management
- Tự động xóa dữ liệu cũ theo TTL
- Dọn dẹp cache khi xóa room chat

## Monitoring và Maintenance

### 1. Logging
- Log thông tin cập nhật cache
- Log lỗi Redis operations
- Log hiệu suất cache operations

### 2. Metrics
- Số lượng cache hits/misses
- Thời gian response của Redis operations
- Memory usage của Redis

### 3. Health Checks
- Kiểm tra kết nối Redis
- Kiểm tra available memory
- Kiểm tra performance metrics

## Troubleshooting

### 1. Redis Connection Issues
```bash
# Kiểm tra kết nối Redis
docker exec redis-waychat redis-cli -a 12345678 ping

# Kiểm tra logs
docker logs redis-waychat
```

### 2. Cache Inconsistency
- Kiểm tra TTL settings
- Verify data synchronization
- Check error logs

### 3. Performance Issues
- Monitor memory usage
- Check Redis operations timing
- Optimize batch operations

## Best Practices

### 1. Cache Strategy
- Sử dụng TTL phù hợp
- Implement cache warming
- Monitor cache hit rates

### 2. Error Handling
- Graceful degradation khi Redis unavailable
- Retry mechanism cho critical operations
- Comprehensive logging

### 3. Data Consistency
- Sync cache với database
- Handle race conditions
- Implement cache invalidation

## Kết luận

Việc tích hợp Redis vào hai command này mang lại nhiều lợi ích:

1. **Hiệu suất cao**: Giảm thời gian truy xuất dữ liệu
2. **Scalability**: Hỗ trợ nhiều users đồng thời
3. **Reliability**: Error handling tốt, không ảnh hưởng logic chính
4. **Consistency**: Đồng bộ dữ liệu giữa cache và database

Redis đã trở thành một phần quan trọng trong kiến trúc chat system của WayJet, giúp cải thiện đáng kể trải nghiệm người dùng. 