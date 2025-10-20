# TypingService Improvements

## Tổng quan

Đã cải thiện `TypingService` để tối ưu hóa hiệu suất và giảm thiểu việc gọi database không cần thiết.

## Các cải tiến chính

### 1. Lấy thông tin user đầy đủ

- **Trước**: Chỉ lưu `UserId` và `TypingStartTime`
- **Sau**: Lưu đầy đủ `UserId`, `DisplayName`, `Avatar`, và `TypingStartTime`

### 2. Cache thông tin user

- Thêm cache Redis cho thông tin user (tên, avatar)
- Cache có thời gian sống 1 giờ
- Giảm thiểu việc gọi database

### 3. Tối ưu hóa cập nhật typing status

- **Trước**: Luôn tạo mới `TypingUserModel` và gọi database
- **Sau**: 
  - Nếu user đã có typing status: chỉ cập nhật thời gian
  - Nếu user chưa có: lấy thông tin từ cache/database và tạo mới
  - Tránh spam database khi user typing liên tục

### 4. Method mới với thông tin đầy đủ

- `GetTypingUsersWithFullInfoAsync`: Đảm bảo trả về user với đầy đủ thông tin
- Tự động bổ sung thông tin thiếu từ cache/database

## Cấu trúc cache

### Typing Status Cache
```
Key: {prefix}typing:{chatCode}
Type: Hash
TTL: 5 phút
Fields: userId -> TypingUserModel JSON
```

### User Info Cache
```
Key: {prefix}user:{userId}
Type: String
TTL: 1 giờ
Value: JSON với displayName và avatar
```

## Luồng xử lý

### Khi user bắt đầu typing:

1. Kiểm tra xem user đã có typing status chưa
2. Nếu có: cập nhật thời gian typing
3. Nếu chưa có: lấy thông tin user từ cache/database và tạo mới
4. Lưu vào Redis với TTL 5 phút

### Khi lấy danh sách typing users:

1. Lấy tất cả user đang typing từ Redis
2. Kiểm tra thời gian hợp lệ (30 giây)
3. Bổ sung thông tin thiếu từ cache/database nếu cần
4. Trả về danh sách với thông tin đầy đủ

## Lợi ích

1. **Hiệu suất cao hơn**: Giảm thiểu việc gọi database
2. **Thông tin đầy đủ**: Client nhận được tên và avatar của user đang typing
3. **Cache thông minh**: Tự động cache và refresh thông tin user
4. **Chống spam**: Không tạo mới object khi user typing liên tục
5. **Tự động cleanup**: Tự động xóa typing status hết hạn

## Sử dụng

### Trong ChatHub:
```csharp
// Cập nhật typing status
await _typingService.UpdateTypingStatusAsync(roomId, userId, true);

// Lấy danh sách với thông tin đầy đủ
var typingUsers = await _typingService.GetTypingUsersWithFullInfoAsync(roomId);
```

### Response cho client:
```json
{
  "roomId": "room-123",
  "typingUsers": [
    {
      "userId": 123,
      "displayName": "John Doe",
      "avatar": "https://example.com/avatar.jpg",
      "typingStartTime": 1640995200000,
      "typingStartDateTime": "2022-01-01T00:00:00Z"
    }
  ]
}
```

## Monitoring và Logging

- Log chi tiết khi user bắt đầu/dừng typing
- Log khi cập nhật thời gian typing
- Log khi lấy thông tin user từ database
- Log số lượng user đang typing

## Tương lai

- Thêm metrics để theo dõi hiệu suất cache
- Implement cache warming cho user thường xuyên typing
- Thêm batch operations để xử lý nhiều user cùng lúc 