namespace CoreV2.Domain.Models.Chat
{
    public class UserActiveRoomResponseModel
    {
        public ulong UserId { get; set; }
        public List<string> ActiveRooms { get; set; } = new List<string>();
        public DateTime LastActiveTime { get; set; }
    }

    public class RoomActiveUsersResponseModel
    {
        public string ChatCode { get; set; } = string.Empty;
        public int ActiveUserCount { get; set; }
        public List<ulong> ActiveUserIds { get; set; } = new List<ulong>();
        public DateTime LastUpdatedTime { get; set; }
    }

    public class SetUserActiveInRoomRequestModel
    {
        public string ChatCode { get; set; } = string.Empty;
    }

    public class SetUserInactiveInRoomRequestModel
    {
        public string ChatCode { get; set; } = string.Empty;
    }

    public class GetRoomActiveUsersRequestModel
    {
        public string ChatCode { get; set; } = string.Empty;
    }
} 