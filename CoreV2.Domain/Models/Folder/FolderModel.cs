using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Folder
{
    public class FolderModel : BaseModel
    {
        public required string Name { get; set; }
        public string? Description { get; set; }
    }
}

