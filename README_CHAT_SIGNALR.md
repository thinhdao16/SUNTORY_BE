# Chat với SignalR - Hướng dẫn sử dụng

## Tổng quan
API import ChatMessage với SignalR đã được triển khai để hỗ trợ chat realtime. Hệ thống bao gồm:

- **SignalR Hub**: Xử lý connections và messaging realtime
- **API Import Message**: Lưu message vào database và gửi realtime
- **Push Notification**: Gửi thông báo cho user offline
- **Device Management**: Theo dõi trạng thái online/offline của user

## API Endpoints

### Import Message
```
POST /api/v1/chat/import-message
Content-Type: application/json
Authorization: Bearer <token>

{
  "chatCode": "string",
  "messageText": "string", 
  "messageType": 1,
  "senderType": 1,
  "replyToMessageId": null
}
```

### SignalR Hub
**URL:** `/chatHub`
**Authentication:** JWT token qua query parameter `access_token`

**Events:**
- `JoinChatRoom(chatCode)` - Join vào room chat
- `LeaveChatRoom(chatCode)` - Leave room chat  
- `SendTyping(chatCode, isTyping)` - Gửi typing indicator

**Client Events:**
- `ReceiveMessage` - Nhận message mới
- `UserTyping` - Nhận typing indicator

## Frontend Implementation

### Kết nối SignalR
```javascript
import * as signalR from "@microsoft/signalr";

const connection = new signalR.HubConnectionBuilder()
    .withUrl("/chatHub", {
        accessTokenFactory: () => localStorage.getItem("token")
    })
    .build();

await connection.start();
await connection.invoke("JoinChatRoom", "CHAT_CODE_123");

connection.on("ReceiveMessage", (message) => {
    console.log("New message:", message);
});
```

### Gửi Message
```javascript
const sendMessage = async (chatCode, messageText) => {
    const response = await fetch('/api/v1/chat/import-message', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${token}`
        },
        body: JSON.stringify({
            chatCode: chatCode,
            messageText: messageText,
            messageType: 1,
            senderType: 1
        })
    });
    
    return await response.json();
};
```

## Ví dụ sử dụng trong controller hoặc service khác
```c#
public async Task StreamChatResponse(string chatCode, string fullMessage)
{
    var messageChunks = SplitMessageIntoChunks(fullMessage);
    await _chatNotificationService.SendMessageStreamAsync(chatCode, messageChunks);
}

private async IAsyncEnumerable<string> SplitMessageIntoChunks(string message)
{
    const int chunkSize = 10; // Chia theo từng 10 ký tự
    for (int i = 0; i < message.Length; i += chunkSize)
    {
        yield return message.Substring(i, Math.Min(chunkSize, message.Length - i));
    }
}
```