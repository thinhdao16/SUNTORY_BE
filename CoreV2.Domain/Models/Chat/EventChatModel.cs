using System;

namespace CoreV2.Domain.Models.Chat
{
    public class UserBasicInfoModel
    {
        public ulong Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Firstname { get; set; } = string.Empty;
        public string Lastname { get; set; } = string.Empty;
        public string FullName
        {
            get
            {
                return $"{this.Firstname} {this.Lastname}".Trim();
            }
        }
        public string Email { get; set; } = string.Empty;
        public string? Avatar { get; set; }
    }

    public class EventChatModel
    {
        public string Key { get; set; } = "PMO4qwZv2RtLeWfIClE9Ec7HuV772oJlM1F967Xtudi9XEX8rZ";
        public string Event { get; set; } = string.Empty;
        
        // Giữ lại các field cũ để tương thích ngược
        public List<ulong> UserIds { get; set; } = new List<ulong>();
        public ulong? ActorId { get; set; }
        
        // Thêm thông tin User đầy đủ
        public List<UserBasicInfoModel> Users { get; set; } = new List<UserBasicInfoModel>();
        public UserBasicInfoModel? Actor { get; set; }
    }
} 