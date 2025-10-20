# Redis Messages Integration - WayJet

## Tổng quan

Hệ thống Redis Messages được tích hợp vào `GetChatUserMessagesByChatCodeQuery` để cache tin nhắn chat một cách hiệu quả. Redis được sử dụng để:

- **Cache tin nhắn chat**: Tăng tốc độ truy xuất tin nhắn
- **Giảm tải database**: Giảm số lượng query đến database
- **Cải thiện performance**: Truy xuất tin nhắn nhanh hơn từ memory
- **Đồng bộ dữ liệu**: Đảm bảo tính nhất quán giữa database và cache

## Cấu trúc dữ liệu Redis

### 1. Chat Messages
```
Key: chat:messages:{chatCode}
Type: Sorted Set
Value: JSON ChatMessageListModel objects
Score: Timestamp (UnixTimeMilliseconds)
TTL: Theo cấu hình MessageExpirationMinutes
```

### 2. Message Count
```
Key: chat:messages:{chatCode}
Type: Sorted Set
Value: Count of messages
TTL: Theo cấu hình MessageExpirationMinutes
```

## Luồng hoạt động

### 1. Thử lấy từ Redis trước
```csharp
var redisMessages = await _redisChatService.GetMessagesAsync(
    query.ChatCode, 
    skip: (int)((query.PageNumber - 1) * query.PageSize), 
    take: (int)query.PageSize, 
    cancellationToken);
```

### 2. Nếu có dữ liệu trong Redis
- Lọc theo keyword nếu có
- Xử lý đường dẫn đầy đủ cho avatar và attachments
- Cập nhật LastReadMessageId cho User
- Trả về kết quả với phân trang

### 3. Nếu không có dữ liệu trong Redis
- Thử sync từ database sang Redis
- Lấy lại từ Redis sau khi sync
- Nếu vẫn không có, fallback về database

### 4. Fallback về Database
- Lấy tin nhắn từ database với phân trang
- Cache tin nhắn vào Redis để lần sau sử dụng
- Xử lý đường dẫn đầy đủ
- Cập nhật LastReadMessageId

## API Redis Chat Service

### Lưu tin nhắn
```csharp
await _redisChatService.SaveMessageAsync(chatCode, message);
```

### Lấy danh sách tin nhắn
```csharp
var messages = await _redisChatService.GetMessagesAsync(chatCode, skip, take);
```

### Lấy tin nhắn cụ thể
```csharp
var message = await _redisChatService.GetMessageAsync(chatCode, messageId);
```

### Cập nhật tin nhắn
```csharp
await _redisChatService.UpdateMessageAsync(chatCode, message);
```

### Xóa tin nhắn
```csharp
await _redisChatService.DeleteMessageAsync(chatCode, messageId);
```

### Lấy số lượng tin nhắn
```csharp
var count = await _redisChatService.GetMessageCountAsync(chatCode);
```

### Xóa tất cả tin nhắn
```csharp
await _redisChatService.ClearChatMessagesAsync(chatCode);
```

## Cấu hình Redis

### RedisConfig
```csharp
public class RedisConfig
{
    public string KeyPrefix { get; set; } = "chat:";
    public int MessageExpirationMinutes { get; set; } = 60;
    public int MaxMessageCount { get; set; } = 1000;
}
```

### Dependency Injection
```csharp
// Trong Startup.cs hoặc Program.cs
services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    return ConnectionMultiplexer.Connect(configuration.GetConnectionString("Redis"));
});

services.AddScoped<IRedisChatService, RedisChatService>();
services.AddScoped<IChatSyncService, ChatSyncService>();
```

## Lợi ích

### 1. Performance
- **Truy xuất nhanh**: Tin nhắn được lưu trong memory
- **Giảm latency**: Không cần query database
- **Phân trang hiệu quả**: Sử dụng Redis Sorted Set

### 2. Scalability
- **Giảm tải database**: Cache giảm số lượng query
- **Horizontal scaling**: Redis có thể scale độc lập
- **Load balancing**: Redis có thể được replicate

### 3. Reliability
- **Fallback mechanism**: Tự động fallback về database
- **Error handling**: Xử lý lỗi Redis gracefully
- **Data consistency**: Sync dữ liệu từ database

## Monitoring và Logging

### Logging
```csharp
_logger.LogInformation($"Retrieved {messages.Count} messages from Redis for chat {chatCode}");
_logger.LogWarning($"Failed to sync chat {chatCode} from database, falling back to database query");
_logger.LogInformation($"Cached {messages.Count} messages to Redis for chat {chatCode}");
```

### Metrics
- Số lượng tin nhắn được cache
- Hit rate của Redis cache
- Thời gian response
- Số lần fallback về database

## Best Practices

### 1. Cache Strategy
- Cache tin nhắn mới nhất trước
- Giới hạn số lượng tin nhắn cache
- TTL phù hợp với usage pattern

### 2. Error Handling
- Không ném exception khi Redis fail
- Fallback về database
- Log lỗi để monitoring

### 3. Performance
- Sử dụng async/await
- Batch operations khi có thể
- Optimize Redis queries

### 4. Data Consistency
- Sync dữ liệu từ database
- Update cache khi có thay đổi
- Clear cache khi cần thiết

## Troubleshooting

### 1. Redis Connection Issues
- Kiểm tra connection string
- Verify Redis server status
- Check network connectivity

### 2. Memory Issues
- Monitor Redis memory usage
- Adjust MaxMessageCount
- Implement LRU eviction

### 3. Performance Issues
- Monitor Redis performance
- Optimize queries
- Scale Redis if needed

## Future Enhancements

### 1. Advanced Caching
- Implement cache warming
- Add cache compression
- Support cache clustering

### 2. Analytics
- Add cache hit/miss metrics
- Implement performance monitoring
- Add usage analytics

### 3. Features
- Support message search in cache
- Add message reactions caching
- Implement real-time sync 