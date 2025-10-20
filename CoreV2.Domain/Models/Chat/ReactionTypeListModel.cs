namespace CoreV2.Domain.Models.Chat
{
    public class ReactionTypeListModel
    {
        public ulong Id { get; set; }
        public string Code { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string Emoji { get; set; } = null!;
        public int? OrderView { get; set; }
        public int Status { get; set; }
        public DateTime? CreateDate { get; set; }
    }
} 