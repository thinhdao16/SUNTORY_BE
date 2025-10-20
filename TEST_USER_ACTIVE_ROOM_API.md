# Test User Active Room API

## Chuẩn bị

1. Đảm bảo Redis đang chạy
2. Đảm bảo ứng dụng đang chạy
3. Có token authentication hợp lệ

## Test Cases

### 1. Test Ping User Active Room

**Request:**
```bash
curl -X POST "https://localhost:7005/api/v1/chat-user/active-room/ping" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "chatCode": "test_room_123"
  }'
```

**Expected Response:**
```json
{
  "result": "SUCCESS",
  "data": null,
  "message": "User active room pinged successfully"
}
```

### 2. Test Get User Active Rooms

**Request:**
```bash
curl -X GET "https://localhost:7005/api/v1/chat-user/active-room/user-rooms" \
  -H "Authorization: Bearer YOUR_TOKEN"
```

**Expected Response:**
```json
{
  "result": "SUCCESS",
  "data": {
    "userId": 123,
    "activeRooms": ["test_room_123"],
    "lastActiveTime": "2024-01-01T12:00:00Z"
  },
  "message": "Get user active rooms successfully"
}
```

### 3. Test Get Room Active Users

**Request:**
```bash
curl -X GET "https://localhost:7005/api/v1/chat-user/active-room/room-users/test_room_123" \
  -H "Authorization: Bearer YOUR_TOKEN"
```

**Expected Response:**
```json
{
  "result": "SUCCESS",
  "data": {
    "chatCode": "test_room_123",
    "activeUserCount": 1,
    "activeUserIds": [123],
    "lastUpdatedTime": "2024-01-01T12:00:00Z"
  },
  "message": "Get room active users successfully"
}
```

### 4. Test Set User Inactive in Room

**Request:**
```bash
curl -X POST "https://localhost:7005/api/v1/chat-user/active-room/inactive" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "chatCode": "test_room_123"
  }'
```

**Expected Response:**
```json
{
  "result": "SUCCESS",
  "data": null,
  "message": "User set inactive in room successfully"
}
```

### 5. Test Disconnect User from All Rooms

**Request:**
```bash
curl -X POST "https://localhost:7005/api/v1/chat-user/active-room/disconnect" \
  -H "Authorization: Bearer YOUR_TOKEN"
```

**Expected Response:**
```json
{
  "result": "SUCCESS",
  "data": null,
  "message": "User disconnected from all rooms successfully"
}
```

## Test Scenarios

### Scenario 1: User Join Multiple Rooms

1. Ping user active trong room A
2. Ping user active trong room B
3. Kiểm tra user có 2 active rooms
4. Kiểm tra room A có 1 active user
5. Kiểm tra room B có 1 active user

### Scenario 2: Multiple Users in Same Room

1. User A ping active trong room X
2. User B ping active trong room X
3. Kiểm tra room X có 2 active users
4. Kiểm tra danh sách active users của room X

### Scenario 3: TTL Expiration

1. User ping active trong room
2. Đợi 70 giây (vượt quá TTL 60 giây)
3. Kiểm tra user không còn active trong room
4. Kiểm tra room không còn active users

### Scenario 4: SignalR Integration

1. User join room qua SignalR
2. Kiểm tra user được set active trong Redis
3. User leave room qua SignalR
4. Kiểm tra user được set inactive trong Redis
5. User disconnect
6. Kiểm tra user bị xóa khỏi tất cả rooms

## Redis Commands để Debug

### Kiểm tra user active rooms
```bash
redis-cli -h localhost -p 6380 -a 12345678
SMEMBERS user_active_rooms:123
```

### Kiểm tra room active users
```bash
redis-cli -h localhost -p 6380 -a 12345678
SMEMBERS room_active_users:test_room_123
```

### Kiểm tra TTL
```bash
redis-cli -h localhost -p 6380 -a 12345678
TTL user_active_rooms:123
TTL room_active_users:test_room_123
```

### Xóa dữ liệu test
```bash
redis-cli -h localhost -p 6380 -a 12345678
DEL user_active_rooms:123
DEL room_active_users:test_room_123
```

## Performance Test

### Test với nhiều user và room

```bash
# Script để test performance
for i in {1..100}; do
  curl -X POST "https://localhost:7005/api/v1/chat-user/active-room/ping" \
    -H "Content-Type: application/json" \
    -H "Authorization: Bearer YOUR_TOKEN" \
    -d "{\"chatCode\": \"room_$i\"}" &
done
wait
```

### Monitor Redis Memory Usage

```bash
redis-cli -h localhost -p 6380 -a 12345678
INFO memory
```

## Error Handling Test

### Test với invalid chatCode
```bash
curl -X POST "https://localhost:7005/api/v1/chat-user/active-room/ping" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "chatCode": ""
  }'
```

### Test với invalid token
```bash
curl -X POST "https://localhost:7005/api/v1/chat-user/active-room/ping" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer INVALID_TOKEN" \
  -d '{
    "chatCode": "test_room_123"
  }'
```

## Load Test

### Test concurrent users
```bash
# Sử dụng Apache Bench
ab -n 1000 -c 10 -H "Authorization: Bearer YOUR_TOKEN" \
  -T "application/json" \
  -p ping_data.json \
  https://localhost:7005/api/v1/chat-user/active-room/ping
```

Với file `ping_data.json`:
```json
{
  "chatCode": "load_test_room"
}
``` 