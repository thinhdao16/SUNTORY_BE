# Redis Chat System - WayJet

## Tổng quan

Hệ thống Redis Chat được tích hợp vào dự án WayJet để lưu trữ và quản lý tin nhắn chat một cách hiệu quả. Redis được sử dụng để:

- **Lưu trữ tin nhắn tạm thời**: Tăng tốc độ truy xuất tin nhắn
- **Quản lý trạng thái online/offline**: Theo dõi user đang online
- **Lưu trữ trạng thái typing**: Hiển thị "đang nhập tin nhắn"
- **Cache tin nhắn**: Giảm tải cho database chính

## Cấu hình Redis

### 1. Khởi động Redis

```bash
# Chạy script khởi động
./start-redis.sh

# Hoặc chạy trực tiếp
docker-compose -f docker-compose-redis.yaml up -d
```

### 2. Thông tin kết nối

- **Host**: localhost
- **Port**: 6380
- **Password**: 12345678
- **Database**: 0
- **Connection String**: `localhost:6380,password=12345678,defaultDatabase=0`

### 3. Cấu hình trong appsettings.json

```json
{
  "Redis": {
    "ConnectionString": "localhost:6380,password=12345678,defaultDatabase=0,connectTimeout=5000,syncTimeout=5000",
    "InstanceName": "WayJet:",
    "KeyPrefix": "chat:",
    "MessageExpirationMinutes": 1440,
    "MaxMessageCount": 1000,
    "EnableCaching": true
  }
}
```

## Cấu trúc dữ liệu Redis

### 1. Tin nhắn chat
```
Key: chat:messages:{chatCode}
Type: Sorted Set
Score: Timestamp
Value: JSON message object
TTL: 1440 minutes (24 giờ)
```

### 2. Trạng thái typing
```
Key: chat:typing:{chatCode}
Type: Hash
Field: userId
Value: timestamp
TTL: 5 phút
```

### 3. Trạng thái online
```
Key: chat:online:{userId}
Type: String
Value: JSON object {IsOnline, ConnectionId, LastSeen}
TTL: 30 phút
```

### 4. Tin nhắn tạm thời (streaming)
```
Key: chat:temp:{chatCode}:{messageId}
Type: String
Value: message content
TTL: 10 phút
```

## API Redis Chat Service

### Lưu tin nhắn
```csharp
await _redisChatService.SaveMessageAsync(chatCode, message);
```

### Lấy tin nhắn
```csharp
var messages = await _redisChatService.GetMessagesAsync(chatCode, skip: 0, take: 50);
```

### Cập nhật tin nhắn
```csharp
await _redisChatService.UpdateMessageAsync(chatCode, message);
```

### Xóa tin nhắn
```csharp
await _redisChatService.DeleteMessageAsync(chatCode, messageId);
```

### Quản lý trạng thái typing
```csharp
// Set typing status
await _redisChatService.SetTypingStatusAsync(chatCode, userId, true);

// Get typing status
var isTyping = await _redisChatService.GetTypingStatusAsync(chatCode, userId);
```

### Quản lý trạng thái online
```csharp
// Set online status
await _redisChatService.SetUserOnlineStatusAsync(userId, true, connectionId);

// Get online status
var (isOnline, connectionId) = await _redisChatService.GetUserOnlineStatusAsync(userId);
```

## Tích hợp với SignalR

Redis được tích hợp với SignalR Hub để:

1. **Cập nhật trạng thái online** khi user kết nối/ngắt kết nối
2. **Lưu trữ tin nhắn tạm thời** trong quá trình streaming
3. **Quản lý typing indicators** real-time

## Monitoring và Maintenance

### 1. Kiểm tra trạng thái Redis
```bash
# Kết nối Redis CLI
docker exec -it redis-waychat redis-cli -a 12345678

# Kiểm tra thông tin
INFO
MONITOR
```

### 2. Xem logs
```bash
docker logs redis-waychat
```

### 3. Backup dữ liệu
```bash
# Backup Redis data
docker exec redis-waychat redis-cli -a 12345678 BGSAVE
```

### 4. Dọn dẹp dữ liệu cũ
```bash
# Xóa tin nhắn cũ (tự động theo TTL)
# Hoặc xóa thủ công
docker exec redis-waychat redis-cli -a 12345678 FLUSHDB
```

## Performance Optimization

### 1. Memory Management
- **Max Memory**: 512MB
- **Eviction Policy**: allkeys-lru
- **Auto-expire**: Tin nhắn tự động xóa sau 24 giờ

### 2. Connection Pooling
- Sử dụng StackExchange.Redis
- Connection multiplexing
- Automatic reconnection

### 3. Data Structure Optimization
- Sorted Set cho tin nhắn (truy xuất theo thời gian)
- Hash cho typing status (truy xuất nhanh)
- String cho online status (đơn giản)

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

### 2. Memory usage cao
```bash
# Kiểm tra memory usage
docker exec redis-waychat redis-cli -a 12345678 INFO memory

# Xóa cache
docker exec redis-waychat redis-cli -a 12345678 FLUSHDB
```

### 3. Performance issues
```bash
# Monitor Redis commands
docker exec redis-waychat redis-cli -a 12345678 MONITOR

# Kiểm tra slow queries
docker exec redis-waychat redis-cli -a 12345678 SLOWLOG GET 10
```

## Security

### 1. Authentication
- Redis password: 12345678
- Chỉ cho phép kết nối từ localhost

### 2. Network Security
- Redis chỉ bind trên localhost
- Không expose ra internet

### 3. Data Protection
- TTL tự động xóa dữ liệu cũ
- Không lưu thông tin nhạy cảm

## Migration từ Database

Để migrate từ database sang Redis:

1. **Backup dữ liệu hiện tại**
2. **Chạy migration script**
3. **Cập nhật application để sử dụng Redis**
4. **Test kỹ lưỡng**
5. **Monitor performance**

## Future Enhancements

1. **Redis Cluster**: Cho high availability
2. **Redis Sentinel**: Cho failover
3. **Redis Streams**: Cho message queuing
4. **Redis Modules**: Cho advanced features
5. **Monitoring**: Redis Exporter + Prometheus 