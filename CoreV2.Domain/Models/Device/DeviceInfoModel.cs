namespace CoreV2.Domain.Models.Device
{
    public class DeviceInfoModel
    {
        public ulong Id { get; set; }
        public string DeviceId { get; set; } = string.Empty;
        public string? FirebaseToken { get; set; }
        public string? SignalRconnectionId { get; set; }
        public sbyte IsOnline { get; set; }
        public DateTime? LastOnlineDate { get; set; }
        public sbyte IsLogout { get; set; }
        public DateTime? LastLogoutDate { get; set; }
        public sbyte? IsQuiet { get; set; }
        public int Status { get; set; }
        public DateTime? CreateDate { get; set; }
        public DateTime? UpdateDate { get; set; }
    }
} 