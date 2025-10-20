# Redis Chat Queue Integration

## Tổng quan

Hệ thống đã được tích hợp Redis queue để xử lý tin nhắn chat theo cơ chế batch, giúp tránh quá tải database và cải thiện hiệu suất.

## Kiến trúc

### 1. Queue Service (`IChatMessageQueueService`)
- **File**: `CoreV2.Application/Services/IChatMessageQueueService.cs`
- **Implementation**: `CoreV2.Infrastructure/Services/ChatMessageQueueService.cs`
- **Chức năng**: Quản lý queue tin nhắn sử dụng Redis List

### 2. Batch Processor (`ChatMessageBatchProcessor`)
- **File**: `CoreV2.Infrastructure/Services/ChatMessageBatchProcessor.cs`
- **Chức năng**: Xử lý tin nhắn từ queue theo batch (50 tin nhắn/lần)
- **Retry logic**: Tối đa 3 lần retry cho mỗi tin nhắn

### 3. Hangfire Jobs (`ChatMessageBatchJob`)
- **File**: `CoreV2.Infrastructure/Services/ChatMessageBatchJob.cs`
- **Chức năng**: Job định kỳ để xử lý batch tin nhắn
- **Schedule**: 
  - Job chính: Chạy mỗi 10 giây
  - Job retry: Chạy mỗi 30 giây

### 4. Job Scheduler (`ChatMessageJobScheduler`)
- **File**: `CoreV2.Infrastructure/Services/ChatMessageJobScheduler.cs`
- **Chức năng**: Khởi tạo và quản lý các job định kỳ

## Luồng xử lý

### 1. Gửi tin nhắn
```csharp
// 1. Kiểm tra quyền truy cập chat room
// 2. Tạo message model
// 3. Lưu vào Redis để hiển thị ngay lập tức
await _redisChatService.SaveMessageAsync(chatCode, messageModel);
// 4. Thêm vào queue để lưu DB
await _queueService.EnqueueMessageAsync(queueMessage);
// 5. Gửi notification
await _chatNotificationService.SendUserMessageToChatRoomAsync(chatCode, messageModel);
```

### 2. Xử lý batch
```csharp
// 1. Lấy tin nhắn từ queue (tối đa 50 tin nhắn)
// 2. Xử lý từng tin nhắn
// 3. Lưu vào DB
// 4. Nếu lỗi, retry tối đa 3 lần
```

## Cấu hình

### 1. Redis Configuration
```json
{
  "Redis": {
    "ConnectionString": "localhost:6379",
    "InstanceName": "WayJet",
    "KeyPrefix": "chat:",
    "MessageExpirationMinutes": 1440,
    "MaxMessageCount": 1000,
    "EnableCaching": true
  }
}
```

### 2. Batch Processing Settings
- **Batch Size**: 50 tin nhắn mỗi lần xử lý
- **Max Retry Count**: 3 lần
- **Processing Interval**: 10 giây (job chính), 30 giây (job retry)

## API Endpoints

### ChatQueueController
- `GET /api/chatqueue/status` - Lấy thông tin queue
- `POST /api/chatqueue/clear` - Xóa queue (Admin only)
- `POST /api/chatqueue/trigger-processing` - Trigger xử lý ngay lập tức (Admin only)
- `POST /api/chatqueue/stop-jobs` - Dừng jobs (Admin only)
- `POST /api/chatqueue/restart-jobs` - Khởi động lại jobs (Admin only)

## Monitoring

### 1. Hangfire Dashboard
- **URL**: `/backgroundjobs`
- **Chức năng**: Xem trạng thái jobs, retry, errors

### 2. Queue Status
```bash
# Kiểm tra số lượng tin nhắn trong queue
curl -X GET "https://your-api/api/chatqueue/status" \
  -H "Authorization: Bearer YOUR_TOKEN"
```

### 3. Redis Commands
```bash
# Xem queue length
LLEN chat_message_queue

# Xem tin nhắn trong queue
LRANGE chat_message_queue 0 -1

# Xóa queue
DEL chat_message_queue
```

## Lợi ích

### 1. Performance
- **Giảm tải DB**: Tin nhắn được xử lý theo batch thay vì từng cái một
- **Response nhanh**: Tin nhắn được lưu Redis ngay lập tức để hiển thị
- **Scalability**: Có thể scale horizontally bằng cách tăng worker count

### 2. Reliability
- **Retry logic**: Tự động retry khi lỗi
- **Error handling**: Log chi tiết các lỗi
- **Queue persistence**: Redis đảm bảo tin nhắn không bị mất

### 3. Monitoring
- **Real-time monitoring**: Theo dõi queue length, processing status
- **Admin controls**: Có thể dừng/restart jobs khi cần
- **Detailed logging**: Log đầy đủ quá trình xử lý

## Troubleshooting

### 1. Queue không được xử lý
```bash
# Kiểm tra Hangfire jobs
curl -X GET "https://your-api/backgroundjobs"

# Trigger xử lý ngay lập tức
curl -X POST "https://your-api/api/chatqueue/trigger-processing" \
  -H "Authorization: Bearer ADMIN_TOKEN"
```

### 2. Tin nhắn bị mất
```bash
# Kiểm tra Redis queue
redis-cli LLEN chat_message_queue

# Kiểm tra logs
tail -f logs/application.log | grep "ChatMessageBatchProcessor"
```

### 3. Performance issues
- Tăng batch size nếu cần
- Giảm processing interval
- Tăng worker count trong Hangfire

## Deployment

### 1. Production Setup
```bash
# Đảm bảo Redis đang chạy
redis-server

# Kiểm tra Hangfire dashboard
# Truy cập: https://your-domain/backgroundjobs
```

### 2. Health Checks
```bash
# Kiểm tra queue status
curl -X GET "https://your-api/api/chatqueue/status"

# Kiểm tra Redis connection
redis-cli ping
```

## Future Enhancements

### 1. Priority Queue
- Tin nhắn quan trọng được xử lý trước
- VIP users có priority cao hơn

### 2. Dead Letter Queue
- Tin nhắn lỗi sau 3 lần retry được chuyển vào DLQ
- Admin có thể xem và xử lý thủ công

### 3. Metrics & Alerting
- Prometheus metrics
- Alert khi queue length quá cao
- Performance monitoring

### 4. Multi-tenancy
- Queue riêng cho từng tenant
- Isolation giữa các organization 