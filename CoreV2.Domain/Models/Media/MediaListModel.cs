using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Media
{
    public class MediaListModel : BaseModel
    {
        public int Index { get; set; }
        public required string Name { get; set; }
        public required string Image { get; set; }
        public string? Link { get; set; }
        public ulong Size { get; set; }
        public ulong FolderId { get; set; }
        public string? FolderName { get; set; }
    }
}

