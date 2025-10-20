# Redis Message Sync - WayJet

## Tổng quan

Tính năng Redis Message Sync được tích hợp vào `ChatMessageBatchProcessor` để đảm bảo rằng sau khi tin nhắn được lưu thành công vào database, chúng sẽ được đồng bộ ngay lập tức vào Redis cache. Điều này giúp:

- **Đảm bảo tính nhất quán**: Dữ liệu trong Redis luôn đồng bộ với database
- **Tăng hiệu suất**: Tin nhắn mới có thể được truy xuất ngay lập tức từ Redis
- **Giảm tải database**: Giảm số lượng query đến database chính

## Cách hoạt động

### 1. Quy trình xử lý

```mermaid
graph TD
    A[Queue Message] --> B[Process Batch]
    B --> C[Save to Database]
    C --> D[SaveChanges Success]
    D --> E[Reload Entity IDs]
    E --> F[Update Redis]
    F --> G[Complete]
    
    C --> H[SaveChanges Failed]
    H --> I[Re-queue Messages]
```

### 2. Chi tiết implementation

#### Bước 1: Lưu vào Database
```csharp
// Lưu tất cả thay đổi một lần duy nhất
await _unitOfWork.SaveChangesAsync(cancellationToken);
```

#### Bước 2: Reload Entity IDs
```csharp
// Reload các entity để lấy ID đã được tạo từ database
await ReloadEntitiesWithGeneratedIdsAsync(chatMessages, chatAttachments, cancellationToken);
```

#### Bước 3: Cập nhật Redis
```csharp
// Cập nhật Redis với các tin nhắn đã lưu thành công (với ID chính xác)
await UpdateRedisWithSavedMessagesAsync(chatMessages, chatAttachments, cancellationToken);
```

### 3. Method ReloadEntitiesWithGeneratedIdsAsync

Method này thực hiện các công việc sau:

1. **Reload ChatMessage**: Query lại database để lấy ID đã được tạo cho ChatMessage
2. **Include related data**: Include User, BotInfo, ChatInfo, ReplyToMessage
3. **Update entity IDs**: Cập nhật ID cho các entity trong memory
4. **Reload ChatAttachment**: Query lại database để lấy ID đã được tạo cho ChatAttachment
5. **Match attachments**: Matching attachments dựa trên ChatMessageId, FileName, FileUrl

### 4. Method UpdateRedisWithSavedMessagesAsync

Method này thực hiện các công việc sau:

1. **Nhóm dữ liệu**: Nhóm attachments theo ChatMessageId và messages theo ChatCode
2. **Map dữ liệu**: Chuyển đổi từ `ChatMessage` entity sang `ChatMessageListModel`
3. **Thêm thông tin bổ sung**: User info, BotInfo, ChatAttachments
4. **Lưu vào Redis**: Sử dụng `IRedisChatService.SaveMessageAsync`

### 5. Tại sao cần Reload Entity IDs?

- **Auto-increment IDs**: Database tự động tạo ID khi insert
- **Entity Framework behavior**: Entity trong memory chưa có ID mới sau SaveChanges
- **Redis cần ID chính xác**: Redis cần lưu tin nhắn với ID chính xác để query được
- **Consistency**: Đảm bảo dữ liệu trong Redis khớp với database

## Cấu trúc dữ liệu

### ChatMessageListModel trong Redis
```json
{
  "Id": 123,
  "Code": "msg_abc123",
  "UserId": 456,
  "BotInfoId": null,
  "MessageText": "Hello world",
  "MessageType": 1,
  "SenderType": 1,
  "HasAttachment": 0,
  "IsRead": 0,
  "IsRevoked": 0,
  "ReplyToMessageId": null,
  "Status": 10,
  "ChatInfoId": 789,
  "CreateDate": "2024-01-01T10:00:00Z",
  "UserName": "John Doe",
  "BotName": null,
  "UserAvatar": "avatar.jpg",
  "BotAvatarUrl": null,
  "ChatAttachments": [
    {
      "Id": 1,
      "ChatMessageId": 123,
      "FileUrl": "file.jpg",
      "FileType": 1,
      "FileName": "image.jpg",
      "FileSize": 1024,
      "CreateDate": "2024-01-01T10:00:00Z"
    }
  ],
  "BotInfo": null,
  "Reactions": []
}
```

