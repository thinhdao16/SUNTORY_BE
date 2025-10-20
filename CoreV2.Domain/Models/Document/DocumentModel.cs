using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Document
{
    public class DocumentModel: BaseModel
    {
        public ulong? ParentId { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public required string Path { get; set; }
        public ulong? Size { get; set; }
    }
}
