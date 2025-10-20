namespace CoreV2.Domain.Models.S3
{
    public class S3FileInfoModel
    {
        public ulong Id { get; set; }
        public string S3BucketName { get; set; }
        public string S3Key { get; set; }
        public string S3Region { get; set; }
        public string S3Url { get; set; }
        public string FileType { get; set; }
        public long FileSize { get; set; }
        public string FileName { get; set; }
        public DateTime ExpiryDate { get; set; }
    }
}