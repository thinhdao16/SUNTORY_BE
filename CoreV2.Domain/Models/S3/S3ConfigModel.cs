namespace CoreV2.Domain.Models.S3
{
    public class S3ConfigModel
    {
        public string AccessKey { get; set; }
        public string SecretKey { get; set; }
        public string ServiceUrl { get; set; }
        public string BucketName { get; set; }
        public string ServiceName { get; set; }
        public string BlobUrl { get; set; }
    }
}