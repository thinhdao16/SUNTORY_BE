# Firebase Controller API Documentation

## Tổng quan
`FirebaseController` cung cấp các API để test việc gửi notification Firebase đến các thiết bị.

## Endpoints

### 1. Health Check
**GET** `/api/firebase/health`

Kiểm tra trạng thái hoạt động của controller.

**Response:**
```json
{
  "status": "OK",
  "message": "Firebase Controller đang hoạt động",
  "timestamp": "2024-01-01T00:00:00Z",
  "endpoints": [
    "POST /send-to-device",
    "POST /send-to-multiple-devices",
    "GET /health"
  ]
}
```

### 2. Gửi notification đến một device
**POST** `/api/firebase/send-to-device`

Gửi notification đến một thiết bị cụ thể.

**Request Body:**
```json
{
  "firebaseToken": "your_firebase_token_here",
  "notification": {
    "title": "Tiêu đề thông báo",
    "body": "Nội dung thông báo",
    "imageUrl": "https://example.com/image.jpg",
    "data": {
      "key1": "value1",
      "key2": "value2"
    }
  }
}
```

**Response:**
```json
{
  "isSuccess": true,
  "message": "Notification sent successfully",
  "failedTokens": null,
  "successCount": 1,
  "failureCount": 0
}
```

### 3. Gửi notification đến nhiều devices
**POST** `/api/firebase/send-to-multiple-devices`

Gửi notification đến nhiều thiết bị cùng lúc.

**Request Body:**
```json
{
  "firebaseTokens": [
    "token1",
    "token2",
    "token3"
  ],
  "notification": {
    "title": "Tiêu đề thông báo",
    "body": "Nội dung thông báo",
    "imageUrl": "https://example.com/image.jpg",
    "data": {
      "key1": "value1",
      "key2": "value2"
    }
  }
}
```

**Response:**
```json
{
  "isSuccess": true,
  "message": "Notifications sent successfully",
  "failedTokens": ["token2"],
  "successCount": 2,
  "failureCount": 1
}
```

## Cách test

### Sử dụng Postman hoặc công cụ tương tự:

1. **Test Health Check:**
   - Method: GET
   - URL: `http://localhost:5000/api/firebase/health`

2. **Test Send to Device:**
   - Method: POST
   - URL: `http://localhost:5000/api/firebase/send-to-device`
   - Headers: `Content-Type: application/json`
   - Body: JSON như ví dụ ở trên

3. **Test Send to Multiple Devices:**
   - Method: POST
   - URL: `http://localhost:5000/api/firebase/send-to-multiple-devices`
   - Headers: `Content-Type: application/json`
   - Body: JSON như ví dụ ở trên

### Sử dụng curl:

```bash
# Health check
curl -X GET "http://localhost:5000/api/firebase/health"

# Send to device
curl -X POST "http://localhost:5000/api/firebase/send-to-device" \
  -H "Content-Type: application/json" \
  -d '{
    "firebaseToken": "your_token_here",
    "notification": {
      "title": "Test Notification",
      "body": "This is a test notification"
    }
  }'

# Send to multiple devices
curl -X POST "http://localhost:5000/api/firebase/send-to-multiple-devices" \
  -H "Content-Type: application/json" \
  -d '{
    "firebaseTokens": ["token1", "token2"],
    "notification": {
      "title": "Test Notification",
      "body": "This is a test notification"
    }
  }'
```

## Lưu ý

- Đảm bảo rằng `IFirebaseService` đã được implement và đăng ký trong DI container
- Firebase token phải hợp lệ và được lấy từ ứng dụng mobile
- Notification sẽ được gửi thông qua Firebase Cloud Messaging (FCM)
- Các trường `imageUrl` và `data` là tùy chọn
- API sẽ trả về lỗi 400 nếu thiếu thông tin bắt buộc
- API sẽ trả về lỗi 500 nếu có lỗi xảy ra trong quá trình xử lý

## Error Handling

- **400 Bad Request**: Khi thiếu thông tin bắt buộc
- **500 Internal Server Error**: Khi có lỗi xảy ra trong quá trình xử lý
- **200 OK**: Khi gửi notification thành công 