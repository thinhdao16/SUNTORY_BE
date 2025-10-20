using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreV2.Application.Services
{
    public interface IHttpService
    {
        Task<T> GetAsync<T>(string url, Dictionary<string, string>? headers = null);
        Task<T> PostAsync<T>(string url, object data, Dictionary<string, string>? headers = null);
        Task<T> PutAsync<T>(string url, object data, Dictionary<string, string>? headers = null);
        Task<HttpResponseMessage> DeleteAsync(string url, Dictionary<string, string>? headers = null);
    }
}
