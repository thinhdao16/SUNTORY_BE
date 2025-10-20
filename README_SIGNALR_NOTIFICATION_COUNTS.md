# SignalR Notification Counts - WayJet

## Tổng quan

SignalR method `GetUserNotificationCounts` được thiết kế để cung cấp thông tin realtime về số lượng thông báo chưa đọc của user, bao gồm:

1. **Số room chat chưa đọc**: Đếm từ Redis các room chat có unread count > 0
2. **Số lời mời kết bạn pending**: Đếm từ database các friend request với status PENDING

## Cách sử dụng

### Client-side (JavaScript)

#### 1. Kết nối SignalR và invoke method

```javascript
// Kết nối tới ChatHub
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/chathub", {
        accessTokenFactory: () => {
            return localStorage.getItem('accessToken');
        }
    })
    .build();

// Bắt đầu kết nối
await connection.start();

// Invoke method để lấy notification counts
await connection.invoke("GetUserNotificationCounts");
```

#### 2. Lắng nghe kết quả trả về

```javascript
// Lắng nghe kết quả thành công
connection.on("UserNotificationCountsReceived", function (data) {
    console.log("Notification counts received:", data);
    
    const {
        UserId,
        UnreadRoomsCount,
        PendingFriendRequestsCount,
        Timestamp
    } = data;
    
    // Cập nhật UI
    updateNotificationBadges(UnreadRoomsCount, PendingFriendRequestsCount);
});

// Lắng nghe lỗi
connection.on("UserNotificationCountsError", function (error) {
    console.error("Error getting notification counts:", error);
    
    // Hiển thị thông báo lỗi cho user
    showErrorMessage(error.Error);
});
```

#### 3. Ví dụ cập nhật UI

```javascript
function updateNotificationBadges(unreadRooms, pendingRequests) {
    // Cập nhật badge cho chat
    const chatBadge = document.getElementById('chat-notification-badge');
    if (unreadRooms > 0) {
        chatBadge.style.display = 'block';
        chatBadge.textContent = unreadRooms > 99 ? '99+' : unreadRooms;
    } else {
        chatBadge.style.display = 'none';
    }
    
    // Cập nhật badge cho friend requests
    const friendBadge = document.getElementById('friend-notification-badge');
    if (pendingRequests > 0) {
        friendBadge.style.display = 'block';
        friendBadge.textContent = pendingRequests > 99 ? '99+' : pendingRequests;
    } else {
        friendBadge.style.display = 'none';
    }
}

function showErrorMessage(message) {
    // Hiển thị toast hoặc alert
    alert(message);
}
```

### Response Format

#### Thành công - Event: `UserNotificationCountsReceived`

```json
{
    "UserId": 1234,
    "UnreadRoomsCount": 5,
    "PendingFriendRequestsCount": 2,
    "Timestamp": "2024-01-15T10:30:00.000Z"
}
```

#### Lỗi - Event: `UserNotificationCountsError`

```json
{
    "UserId": 1234,
    "Error": "Không thể lấy thông tin thông báo. Vui lòng thử lại sau.",
    "Timestamp": "2024-01-15T10:30:00.000Z"
}
```

## Chi tiết kỹ thuật

### Logic đếm Unread Rooms

1. Lấy danh sách tất cả ChatParticipant của user (có quyền truy cập)
2. Với mỗi room chat, kiểm tra unread count từ Redis key: `unread:{chatCode}`
3. Đếm số room có unread count > 0

### Logic đếm Pending Friend Requests

1. Query database với điều kiện:
   - `ToUserId == userId` (lời mời nhận được)
   - `Status == Active` (10)
   - `DeleteDate == null`
   - `InviteStatus == PENDING` (10)

### Bảo mật

- Method yêu cầu user phải được authenticate (JWT token)
- Chỉ trả về thông tin của chính user đó (từ JWT claims)
- Validation quyền truy cập room chat thông qua ChatParticipant

### Performance

- Sử dụng Redis để đếm unread counts (tốc độ cao)
- Query database có index trên các trường filter
- Không có pagination vì chỉ trả về counts

## Khi nào invoke method này?

### Recommended Usage

1. **Khi user đăng nhập**: Lấy số lượng thông báo ban đầu
2. **Periodic refresh**: Mỗi 30-60 giây để cập nhật realtime
3. **Sau các action**: Sau khi đọc tin nhắn, chấp nhận/từ chối friend request
4. **Khi focus vào app**: Khi user quay lại từ tab khác

### Ví dụ implementation

```javascript
// Invoke ngay khi connect
connection.start().then(function () {
    connection.invoke("GetUserNotificationCounts");
});

// Periodic refresh mỗi 30 giây
setInterval(() => {
    if (connection.state === signalR.HubConnectionState.Connected) {
        connection.invoke("GetUserNotificationCounts");
    }
}, 30000);

// Khi focus vào window/tab
window.addEventListener('focus', () => {
    if (connection.state === signalR.HubConnectionState.Connected) {
        connection.invoke("GetUserNotificationCounts");
    }
});
```

## Error Handling

### Các trường hợp lỗi có thể xảy ra

1. **Invalid JWT token**: User chưa authenticate hoặc token hết hạn
2. **Redis connection error**: Không thể kết nối tới Redis
3. **Database error**: Lỗi khi query friend requests
4. **Network timeout**: Kết nối SignalR bị gián đoạn

### Best practices

```javascript
connection.on("UserNotificationCountsError", function (error) {
    console.error("Notification counts error:", error);
    
    // Retry logic với exponential backoff
    setTimeout(() => {
        if (connection.state === signalR.HubConnectionState.Connected) {
            connection.invoke("GetUserNotificationCounts");
        }
    }, 5000); // Retry sau 5 giây
});

// Handle connection errors
connection.onclose((error) => {
    console.error("SignalR connection closed:", error);
    // Implement reconnection logic
});
```

## Integration với các tính năng khác

### Kết hợp với chat notifications

```javascript
// Khi nhận tin nhắn mới
connection.on("ReceiveMessage", function (message) {
    // Xử lý hiển thị tin nhắn
    displayNewMessage(message);
    
    // Cập nhật notification counts
    connection.invoke("GetUserNotificationCounts");
});
```

### Kết hợp với friend request notifications

```javascript
// Khi nhận friend request mới
connection.on("FriendRequestReceived", function (request) {
    // Hiển thị thông báo
    showFriendRequestNotification(request);
    
    // Cập nhật counts
    connection.invoke("GetUserNotificationCounts");
});
``` 