## Error Handling

### 1. Database Save Failed
- Nếu `SaveChangesAsync` thất bại, toàn bộ batch sẽ được đưa trở lại queue
- Không có tin nhắn nào được lưu vào Redis

### 2. Redis Save Failed
- Nếu lưu vào Redis thất bại, chỉ log warning
- Không ảnh hưởng đến việc lưu database
- Tin nhắn vẫn có thể được truy xuất từ database

### 3. Individual Message Error
- Nếu một tin nhắn cụ thể lưu vào Redis thất bại, chỉ log error cho tin nhắn đó
- Các tin nhắn khác vẫn được xử lý bình thường

## Logging

### Success Logs
```
Successfully saved message 123 to Redis for chat CHAT001
Completed Redis update for 5 messages across 2 chat rooms
```

### Error Logs
```
Failed to save message 123 to Redis for chat CHAT001
Error saving message 123 to Redis for chat CHAT001: Connection timeout
Error updating Redis with saved messages: Redis connection failed
```

## Performance Considerations

### 1. Batch Processing
- Xử lý theo batch để tối ưu hiệu suất
- Giảm số lượng connection đến Redis

### 2. Error Isolation
- Lỗi Redis không ảnh hưởng đến database
- Mỗi tin nhắn được xử lý độc lập

### 3. Memory Usage
- Sử dụng Dictionary để cache attachments theo messageId
- Giảm thời gian tìm kiếm attachments

### 4. Database Queries
- **Reload queries**: 2 additional queries per batch (ChatMessage + ChatAttachment)
- **Optimized includes**: Include related data trong một query
- **Batch matching**: Match entities theo Code và composite keys

## Configuration

### Redis Configuration
```json
{
  "Redis": {
    "ConnectionString": "localhost:6380,password=12345678,defaultDatabase=0",
    "InstanceName": "WayJet:",
    "KeyPrefix": "chat:",
    "MessageExpirationMinutes": 1440,
    "MaxMessageCount": 1000,
    "EnableCaching": true
  }
}
```

### Batch Processing Configuration
```csharp
private readonly int _batchSize = 50; // Xử lý 50 tin nhắn mỗi batch
private readonly int _maxRetryCount = 3; // Tối đa 3 lần retry
```

## Monitoring

### Metrics cần theo dõi
1. **Redis Save Success Rate**: Tỷ lệ thành công khi lưu vào Redis
2. **Redis Save Latency**: Thời gian lưu vào Redis
3. **Batch Processing Time**: Thời gian xử lý mỗi batch
4. **Error Rate**: Tỷ lệ lỗi khi xử lý

### Health Checks
- Kiểm tra kết nối Redis
- Kiểm tra queue size
- Kiểm tra processing lag

## Troubleshooting

### 1. Redis Connection Issues
```bash
# Kiểm tra Redis connection
redis-cli -h localhost -p 6380 -a 12345678 ping
```

### 2. High Memory Usage
- Kiểm tra số lượng tin nhắn trong Redis
- Xem xét giảm `MaxMessageCount`

### 3. Slow Processing
- Kiểm tra database performance
- Xem xét giảm `_batchSize`

## Future Enhancements

### 1. Async Processing
- Xử lý Redis update bất đồng bộ
- Không block database save

### 2. Retry Mechanism
- Thêm retry cho Redis save
- Exponential backoff

### 3. Monitoring Dashboard
- Real-time metrics
- Alert system

### 4. Data Consistency
- Periodic sync check
- Repair mechanism 