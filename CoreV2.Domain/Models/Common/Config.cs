using System;
namespace CoreV2.Domain.Models.Common
{
	public class Config
	{
		public required string Pepper { get; set; }
		public required string BrandName { get; set; }
		public required string BrandEmail { get; set; }
		public required string BrandPhone { get; set; }
        public required string BaseUrl { get; set; }
		public required bool EnableQueue { get; set; }
        public required bool EnableLLMQueue { get; set; }
    }
}

