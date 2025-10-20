using System;
using CoreV2.Domain.Constants;

namespace CoreV2.Domain.Models.Common
{
	public class Response<T>
	{
        public AppEnums.ResponseResult Result { get; set; }
        public IDictionary<string, string[]>? Errors { get; set; }
        public string? Message { get; set; }
        public T? Data { get; set; }

        public Response(AppEnums.ResponseResult result)
        {
            this.Result = result;
        }

        public Response(AppEnums.ResponseResult result, string? message, T? data, IDictionary<string, string[]>? errors)
        {
            this.Result = result;
            this.Message = message;
            this.Data = data;
            this.Errors = errors;
        }

        public Response(T data)
        {
            Result = AppEnums.ResponseResult.SUCCESS;
            Message = string.Empty;
            Errors = null;
            Data = data;
        }
    }
}

