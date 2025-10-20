# Hướng dẫn sử dụng SignalR Typing

## Tổng quan

Hệ thống SignalR Typing cho phép client cập nhật trạng thái typing và nhận thông báo về các user đang typing trong room chat.

## Cấu trúc

### Models

1. **TypingRequestModel**: Model cho request từ client
   - `RoomId`: ID của room chat
   - `Status`: Trạng thái typing ("on" hoặc "off")

2. **TypingUserModel**: Model cho thông tin user đang typing
   - `UserId`: ID của user
   - `DisplayName`: Tên hiển thị của user
   - `Avatar`: Avatar của user
   - `TypingStartTime`: Thời gian bắt đầu typing (Unix timestamp)
   - `TypingStartDateTime`: Thời gian typing bắt đầu (DateTime)

### Services

1. **ITypingService**: Interface cho TypingService
2. **TypingService**: Implementation quản lý typing status trong Redis

### SignalR Hub Methods

1. **Typing(TypingRequestModel request)**: Cập nhật trạng thái typing
2. **GetTypingUsers(string roomId)**: Lấy danh sách user đang typing

## Cách sử dụng

### 1. Kết nối SignalR

```javascript
// Kết nối đến SignalR Hub
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/chatHub", { 
        accessTokenFactory: () => "your-jwt-token" 
    })
    .build();

// Bắt đầu kết nối
await connection.start();
```

### 2. Join vào room chat

```javascript
// Join vào room chat
await connection.invoke("JoinChatUserRoom", "room-code-123");
```

### 3. Cập nhật trạng thái typing

```javascript
// Bắt đầu typing
await connection.invoke("Typing", {
    roomId: "room-code-123",
    status: "on"
});

// Dừng typing
await connection.invoke("Typing", {
    roomId: "room-code-123", 
    status: "off"
});
```

### 4. Lắng nghe thông báo typing

```javascript
// Lắng nghe thay đổi trạng thái typing
connection.on("TypingStatusChanged", (data) => {
    console.log("Typing status changed:", data);
    // data = { roomId: "room-code-123", typingUsers: [...] }
    
    // Hiển thị danh sách user đang typing
    data.typingUsers.forEach(user => {
        console.log(`${user.displayName} is typing...`);
    });
});
```

### 5. Lấy danh sách user đang typing

```javascript
// Lấy danh sách user đang typing
await connection.invoke("GetTypingUsers", "room-code-123");

// Lắng nghe response
connection.on("TypingUsersReceived", (data) => {
    console.log("Typing users received:", data);
    // data = { roomId: "room-code-123", typingUsers: [...] }
});
```

### 6. Leave room

```javascript
// Rời khỏi room chat
await connection.invoke("LeaveChatUserRoom", "room-code-123");
```

## Luồng hoạt động

1. **Client gửi typing request**:
   - Client gọi `connection.invoke("Typing", { roomId: "123", status: "on" })`
   - Server kiểm tra quyền của user trong room
   - Server cập nhật trạng thái typing trong Redis
   - Server gửi thông báo đến tất cả user trong room

2. **Server broadcast typing status**:
   - Server lấy danh sách user đang typing từ Redis
   - Server gửi event `TypingStatusChanged` đến tất cả user trong room
   - Client nhận được thông báo và cập nhật UI

3. **Tự động xóa typing status**:
   - Typing status tự động hết hạn sau 30 giây
   - Redis key tự động xóa sau 5 phút

## Bảo mật

- Tất cả request đều yêu cầu authentication
- Server kiểm tra quyền của user trong room trước khi xử lý
- Chỉ user trong room mới có thể cập nhật typing status

## Redis Storage

- Key pattern: `{prefix}typing:{chatCode}`
- Sử dụng Redis Hash để lưu trữ typing status
- Tự động expire sau 5 phút
- Typing status hợp lệ trong 30 giây

## Error Handling

- Server log tất cả lỗi với context đầy đủ
- Client nên handle các trường hợp lỗi kết nối
- Retry logic cho các request quan trọng

## Performance

- Sử dụng Redis để đảm bảo performance cao
- Typing status được cache trong Redis
- Tự động cleanup để tránh memory leak
- Broadcast chỉ gửi đến user trong room cụ thể 