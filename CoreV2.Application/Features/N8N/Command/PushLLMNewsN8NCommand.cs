using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.N8N;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CoreV2.Application.Features.N8N.Command
{
    public class PushLLMNewsN8NCommand : BaseFields, IRequest<bool>
    {
        public required string Token { get; set; }
        public ulong? NewsId { get; set; }
        public ulong? TemplateCategoryId { get; set; }
        public ulong? TemplateNewsId { get; set; }
        public DateTime? Time { get; set; }

        public class PushLLMNewsN8NCommandHandler : IRequestHandler<PushLLMNewsN8NCommand, bool>
        {
            private readonly N8NConfig _n8nConfig;
            private readonly HttpClient _clientN8N;
            private readonly ILogger<PushLLMNewsN8NCommandHandler> _logger;

            public PushLLMNewsN8NCommandHandler(IOptions<N8NConfig> n8nConfig,
                IHttpClientFactory clientFactory,
                ILogger<PushLLMNewsN8NCommandHandler> logger)
            {
                _n8nConfig = n8nConfig.Value;
                _clientN8N = clientFactory.CreateClient("n8nClient");
                _logger = logger ?? NullLogger<PushLLMNewsN8NCommandHandler>.Instance;
            }

            public async Task<bool> Handle(PushLLMNewsN8NCommand command, CancellationToken cancellationToken)
            {
                HttpClientHandler clientHandler = new HttpClientHandler();
                clientHandler.ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => { return true; };

                _clientN8N.BaseAddress = new Uri(_n8nConfig.Url);

                var base64Credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_n8nConfig.Username}:{_n8nConfig.Password}"));
                _clientN8N.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", base64Credentials);

                var categoryWp = new PushNewsWordpressModel
                {
                    Token = command.Token,
                    UserId = command.UserId,
                    IsPublish = 1,
                    NewsId = command.NewsId,
                    TemplateCategoryId = command.TemplateCategoryId,
                    TemplateNewsId = command.TemplateNewsId,
                    Time = command.Time,
                };

                var jsonData = JsonSerializer.Serialize(categoryWp);
                var content = new StringContent(jsonData, Encoding.UTF8, "application/json");

                var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"/webhook/push-news-wordpress");
                requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Basic", base64Credentials);
                requestMessage.Content = content;
                var responseMessage = await _clientN8N.SendAsync(requestMessage, cancellationToken);

                if (responseMessage.IsSuccessStatusCode)
                {
                    _logger.LogInformation($"Success");
                    return true;
                }
                else
                {
                    _logger.LogError($"Error: {responseMessage.StatusCode}");
                    var error = await responseMessage.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogError(error);
                }

                return false;
            }
        }
    }
}

