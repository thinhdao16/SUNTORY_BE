# Test Cases - Last Read Message Management

## Test Case 1: Ping User Active Room với Last Read Message

### Mục tiêu
Kiểm tra API `active-room/ping` có cập nhật last read message đúng cách

### Preconditions
- User đã đăng nhập
- Room chat có sẵn tin nhắn
- Redis đang hoạt động

### Test Steps
1. Gọi API `POST /api/v1/chat-user/active-room/ping`
   ```json
   {
       "chatCode": "room_123"
   }
   ```

2. Kiểm tra response
   ```json
   {
       "result": "SUCCESS",
       "data": null,
       "message": "User active room pinged successfully, unread count reset to 0 and last read message updated"
   }
   ```

3. Kiểm tra Redis data
   - Key: `room_last_read:room_123`
   - Field: `{userId}`
   - Value: `{latest_message_id}`

### Expected Results
- API trả về success
- Unread count được reset về 0
- Last read message được cập nhật với message ID mới nhất

## Test Case 2: Get Last Read Message

### Mục tiêu
Kiểm tra API `active-room/last-read/{chatCode}` trả về đúng thông tin

### Preconditions
- User đã ping active room trước đó
- Last read message đã được lưu trong Redis

### Test Steps
1. Gọi API `GET /api/v1/chat-user/active-room/last-read/room_123`

2. Kiểm tra response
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

### Expected Results
- API trả về success
- Data chứa đúng chatCode, userId, lastReadMessageId
- lastReadMessageId khớp với message ID mới nhất trong room

## Test Case 3: User chưa có Last Read Message

### Mục tiêu
Kiểm tra trường hợp user chưa có last read message

### Preconditions
- User chưa từng ping active room
- Không có last read message trong Redis

### Test Steps
1. Gọi API `GET /api/v1/chat-user/active-room/last-read/room_123`

2. Kiểm tra response
   ```json
   {
       "result": "SUCCESS",
       "data": {
           "chatCode": "room_123",
           "userId": 456,
           "lastReadMessageId": null,
           "lastReadTime": "2024-01-01T12:00:00Z"
       },
       "message": "Get last read message successfully"
   }
   ```

### Expected Results
- API trả về success
- lastReadMessageId là null

## Test Case 4: Room không có tin nhắn

### Mục tiêu
Kiểm tra trường hợp room không có tin nhắn nào

### Preconditions
- Room chat không có tin nhắn nào
- Redis key `chat:messages:{chatCode}` không tồn tại hoặc rỗng

### Test Steps
1. Gọi API `POST /api/v1/chat-user/active-room/ping`
   ```json
   {
       "chatCode": "empty_room"
   }
   ```

2. Kiểm tra response
   ```json
   {
       "result": "SUCCESS",
       "data": null,
       "message": "User active room pinged successfully, unread count reset to 0 and last read message updated"
   }
   ```

### Expected Results
- API vẫn trả về success
- Unread count được reset về 0
- Không có last read message được lưu (vì không có tin nhắn)

## Test Case 5: Redis Connection Error

### Mục tiêu
Kiểm tra xử lý lỗi khi Redis không khả dụng

### Preconditions
- Redis server không hoạt động

### Test Steps
1. Gọi API `POST /api/v1/chat-user/active-room/ping`
   ```json
   {
       "chatCode": "room_123"
   }
   ```

2. Kiểm tra response
   ```json
   {
       "result": "ERROR",
       "data": null,
       "message": "Failed to ping user active room"
   }
   ```

### Expected Results
- API trả về error
- Log error được ghi lại

## Test Case 6: Multiple Users trong cùng Room

### Mục tiêu
Kiểm tra nhiều user có thể có last read message khác nhau trong cùng room

### Preconditions
- Room chat có nhiều tin nhắn
- Nhiều user đang active trong room

### Test Steps
1. User A ping active room
2. Thêm tin nhắn mới vào room
3. User B ping active room
4. Kiểm tra Redis data

### Expected Results
- User A có last read message ID cũ hơn
- User B có last read message ID mới hơn
- Cả hai user đều có data trong cùng Redis key với field khác nhau

## Performance Test

### Mục tiêu
Kiểm tra performance của hệ thống với nhiều user

### Test Steps
1. Tạo 1000 user cùng ping active room
2. Đo thời gian response
3. Kiểm tra memory usage của Redis

### Expected Results
- Response time < 100ms
- Memory usage ổn định
- Không có memory leak

## Cleanup Test

### Mục tiêu
Kiểm tra TTL hoạt động đúng

### Test Steps
1. Lưu last read message
2. Đợi 24 giờ
3. Kiểm tra data đã bị xóa

### Expected Results
- Data tự động bị xóa sau 24 giờ
- Không có orphaned data trong Redis 