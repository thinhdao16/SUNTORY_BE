using System;
using System.Text.Json;

namespace CoreV2.MVC.Models
{
	public class ErrorApiModel
	{
        public int StatusCode { get; set; }
        public string? Message { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}

