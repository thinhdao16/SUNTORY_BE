# Last Read Message Sync Job - WayJet

## Tổng quan

Last Read Message Sync Job được thiết kế để đồng bộ thông tin tin nhắn cuối cùng mà user đã đọc từ Redis về Database một cách định kỳ. Job này chạy mỗi 5 phút để đảm bảo dữ liệu consistency giữa Redis và Database.

## Cấu trúc hệ thống

### Redis Storage
```
Key: room_last_read:{chatCode}
Type: Hash
Field: {userId}
Value: {lastReadMessageId}
TTL: 24 giờ
```

### Database Storage
```
Bảng: ChatParticipant
Trường: LastReadMessageId (ulong?)
```

## Files được tạo

### 1. ILastReadMessageSyncService
**Path:** `CoreV2.Application/Services/ILastReadMessageSyncService.cs`

Interface định nghĩa các phương thức sync:
- `SyncLastReadMessagesFromRedisToDatabaseAsync`: Sync tất cả last read messages từ Redis về Database
- `SyncLastReadMessagesForRoomAsync`: Sync last read messages cho một room chat cụ thể  
- `SyncLastReadMessageForUserInRoomAsync`: Sync last read message cho một user trong room chat cụ thể

### 2. LastReadMessageSyncService  
**Path:** `CoreV2.Infrastructure/Services/LastReadMessageSyncService.cs`

Implementation của interface với các tính năng:
- **Batch processing**: Xử lý nhiều rooms cùng lúc để tối ưu performance
- **Single SaveChanges**: Chỉ gọi SaveChanges một lần cho tất cả thay đổi
- **Error handling**: Xử lý lỗi gracefully, không làm crash toàn bộ sync process
- **Logging**: Log chi tiết quá trình sync và errors

### 3. LastReadMessageSyncJob
**Path:** `CoreV2.Infrastructure/ScheduledJobs/LastReadMessageSyncJob.cs`

Background Service chạy định kỳ mỗi 5 phút với:
- **Graceful shutdown**: Xử lý cancellation token đúng cách
- **Error resilience**: Tiếp tục chạy ngay cả khi có lỗi xảy ra
- **Detailed logging**: Log trạng thái start/stop và errors

## Quá trình hoạt động

### 1. Khởi tạo
- Job được đăng ký như BackgroundService trong `DependencyInjection.cs`
- Chạy tự động khi application start

### 2. Sync Process
1. **Lấy danh sách rooms**: Query tất cả ChatInfo có Type = UserVsUser hoặc Group
2. **Lặp qua từng room**: 
   - Lấy tất cả last read messages từ Redis cho room đó
   - Lấy tất cả ChatParticipant cho room đó từ database
   - So sánh và cập nhật nếu có thay đổi
3. **Batch save**: Chỉ gọi SaveChanges một lần cho tất cả thay đổi

### 3. Error Handling
- Lỗi ở room cụ thể không ảnh hưởng đến rooms khác
- Log chi tiết errors để debugging
- Job tiếp tục chạy theo schedule ngay cả khi có lỗi

## Logging

### Log Messages
- `[JOB LAST READ MESSAGE SYNC]` prefix cho tất cả log messages
- Start/stop service logs
- Success/failure logs cho mỗi sync cycle
- Chi tiết số rooms processed và số records updated

### Log Levels
- **Information**: Normal operation logs
- **Warning**: Non-critical issues (participant not found, etc.)
- **Error**: Critical errors trong sync process
- **Debug**: Chi tiết updates cho từng user/room

## Performance Considerations

### Optimizations
1. **Batch processing**: Xử lý multiple rooms trong một transaction
2. **Single database round-trip**: Load tất cả participants cho room cùng lúc
3. **Conditional updates**: Chỉ update khi có thay đổi thực sự
4. **Minimal logging**: Sử dụng LogDebug cho chi tiết để tránh spam logs

### Memory Usage
- Xử lý từng room một để tránh load quá nhiều data vào memory
- Sử dụng scoped services để cleanup tự động sau mỗi cycle

## Monitoring và Troubleshooting

### Key Metrics to Monitor
- Số rooms được processed mỗi cycle
- Số records được updated mỗi cycle  
- Thời gian execution mỗi cycle
- Error frequency và types

### Common Issues
1. **Redis connection issues**: Kiểm tra Redis connectivity
2. **Database timeouts**: Có thể cần tăng timeout nếu có quá nhiều rooms
3. **Memory issues**: Monitor memory usage nếu có quá nhiều participants

## Configuration

Job interval có thể điều chỉnh trong code:
```csharp
private readonly TimeSpan _interval = TimeSpan.FromMinutes(5); // Thay đổi theo nhu cầu
```

## Dependencies

- `IRedisRoomChatService`: Để lấy last read messages từ Redis
- `IChatParticipantRepository`: Để cập nhật database
- `IUnitOfWork`: Để quản lý transactions
- `ILogger`: Để logging

## Liên quan

- **UnreadCountSyncJob**: Job tương tự để sync unread counts
- **ChatMessageJob**: Job xử lý chat messages
- **PingUserActiveRoomCommand**: API cập nhật last read message cho user 